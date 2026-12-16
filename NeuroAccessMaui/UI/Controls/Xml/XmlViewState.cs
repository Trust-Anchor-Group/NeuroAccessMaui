using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls.Xml.Model;
using NeuroAccessMaui.UI.Popups.Files;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// The state of an <see cref="XmlView"/>: the XML read into its details and lines, the level of the details shown,
	/// Details or XML, and the search. A page creates it with the XML and binds it to the view.
	/// </summary>
	public partial class XmlViewState : ObservableObject
	{
		/// <summary>
		/// The length from which a row is tall enough that a match is scrolled to by where it is in the row, not by the
		/// row's start.
		/// </summary>
		private const int tallRowLength = 500;

		/// <summary>
		/// How long typing must pause before the search runs.
		/// </summary>
		private static readonly TimeSpan searchDelay = TimeSpan.FromMilliseconds(250);

		private readonly string xml;
		private readonly XmlViewContext? context;
		private readonly HashSet<XmlGroup> foldedGroups = [];
		private readonly List<XmlLineState> markedLines = [];
		private readonly Dictionary<XmlValue, Task<XmlPicture?>> pictures = [];
		private List<XmlLineState> lineStates = [];
		private XmlDocumentModel? model;
		private XmlLevel? level;
		private XmlLineState? highlightedLine;
		private XmlViewWording? wording;
		private CultureInfo culture = CultureInfo.CurrentCulture;
		private int numberWidth = 1;
		private int columns;
		private IReadOnlyList<XmlLineMatch> lineMatches = [];
		private int lineMatchIndex;
		private bool showsMatches;
		private CancellationTokenSource? searchCancel;

		/// <summary>
		/// Creates the state of an XML view. Call <see cref="LoadAsync"/> to read the XML.
		/// </summary>
		/// <param name="Xml">The XML.</param>
		/// <param name="Context">What the XML of a contract refers to, so references show the contract's values and
		/// signers, or null for other XML.</param>
		public XmlViewState(string Xml, XmlViewContext? Context)
		{
			this.xml = Xml;
			this.context = Context;
		}

		/// <summary>
		/// If the XML is still being read.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsSwitch))]
		[NotifyPropertyChangedFor(nameof(ShowsNotValid))]
		private bool isLoading = true;

		/// <summary>
		/// If the XML is well-formed, so it can be shown as details.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsSwitch))]
		[NotifyPropertyChangedFor(nameof(ShowsNotValid))]
		private bool isWellFormed = true;

		/// <summary>
		/// If the text of the XML is shown, rather than its details.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsDetailsMode))]
		[NotifyPropertyChangedFor(nameof(DetailsTabSpoken))]
		[NotifyPropertyChangedFor(nameof(XmlTabSpoken))]
		[NotifyPropertyChangedFor(nameof(ShowsLineSearch))]
		private bool isXmlMode;

		/// <summary>
		/// The rows of the details shown: the path, the heading, the values, the parts and the lists of the level shown, or
		/// the matches of a search.
		/// </summary>
		[ObservableProperty]
		private ObservableCollection<object> detailItems = [];

		/// <summary>
		/// The rows of the text of XML: a row for each short line, and several for a long one.
		/// </summary>
		[ObservableProperty]
		private XmlRowCollection lines = new([]);

		/// <summary>
		/// If the header shows the search field.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsLineSearch))]
		private bool isSearching;

		/// <summary>
		/// The term searched for.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsLineSearch))]
		[NotifyPropertyChangedFor(nameof(HasSearchText))]
		private string searchText = string.Empty;

		/// <summary>
		/// Where the search is in the text, such as "1 of 2", or "No matches".
		/// </summary>
		[ObservableProperty]
		private string lineMatchText = string.Empty;

		/// <summary>
		/// If the search found the term in the text, so the up and down buttons go between the matches.
		/// </summary>
		[ObservableProperty]
		private bool hasLineMatches;

		/// <summary>
		/// The row or line the view scrolls to: a row of the details or a line of the text.
		/// </summary>
		[ObservableProperty]
		private object? scrollTarget;

		/// <summary>
		/// Where in the list the row of the text the view scrolls to is placed: at the start, or, for a tall row, where the
		/// match it scrolls to is in the row.
		/// </summary>
		public ScrollToPosition RowScrollPosition { get; private set; } = ScrollToPosition.Start;

		/// <summary>
		/// If the details are shown.
		/// </summary>
		public bool IsDetailsMode => !this.IsXmlMode;

		/// <summary>
		/// If the switch between Details and XML is shown: the XML is read and well-formed.
		/// </summary>
		public bool ShowsSwitch => !this.IsLoading && this.IsWellFormed;

		/// <summary>
		/// If the note that the file isn't valid XML is shown.
		/// </summary>
		public bool ShowsNotValid => !this.IsLoading && !this.IsWellFormed;

		/// <summary>
		/// If the bar with the place of the search in the text and the up and down buttons is shown.
		/// </summary>
		public bool ShowsLineSearch => this.IsXmlMode && this.IsSearching && this.HasSearchText;

		/// <summary>
		/// If there is a term to search for.
		/// </summary>
		public bool HasSearchText => this.SearchText.Trim().Length > 0;

		/// <summary>
		/// The text of the XML, which Copy and Save or share use.
		/// </summary>
		public string Text => this.model?.Text ?? this.xml;

		/// <summary>
		/// What screen readers read for the Details tab.
		/// </summary>
		public string DetailsTabSpoken => SpokenTab(nameof(AppResources.Details), this.IsDetailsMode);

		/// <summary>
		/// What screen readers read for the XML tab.
		/// </summary>
		public string XmlTabSpoken => SpokenTab(nameof(AppResources.XmlViewXml), this.IsXmlMode);

		/// <summary>
		/// Reads the XML off the main thread into its details and lines, and shows the root level.
		/// </summary>
		/// <returns>A task that completes when the XML is shown.</returns>
		public async Task LoadAsync()
		{
			XmlViewWording Wording = MakeWording();
			CultureInfo Culture = CultureInfo.CurrentCulture;
			TimeZoneInfo Zone = TimeZoneInfo.Local;

			this.wording = Wording;
			this.culture = Culture;

			(XmlDocumentModel Model, List<XmlLineState> States, List<XmlLineItem> Rows) = await Task.Run(() =>
			{
				XmlDocumentModel Read;

				try
				{
					Read = XmlModelBuilder.Build(this.xml, this.context, Wording, Culture, Zone);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					Read = XmlModelBuilder.TextOnly(this.xml);
				}

				(List<XmlLineState> ReadLines, List<XmlLineItem> ReadRows) = this.MakeLines(Read);
				return (Read, ReadLines, ReadRows);
			});

			this.model = Model;
			this.lineStates = States;
			this.Lines = new XmlRowCollection(Rows);
			this.IsWellFormed = Model.IsWellFormed;
			this.IsXmlMode = !Model.IsWellFormed;

			if (Model.Root is not null)
				this.ShowLevel(Model.Root, null, null);

			this.IsLoading = false;

			if (this.HasSearchText)
				this.ScheduleSearch();
		}

		/// <summary>
		/// Stops a search that is waiting or running.
		/// </summary>
		public void Close()
		{
			this.searchCancel?.Cancel();
			this.searchCancel?.Dispose();
			this.searchCancel = null;
		}

		/// <summary>
		/// Goes back one step inside the view: closes the search, or goes up one level of the details.
		/// </summary>
		/// <returns>If it went back, so the page stays open.</returns>
		public bool GoUp()
		{
			if (this.IsSearching)
			{
				this.CancelSearch();
				return true;
			}

			if (this.IsXmlMode || this.level?.Parent is not XmlLevel Parent)
				return false;

			this.ShowLevel(Parent, null, this.level);
			return true;
		}

		/// <summary>
		/// Sets how many characters fit on a row of the text, so its lines wrap to fit.
		/// </summary>
		/// <param name="Columns">How many characters fit, or 0 when it isn't known.</param>
		public void SetColumns(int Columns)
		{
			this.columns = Columns;

			foreach (XmlLineItem Row in this.Lines)
				Row.Columns = Columns;
		}

		/// <summary>
		/// Writes the words on the chip of a folded long value, such as "Image, 74 KB".
		/// </summary>
		/// <param name="Fold">The value.</param>
		/// <returns>The words.</returns>
		public string FoldLabel(XmlFold Fold)
		{
			return this.wording is null ? string.Empty : XmlFolds.Label(Fold, this.wording, this.culture);
		}

		/// <summary>
		/// Reads the small picture of a value that holds a picture, once for each value, and gives it to the value's row, or
		/// marks that it can't be shown, so the row shows binary data.
		/// </summary>
		/// <param name="Item">The value's row.</param>
		/// <param name="MaxWidth">The width of the box the picture is drawn in.</param>
		/// <param name="MaxHeight">The height of the box the picture is drawn in.</param>
		/// <returns>A task that completes when the picture is read.</returns>
		public async Task LoadPictureAsync(XmlValueItem Item, int MaxWidth, int MaxHeight)
		{
			if (Item.Kind != XmlValueKind.Picture || Item.Picture is not null || Item.PictureFailed)
				return;

			if (!this.pictures.TryGetValue(Item.Value, out Task<XmlPicture?>? Reading))
			{
				Reading = XmlPicture.ReadAsync(Item.Value, MaxWidth, MaxHeight,
					ServiceRef.Localizer[nameof(AppResources.XmlViewPictureSpoken)], this.culture);
				this.pictures[Item.Value] = Reading;
			}

			XmlPicture? Picture = await Reading;

			if (Picture is null)
				Item.PictureFailed = true;
			else
				Item.Picture = Picture;
		}

		/// <summary>
		/// Shows the details.
		/// </summary>
		[RelayCommand]
		private void ShowDetails()
		{
			if (this.IsWellFormed)
				this.IsXmlMode = false;
		}

		/// <summary>
		/// Shows the text of the XML, at the line of the part shown in the details, which is marked, or at the match the
		/// search is at.
		/// </summary>
		[RelayCommand]
		private void ShowXml()
		{
			this.IsXmlMode = true;

			if (this.lineMatches.Count > 0)
			{
				this.RevealLineMatch(this.lineMatches[this.lineMatchIndex], true);
				return;
			}

			if (this.level is not null)
			{
				this.HighlightLine(this.level.Line);
				this.ScrollToLine(this.level.Line);
			}
		}

		/// <summary>
		/// Opens a part as the next level of the details.
		/// </summary>
		/// <param name="Item">The part's row.</param>
		[RelayCommand]
		private void OpenPart(XmlPartItem? Item)
		{
			if (Item is not null)
				this.ShowLevel(Item.Part.Target, null, null);
		}

		/// <summary>
		/// Opens a level from the path at the top of the details, and scrolls to the row that leads back down.
		/// </summary>
		/// <param name="Crumb">The step of the path.</param>
		[RelayCommand]
		private void OpenCrumb(XmlCrumb? Crumb)
		{
			if (Crumb is null || Crumb.IsCurrent || this.level is null)
				return;

			IReadOnlyList<XmlLevel> Trail = this.level.Trail();
			int Index = Trail.ToList().IndexOf(Crumb.Level);
			XmlLevel? Below = Index >= 0 && Index + 1 < Trail.Count ? Trail[Index + 1] : null;

			this.ShowLevel(Crumb.Level, null, Below);
		}

		/// <summary>
		/// Folds a list away, or shows it again.
		/// </summary>
		/// <param name="Item">The list's heading.</param>
		[RelayCommand]
		private void ToggleGroup(XmlGroupItem? Item)
		{
			if (Item is null)
				return;

			int Index = this.DetailItems.IndexOf(Item);
			if (Index < 0)
				return;

			Item.IsFolded = !Item.IsFolded;

			if (Item.IsFolded)
			{
				this.foldedGroups.Add(Item.Group);
				foreach (XmlPartItem Row in Item.Rows)
					this.DetailItems.Remove(Row);
			}
			else
			{
				this.foldedGroups.Remove(Item.Group);
				for (int i = 0; i < Item.Rows.Count; i++)
					this.DetailItems.Insert(Index + 1 + i, Item.Rows[i]);
			}
		}

		/// <summary>
		/// Does what a tap on a value asks for: opens a link, opens the ID of the person who signed, opens a picture, or
		/// shows all of a long value, or less of it again.
		/// </summary>
		/// <param name="Item">The value's row.</param>
		/// <returns>A task that completes when it is done.</returns>
		[RelayCommand]
		private async Task OpenValueAsync(XmlValueItem? Item)
		{
			if (Item is null)
				return;

			try
			{
				if (Item.Kind == XmlValueKind.Link && Item.Value.Url is string Url)
					await App.OpenUrlAsync(Url);
				else if (Item.Kind == XmlValueKind.Role && Item.Value.LegalId is string LegalId)
				{
					await ServiceRef.ContractOrchestratorService.OpenLegalIdentity(LegalId,
						ServiceRef.Localizer[nameof(AppResources.PurposeReviewContract)]);
				}
				else if (Item.Kind == XmlValueKind.Picture && Item.Picture is not null)
					await OpenPictureAsync(Item);
				else if (Item.CanExpand)
					Item.IsExpanded = !Item.IsExpanded;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertXmlOpenFailedTitle)]);
			}
		}

		/// <summary>
		/// Copies a value.
		/// </summary>
		/// <param name="Item">The value's row.</param>
		/// <returns>A task that completes when the value is copied.</returns>
		[RelayCommand]
		private Task CopyValueAsync(XmlValueItem? Item)
		{
			return Item is null ? Task.CompletedTask : CopyAsync(Item.Value.CopyText);
		}

		/// <summary>
		/// Copies the whole line of a row of the text, as it is written.
		/// </summary>
		/// <param name="Item">The row.</param>
		/// <returns>A task that completes when the line is copied.</returns>
		[RelayCommand]
		private Task CopyLineAsync(XmlLineItem? Item)
		{
			return Item is null ? Task.CompletedTask : CopyAsync(Item.Raw);
		}

		/// <summary>
		/// Opens the long values of a row's line, or folds them again, when the row has a chip. Folding from a row further
		/// down the line scrolls back to the line's first row.
		/// </summary>
		/// <param name="Item">The row.</param>
		[RelayCommand(CanExecute = nameof(CanToggleFold))]
		private void ToggleFold(XmlLineItem? Item)
		{
			if (!CanToggleFold(Item))
				return;

			try
			{
				XmlLineState Line = Item!.Line;
				bool FromFirst = Line.Rows.Count > 0 && ReferenceEquals(Line.Rows[0], Item);

				this.SetOpen(Line, !Line.IsOpen);

				if (!Line.IsOpen && !FromFirst && Line.Rows.Count > 0)
					this.RequestScroll(Line.Rows[0]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Checks if a tap on a row of the text does something: the row has the chip of a long value.
		/// </summary>
		/// <param name="Item">The row.</param>
		/// <returns>If the row opens or folds a long value.</returns>
		private static bool CanToggleFold(XmlLineItem? Item)
		{
			return Item is not null && Item.HasChip && Item.Line.CanFold;
		}

		/// <summary>
		/// Opens the level of a search match, closes the search, and marks the value or part.
		/// </summary>
		/// <param name="Item">The match's row.</param>
		[RelayCommand]
		private void OpenMatch(XmlMatchItem? Item)
		{
			if (Item is null)
				return;

			this.CancelSearch();
			this.ShowLevel(Item.Match.Level, (object?)Item.Match.Value ?? Item.Match.Part, null);
		}

		/// <summary>
		/// Goes to the match of the search before the current one in the text, from the first to the last.
		/// </summary>
		[RelayCommand]
		private void PreviousMatch()
		{
			if (this.lineMatches.Count > 0)
				this.GoToLineMatch((this.lineMatchIndex + this.lineMatches.Count - 1) % this.lineMatches.Count, true);
		}

		/// <summary>
		/// Goes to the match of the search after the current one in the text, from the last to the first.
		/// </summary>
		[RelayCommand]
		private void NextMatch()
		{
			if (this.lineMatches.Count > 0)
				this.GoToLineMatch((this.lineMatchIndex + 1) % this.lineMatches.Count, true);
		}

		/// <summary>
		/// Turns the header into the search field.
		/// </summary>
		[RelayCommand]
		private void StartSearch()
		{
			this.IsSearching = true;
		}

		/// <summary>
		/// Closes the search field and clears the search.
		/// </summary>
		[RelayCommand]
		private void CancelSearch()
		{
			this.IsSearching = false;
			this.SearchText = string.Empty;
		}

		/// <summary>
		/// Clears the term searched for.
		/// </summary>
		[RelayCommand]
		private void ClearSearch()
		{
			this.SearchText = string.Empty;
		}

		/// <summary>
		/// Runs the search again when the term changes.
		/// </summary>
		/// <param name="value">The new term.</param>
		partial void OnSearchTextChanged(string value)
		{
			this.ScheduleSearch();
		}

		/// <summary>
		/// Shows a level of the details: the path for a deeper level, the heading, the values card, the parts card and the
		/// lists. A marked value or part is tinted and scrolled to; else, coming back from a level below, the row that
		/// opened it is scrolled to. A folded list that holds that row is shown.
		/// </summary>
		/// <param name="Level">The level.</param>
		/// <param name="Mark">The value or part to mark, or null.</param>
		/// <param name="Below">The level below that was open before, or null.</param>
		private void ShowLevel(XmlLevel Level, object? Mark, XmlLevel? Below)
		{
			this.level = Level;
			this.showsMatches = false;

			ObservableCollection<object> Items = [];

			if (Level.Depth > 0)
				Items.Add(this.MakeCrumbs(Level));

			Items.Add(new XmlHeadingItem(Level.Heading, Level.Caption));
			AddCard(Items, [.. Level.Values.Select(Value => new XmlValueItem(this, Value))]);
			AddCard(Items, [.. Level.Parts.Select(Part => new XmlPartItem(this, Part))]);

			foreach (XmlGroup Group in Level.Groups)
			{
				List<XmlPartItem> Rows = [.. Group.Parts.Select(Part => new XmlPartItem(this, Part))];
				SetPositions(Rows);

				// A list that holds the row to scroll to is shown, so the row can be seen.
				if (Rows.Any(Row => IsTarget(Row, Mark, Below)))
					this.foldedGroups.Remove(Group);

				bool Folded = this.foldedGroups.Contains(Group);
				Items.Add(new XmlGroupItem(this, Group, Rows) { IsFolded = Folded });

				if (!Folded)
				{
					foreach (XmlPartItem Row in Rows)
						Items.Add(Row);
				}
			}

			this.DetailItems = Items;

			XmlCardItem? Target = Items.OfType<XmlCardItem>().FirstOrDefault(Item => IsTarget(Item, Mark, Below));

			if (Target is not null)
			{
				Target.IsMarked = Mark is not null;
				this.RequestScroll(Target);
			}
		}

		/// <summary>
		/// Checks if a row of a level is the one to scroll to: the marked value or part, or else the row that opens the
		/// level below that was open before.
		/// </summary>
		/// <param name="Item">The row.</param>
		/// <param name="Mark">The value or part to mark, or null.</param>
		/// <param name="Below">The level below that was open before, or null.</param>
		/// <returns>If the row is the one.</returns>
		private static bool IsTarget(XmlCardItem Item, object? Mark, XmlLevel? Below)
		{
			if (Mark is not null)
			{
				return (Item is XmlValueItem ValueItem && ReferenceEquals(ValueItem.Value, Mark)) ||
					(Item is XmlPartItem PartItem && ReferenceEquals(PartItem.Part, Mark));
			}

			return Below is not null && Item is XmlPartItem Row && ReferenceEquals(Row.Part.Target, Below);
		}

		/// <summary>
		/// Makes the path at the top of a deeper level.
		/// </summary>
		/// <param name="Level">The level shown.</param>
		/// <returns>The path.</returns>
		private XmlCrumbsItem MakeCrumbs(XmlLevel Level)
		{
			IReadOnlyList<XmlLevel> Trail = Level.Trail();
			List<XmlCrumb> Crumbs = [];

			for (int i = 0; i < Trail.Count; i++)
				Crumbs.Add(new XmlCrumb(this, Trail[i], i == Trail.Count - 1, i > 0));

			return new XmlCrumbsItem(Crumbs);
		}

		/// <summary>
		/// Shows the matches of a search in the details: how many there are, and a card of them.
		/// </summary>
		/// <param name="Matches">The matches.</param>
		/// <param name="Term">The term.</param>
		private void ShowMatches(IReadOnlyList<XmlSearchMatch> Matches, string Term)
		{
			if (this.model?.Root is null)
				return;

			string Count = Matches.Count switch
			{
				0 => ServiceRef.Localizer[nameof(AppResources.XmlViewNoMatches)],
				1 => ServiceRef.Localizer[nameof(AppResources.XmlViewOneMatch)],
				_ => ServiceRef.Localizer[nameof(AppResources.XmlViewMatches), Matches.Count]
			};

			ObservableCollection<object> Items = [new XmlNoteItem(Count)];
			AddCard(Items, [.. Matches.Select(Match => new XmlMatchItem(this, Match, Term))]);

			this.showsMatches = true;
			this.DetailItems = Items;
		}

		/// <summary>
		/// Starts the search again for the current term, after a short pause, and stops one that is waiting or running.
		/// </summary>
		private void ScheduleSearch()
		{
			this.searchCancel?.Cancel();
			this.searchCancel?.Dispose();

			CancellationTokenSource Cancel = new();
			this.searchCancel = Cancel;

			_ = this.SearchAsync(this.SearchText.Trim(), Cancel.Token);
		}

		/// <summary>
		/// Searches the details and the text for a term off the main thread, and shows the matches. An empty term shows the
		/// level again and clears the marks in the text.
		/// </summary>
		/// <param name="Term">The term.</param>
		/// <param name="Cancel">Stops the search when the term changes again.</param>
		/// <returns>A task that completes when the matches are shown.</returns>
		private async Task SearchAsync(string Term, CancellationToken Cancel)
		{
			try
			{
				XmlDocumentModel? Model = this.model;
				if (Model is null)
					return;

				if (Term.Length == 0)
				{
					this.ApplyLineMatches([]);

					if (this.showsMatches && this.level is not null)
						this.ShowLevel(this.level, null, null);

					return;
				}

				await Task.Delay(searchDelay, Cancel);

				(IReadOnlyList<XmlSearchMatch> InDetails, IReadOnlyList<XmlLineMatch> InLines) = await Task.Run(() =>
					(Model.Root is null ? [] : XmlSearch.FindDetails(Model.Root, Term), XmlSearch.FindLines(Model.ShownLines, Term)),
					Cancel);

				if (Cancel.IsCancellationRequested)
					return;

				this.ShowMatches(InDetails, Term);
				this.ApplyLineMatches(InLines);
			}
			catch (OperationCanceledException)
			{
				// The term changed, and a new search runs.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Marks the matches of a search in the text and goes to the first.
		/// </summary>
		/// <param name="Matches">The matches, in the order of the text.</param>
		private void ApplyLineMatches(IReadOnlyList<XmlLineMatch> Matches)
		{
			foreach (XmlLineState Line in this.markedLines)
				SetMarks(Line, []);

			this.markedLines.Clear();
			this.lineMatches = Matches;
			this.lineMatchIndex = 0;
			this.HasLineMatches = Matches.Count > 0;

			foreach (IGrouping<int, XmlLineMatch> OnLine in Matches.GroupBy(Match => Match.Line))
			{
				if (OnLine.Key >= 1 && OnLine.Key <= this.lineStates.Count)
				{
					this.markedLines.Add(this.lineStates[OnLine.Key - 1]);
					this.MarkLine(OnLine.Key);
				}
			}

			if (Matches.Count == 0)
			{
				this.LineMatchText = this.HasSearchText ? ServiceRef.Localizer[nameof(AppResources.XmlViewNoMatches)] : string.Empty;
				return;
			}

			// Typing a term goes to its first match without opening a long value; stepping to a match opens it.
			this.GoToLineMatch(0, false);
		}

		/// <summary>
		/// Makes a match of the search in the text the current one: marks it as such, says where it is, and scrolls to it.
		/// </summary>
		/// <param name="Index">The match's position among the matches.</param>
		/// <param name="Open">If a folded long value the match is in is opened, rather than its chip scrolled to.</param>
		private void GoToLineMatch(int Index, bool Open)
		{
			int Before = this.lineMatches[this.lineMatchIndex].Line;
			this.lineMatchIndex = Index;
			int Now = this.lineMatches[Index].Line;

			this.MarkLine(Before);
			this.MarkLine(Now);

			this.LineMatchText = ServiceRef.Localizer[nameof(AppResources.XmlViewMatchOf), Index + 1, this.lineMatches.Count];

			if (this.IsXmlMode)
				this.RevealLineMatch(this.lineMatches[Index], Open);
		}

		/// <summary>
		/// Scrolls the text to the row of a match of the search: to the part of a tall row that holds it, and, when it is
		/// inside a folded long value, to the value's chip, or into the value once it is opened.
		/// </summary>
		/// <param name="Match">The match.</param>
		/// <param name="Open">If a folded long value the match is in is opened.</param>
		private void RevealLineMatch(XmlLineMatch Match, bool Open)
		{
			if (Match.Line < 1 || Match.Line > this.lineStates.Count)
				return;

			try
			{
				XmlLineState Line = this.lineStates[Match.Line - 1];

				if (Open && Line.HidesMatch(new XmlTextRange(Match.Start, Match.Length, XmlMarkKind.Current)))
					this.SetOpen(Line, true);

				if (Line.RowAt(Match.Start) is not XmlLineItem Row)
					return;

				double Place = XmlLineRows.ShownLength(Row.Parts) > tallRowLength ? XmlLineRows.PlaceInRow(Row.Parts, Match.Start) : 0;
				ScrollToPosition Position = Place < 1.0 / 3 ? ScrollToPosition.Start
					: Place > 2.0 / 3 ? ScrollToPosition.End
					: ScrollToPosition.Center;

				this.RequestScroll(Row, Position);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens or folds the long values of a line, and swaps its rows for the rows it is shown in now, keeping its marks,
		/// its tint and the width of its rows.
		/// </summary>
		/// <param name="Line">The line.</param>
		/// <param name="IsOpen">If the values are opened.</param>
		private void SetOpen(XmlLineState Line, bool IsOpen)
		{
			if (Line.IsOpen == IsOpen || Line.Rows.Count == 0)
				return;

			int Index = this.Lines.IndexOf(Line.Rows[0]);
			if (Index < 0)
				return;

			int Count = Line.Rows.Count;

			Line.IsOpen = IsOpen;
			Line.Rows = this.MakeRows(Line);

			if (ReferenceEquals(this.highlightedLine, Line))
				Line.Rows[0].IsHighlighted = true;

			this.Lines.ReplaceRange(Index, Count, Line.Rows);
		}

		/// <summary>
		/// Marks the matches of the search on a line, with the current one marked as such.
		/// </summary>
		/// <param name="Number">The line's number.</param>
		private void MarkLine(int Number)
		{
			if (Number < 1 || Number > this.lineStates.Count)
				return;

			List<XmlTextRange> Marks = [];

			for (int i = 0; i < this.lineMatches.Count; i++)
			{
				XmlLineMatch Match = this.lineMatches[i];
				if (Match.Line == Number)
					Marks.Add(new XmlTextRange(Match.Start, Match.Length, i == this.lineMatchIndex ? XmlMarkKind.Current : XmlMarkKind.Match));
			}

			SetMarks(this.lineStates[Number - 1], Marks);
		}

		/// <summary>
		/// Gives a line, and each of its rows, the parts a search marks.
		/// </summary>
		/// <param name="Line">The line.</param>
		/// <param name="Marks">The marked parts, by position in the line, in order.</param>
		private static void SetMarks(XmlLineState Line, IReadOnlyList<XmlTextRange> Marks)
		{
			Line.Marks = Marks;

			foreach (XmlLineItem Row in Line.Rows)
				Row.Marks = Marks;
		}

		/// <summary>
		/// Tints a line of the text as the start of the part shown in the details, and no other line.
		/// </summary>
		/// <param name="Number">The line's number.</param>
		private void HighlightLine(int Number)
		{
			if (this.highlightedLine is not null && this.highlightedLine.Rows.Count > 0)
				this.highlightedLine.Rows[0].IsHighlighted = false;

			this.highlightedLine = Number >= 1 && Number <= this.lineStates.Count ? this.lineStates[Number - 1] : null;

			if (this.highlightedLine is not null && this.highlightedLine.Rows.Count > 0)
				this.highlightedLine.Rows[0].IsHighlighted = true;
		}

		/// <summary>
		/// Scrolls the text to a line.
		/// </summary>
		/// <param name="Number">The line's number.</param>
		private void ScrollToLine(int Number)
		{
			if (Number >= 1 && Number <= this.lineStates.Count && this.lineStates[Number - 1].Rows.Count > 0)
				this.RequestScroll(this.lineStates[Number - 1].Rows[0]);
		}

		/// <summary>
		/// Asks the view to scroll to a row of the details or of the text, even when it was the last one asked for.
		/// </summary>
		/// <param name="Target">The row.</param>
		/// <param name="RowPosition">Where a row of the text is placed in the list.</param>
		private void RequestScroll(object Target, ScrollToPosition RowPosition = ScrollToPosition.Start)
		{
			this.RowScrollPosition = RowPosition;
			this.ScrollTarget = null;
			this.ScrollTarget = Target;
		}

		/// <summary>
		/// Makes the lines of the text, each with its pieces in their colours and its long values folded, and the rows they
		/// are shown in. Text that isn't well-formed XML has no long values to fold.
		/// </summary>
		/// <param name="Model">The XML read.</param>
		/// <returns>The lines, and all their rows in order.</returns>
		private (List<XmlLineState> Lines, List<XmlLineItem> Rows) MakeLines(XmlDocumentModel Model)
		{
			this.numberWidth = XmlLineLayout.NumberWidth(Model.Lines.Count);

			List<XmlLineState> Lines = new(Model.Lines.Count);
			List<XmlLineItem> Rows = new(Model.Lines.Count);

			for (int i = 0; i < Model.Lines.Count; i++)
			{
				string Shown = Model.ShownLines[i];
				IReadOnlyList<XmlFold> Folds = Model.IsWellFormed ? XmlFolds.Find(Shown, Model.Tokens[i]) : [];
				XmlLineState Line = new(i + 1, Model.Lines[i], Shown, Model.Tokens[i], Folds);

				Line.Rows = this.MakeRows(Line);
				Lines.Add(Line);
				Rows.AddRange(Line.Rows);
			}

			return (Lines, Rows);
		}

		/// <summary>
		/// Makes the rows a line is shown in now: its long values folded or open, and its text cut into rows of at most
		/// <see cref="XmlLineRows.MaxRowLength"/> characters, plain when there is more than one row's worth.
		/// </summary>
		/// <param name="Line">The line.</param>
		/// <returns>The rows, in order, with the line's marks and the width of a row.</returns>
		private List<XmlLineItem> MakeRows(XmlLineState Line)
		{
			List<XmlLinePart> Parts = XmlLineRows.Parts(Line.Shown.Length, Line.Folds, Line.IsOpen);
			List<List<XmlLinePart>> Split = XmlLineRows.Split(Line.Shown, Parts);
			List<XmlLineItem> Rows = new(Split.Count);

			Line.IsPlain = XmlLineRows.IsPlain(Parts);

			for (int i = 0; i < Split.Count; i++)
			{
				Rows.Add(new XmlLineItem(this, Line, Split[i], i == 0, this.numberWidth)
				{
					Columns = this.columns,
					Marks = Line.Marks
				});
			}

			return Rows;
		}

		/// <summary>
		/// Opens a picture in the sheet that shows pictures carried in contracts and tokens, or in another app when it is
		/// too large to be shown in the app.
		/// </summary>
		/// <param name="Item">The picture's row.</param>
		/// <returns>A task that completes when the picture has been opened.</returns>
		private static async Task OpenPictureAsync(XmlValueItem Item)
		{
			XmlValue Value = Item.Value;
			EmbeddedFile File = await Task.Run(() =>
				new EmbeddedFile(Convert.FromBase64String(Value.CopyText), XmlPictures.ContentType(Value.PictureFormat), null));

			await File.OpenAsync(Item.Label, null);
		}

		/// <summary>
		/// Adds rows to the details as one card.
		/// </summary>
		/// <param name="Items">The rows of the details.</param>
		/// <param name="Rows">The rows of the card.</param>
		private static void AddCard(ObservableCollection<object> Items, IReadOnlyList<XmlCardItem> Rows)
		{
			SetPositions(Rows);

			foreach (XmlCardItem Row in Rows)
				Items.Add(Row);
		}

		/// <summary>
		/// Gives the rows of a card their places in it.
		/// </summary>
		/// <param name="Rows">The rows.</param>
		private static void SetPositions(IReadOnlyList<XmlCardItem> Rows)
		{
			for (int i = 0; i < Rows.Count; i++)
				Rows[i].CardPosition = XmlCardItem.PositionOf(i, Rows.Count);
		}

		/// <summary>
		/// Copies a text and says so.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>A task that completes when the text is copied.</returns>
		private static async Task CopyAsync(string Text)
		{
			try
			{
				await Clipboard.Default.SetTextAsync(Text);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.MarkdownCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertXmlCopyFailedTitle)]);
			}
		}

		/// <summary>
		/// Gets what screen readers read for a tab: its name, and that it is selected.
		/// </summary>
		/// <param name="Key">The key of the tab's name.</param>
		/// <param name="IsSelected">If the tab is selected.</param>
		/// <returns>The text.</returns>
		private static string SpokenTab(string Key, bool IsSelected)
		{
			string Name = ServiceRef.Localizer[Key];
			return IsSelected ? ServiceRef.Localizer[nameof(AppResources.MainTabSelected), Name] : Name;
		}

		/// <summary>
		/// Gets the words the details use, in the user's language.
		/// </summary>
		/// <returns>The words.</returns>
		private static XmlViewWording MakeWording()
		{
			return new XmlViewWording()
			{
				Yes = ServiceRef.Localizer[nameof(AppResources.Yes)],
				No = ServiceRef.Localizer[nameof(AppResources.No)],
				BinaryData = ServiceRef.Localizer[nameof(AppResources.XmlViewBinaryData)],
				Picture = ServiceRef.Localizer[nameof(AppResources.XmlViewPicture)],
				LongText = ServiceRef.Localizer[nameof(AppResources.XmlViewLongText)],
				ItemOf = ServiceRef.Localizer[nameof(AppResources.XmlViewItemOf)],
				RoleCaption = ServiceRef.Localizer[nameof(AppResources.XmlViewRoleCaption)],
				WhenRoleSigns = ServiceRef.Localizer[nameof(AppResources.ParameterAddedOnSigning)],
				Negative = ServiceRef.Localizer[nameof(AppResources.Negative)],
				Year = ServiceRef.Localizer[nameof(AppResources.Year)],
				Years = ServiceRef.Localizer[nameof(AppResources.Years)],
				Month = ServiceRef.Localizer[nameof(AppResources.Month)],
				Months = ServiceRef.Localizer[nameof(AppResources.Months)],
				Day = ServiceRef.Localizer[nameof(AppResources.Day)],
				Days = ServiceRef.Localizer[nameof(AppResources.Days)],
				Hour = ServiceRef.Localizer[nameof(AppResources.Hour)],
				Hours = ServiceRef.Localizer[nameof(AppResources.Hours)],
				Minute = ServiceRef.Localizer[nameof(AppResources.Minute)],
				Minutes = ServiceRef.Localizer[nameof(AppResources.Minutes)],
				Second = ServiceRef.Localizer[nameof(AppResources.Second)],
				Seconds = ServiceRef.Localizer[nameof(AppResources.Seconds)]
			};
		}
	}
}
