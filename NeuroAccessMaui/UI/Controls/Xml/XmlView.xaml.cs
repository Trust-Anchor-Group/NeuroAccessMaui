using System.ComponentModel;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Markdown;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// Shows XML two ways, with a switch between them. Details shows it one level at a time, built from the XML itself:
	/// a heading, a card of values and a card of rows for the parts, which open as the next level, with folding numbered
	/// lists for parts of the same name. XML shows its text with line numbers and colours. A search finds labels and values
	/// in the details and marks the matches in the text. XML that isn't well-formed shows as text, under a note that says
	/// so.
	/// </summary>
	/// <remarks>
	/// All state is in <see cref="State"/>, an <see cref="XmlViewState"/> that the page creates, so the page can go up a
	/// level on Back and drive the search from its header. The view does only what is visual: it scrolls to what the state
	/// asks for, and works out how many characters of the code font fit on a row.
	/// </remarks>
	public partial class XmlView : ContentView
	{
		/// <summary>
		/// The key of the size of the code font.
		/// </summary>
		public const string CodeFontSizeKey = "FontSizeXs";

		/// <summary>
		/// The characters the measuring label holds.
		/// </summary>
		private const int measuredCharacters = 10;

		/// <summary>
		/// The space of the text's rows that isn't text: the padding at each end of a line.
		/// </summary>
		private const double linePadding = 16;

		/// <summary>
		/// How long the view waits after the lists change before it scrolls, so the rows are laid out.
		/// </summary>
		private static readonly TimeSpan scrollDelay = TimeSpan.FromMilliseconds(80);

		/// <summary>
		/// Identifies the <see cref="State"/> bindable property.
		/// </summary>
		public static readonly BindableProperty StateProperty = BindableProperty.Create(
			nameof(State),
			typeof(XmlViewState),
			typeof(XmlView),
			null,
			propertyChanged: OnStateChanged);

		/// <summary>
		/// Identifies the <see cref="DetailsTabAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty DetailsTabAutomationIdProperty = BindableProperty.Create(
			nameof(DetailsTabAutomationId),
			typeof(string),
			typeof(XmlView),
			null,
			propertyChanged: (Bindable, Old, New) => KitAutomation.Forward(((XmlView)Bindable).DetailsTab, New as string));

		/// <summary>
		/// Identifies the <see cref="XmlTabAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty XmlTabAutomationIdProperty = BindableProperty.Create(
			nameof(XmlTabAutomationId),
			typeof(string),
			typeof(XmlView),
			null,
			propertyChanged: (Bindable, Old, New) => KitAutomation.Forward(((XmlView)Bindable).XmlTab, New as string));

		/// <summary>
		/// Identifies the <see cref="DetailsAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty DetailsAutomationIdProperty = BindableProperty.Create(
			nameof(DetailsAutomationId),
			typeof(string),
			typeof(XmlView),
			null,
			propertyChanged: (Bindable, Old, New) => KitAutomation.Forward(((XmlView)Bindable).DetailsList, New as string));

		/// <summary>
		/// Identifies the <see cref="TextAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TextAutomationIdProperty = BindableProperty.Create(
			nameof(TextAutomationId),
			typeof(string),
			typeof(XmlView),
			null,
			propertyChanged: (Bindable, Old, New) => KitAutomation.Forward(((XmlView)Bindable).LinesList, New as string));

		/// <summary>
		/// Identifies the <see cref="NotValidAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty NotValidAutomationIdProperty = BindableProperty.Create(
			nameof(NotValidAutomationId),
			typeof(string),
			typeof(XmlView),
			null,
			propertyChanged: (Bindable, Old, New) => KitAutomation.Forward(((XmlView)Bindable).NotValidBanner, New as string));

		/// <summary>
		/// Identifies the <see cref="MatchesAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty MatchesAutomationIdProperty = BindableProperty.Create(
			nameof(MatchesAutomationId),
			typeof(string),
			typeof(XmlView),
			null,
			propertyChanged: (Bindable, Old, New) => KitAutomation.Forward(((XmlView)Bindable).LineMatchLabel, New as string));

		/// <summary>
		/// Identifies the <see cref="PreviousMatchAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty PreviousMatchAutomationIdProperty = BindableProperty.Create(
			nameof(PreviousMatchAutomationId),
			typeof(string),
			typeof(XmlView),
			null,
			propertyChanged: (Bindable, Old, New) => KitAutomation.Forward(((XmlView)Bindable).PreviousMatchButton, New as string));

		/// <summary>
		/// Identifies the <see cref="NextMatchAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty NextMatchAutomationIdProperty = BindableProperty.Create(
			nameof(NextMatchAutomationId),
			typeof(string),
			typeof(XmlView),
			null,
			propertyChanged: (Bindable, Old, New) => KitAutomation.Forward(((XmlView)Bindable).NextMatchButton, New as string));

		/// <summary>
		/// The width of one character of the code font, or 0 before it is measured.
		/// </summary>
		private double characterWidth;

		/// <summary>
		/// Creates an XML view.
		/// </summary>
		public XmlView()
		{
			this.InitializeComponent();

			this.MeasureLabel.FontFamily = MarkdownFonts.Monospace;
			this.MeasureLabel.SetDynamicResource(Label.FontSizeProperty, CodeFontSizeKey);
			this.MeasureLabel.SizeChanged += this.MeasureLabel_SizeChanged;
			this.LinesList.SizeChanged += this.LinesList_SizeChanged;
		}

		/// <summary>
		/// The state the view shows: the XML read into its details and lines, the level shown, the mode and the search.
		/// </summary>
		public XmlViewState? State
		{
			get => (XmlViewState?)this.GetValue(StateProperty);
			set => this.SetValue(StateProperty, value);
		}

		/// <summary>
		/// The automation id of the Details tab.
		/// </summary>
		public string? DetailsTabAutomationId
		{
			get => (string?)this.GetValue(DetailsTabAutomationIdProperty);
			set => this.SetValue(DetailsTabAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the XML tab.
		/// </summary>
		public string? XmlTabAutomationId
		{
			get => (string?)this.GetValue(XmlTabAutomationIdProperty);
			set => this.SetValue(XmlTabAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the list of details.
		/// </summary>
		public string? DetailsAutomationId
		{
			get => (string?)this.GetValue(DetailsAutomationIdProperty);
			set => this.SetValue(DetailsAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the lines of the text.
		/// </summary>
		public string? TextAutomationId
		{
			get => (string?)this.GetValue(TextAutomationIdProperty);
			set => this.SetValue(TextAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the note that the file isn't valid XML.
		/// </summary>
		public string? NotValidAutomationId
		{
			get => (string?)this.GetValue(NotValidAutomationIdProperty);
			set => this.SetValue(NotValidAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the line that says where the search is in the text.
		/// </summary>
		public string? MatchesAutomationId
		{
			get => (string?)this.GetValue(MatchesAutomationIdProperty);
			set => this.SetValue(MatchesAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the button that goes to the match before.
		/// </summary>
		public string? PreviousMatchAutomationId
		{
			get => (string?)this.GetValue(PreviousMatchAutomationIdProperty);
			set => this.SetValue(PreviousMatchAutomationIdProperty, value);
		}

		/// <summary>
		/// The automation id of the button that goes to the match after.
		/// </summary>
		public string? NextMatchAutomationId
		{
			get => (string?)this.GetValue(NextMatchAutomationIdProperty);
			set => this.SetValue(NextMatchAutomationIdProperty, value);
		}

		/// <summary>
		/// Shows a new state, and follows what it asks the view to scroll to.
		/// </summary>
		private static void OnStateChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			XmlView View = (XmlView)Bindable;

			if (OldValue is XmlViewState Old)
				Old.PropertyChanged -= View.State_PropertyChanged;

			if (NewValue is XmlViewState New)
				New.PropertyChanged += View.State_PropertyChanged;

			View.Root.BindingContext = NewValue;
			View.UpdateColumns();
		}

		/// <summary>
		/// Scrolls to what the state asks for, and lays the lines out again when they arrive.
		/// </summary>
		private void State_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
		{
			switch (e.PropertyName)
			{
				case nameof(XmlViewState.ScrollTarget):
					if (this.State?.ScrollTarget is object Target)
						this.Dispatcher.DispatchDelayed(scrollDelay, () => this.ScrollTo(Target));
					break;

				case nameof(XmlViewState.Lines):
					this.UpdateColumns();
					break;
			}
		}

		/// <summary>
		/// Scrolls the details or the text to a row or a line, if it is still in the list.
		/// </summary>
		/// <param name="Target">The row or line.</param>
		private void ScrollTo(object Target)
		{
			try
			{
				if (Target is XmlLineItem)
					this.LinesList.ScrollTo(Target, position: this.State?.RowScrollPosition ?? ScrollToPosition.Start, animate: false);
				else if (this.State?.DetailItems.Contains(Target) ?? false)
					this.DetailsList.ScrollTo(Target, position: ScrollToPosition.Center, animate: false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Measures one character of the code font, which changes with the phone's text size.
		/// </summary>
		private void MeasureLabel_SizeChanged(object? Sender, EventArgs e)
		{
			if (this.MeasureLabel.Width > 0)
			{
				this.characterWidth = this.MeasureLabel.Width / measuredCharacters;
				this.UpdateColumns();
			}
		}

		/// <summary>
		/// Lays the lines out again when the text's width changes.
		/// </summary>
		private void LinesList_SizeChanged(object? Sender, EventArgs e)
		{
			this.UpdateColumns();
		}

		/// <summary>
		/// Works out how many characters of the code font fit on a row of the text, one fewer to be safe, and tells the
		/// state.
		/// </summary>
		private void UpdateColumns()
		{
			if (this.State is not XmlViewState Current || this.characterWidth <= 0 || this.LinesList.Width <= 0)
				return;

			int Columns = (int)Math.Floor((this.LinesList.Width - linePadding) / this.characterWidth) - 1;
			Current.SetColumns(Math.Max(Columns, 0));
		}
	}
}
