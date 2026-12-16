using System.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A row in a list: a leading avatar or icon tile, a title with an optional verified mark, a subtitle, trailing text or
	/// content such as a count, and an optional chevron or switch. The whole row is one button, at least 72 units high, and
	/// grows with the text.
	/// </summary>
	/// <remarks>
	/// Set <see cref="CardPosition"/> when the row is part of a list drawn as one card. A switch row turns its switch when
	/// tapped; react to <see cref="IsToggled"/> rather than to the command. Screen readers read the title, the verified
	/// mark, and then the subtitle and trailing text as a hint. The title and subtitle wrap without a line limit, and a
	/// trailing text or content, such as a status chip, wider than <see cref="maxTrailingShare"/> of the room for text moves
	/// under the subtitle, so long words and large text never squeeze the title.
	/// </remarks>
	public partial class ListRow : TemplatedButton
	{
		/// <summary>
		/// The largest part of the room beside the picture and the accessory that a trailing text or content may take at the
		/// end of the row. A wider one moves under the subtitle.
		/// </summary>
		private const double maxTrailingShare = 0.4;

		/// <summary>
		/// If the trailing text and content show under the subtitle, because they are too wide for the end of the row.
		/// </summary>
		private bool trailingBelow;

		/// <summary>
		/// Identifies the <see cref="Leading"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LeadingProperty = BindableProperty.Create(
			nameof(Leading),
			typeof(View),
			typeof(ListRow),
			null,
			propertyChanged: OnLeadingChanged);

		/// <summary>
		/// Identifies the <see cref="Title"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(
			nameof(Title),
			typeof(string),
			typeof(ListRow),
			string.Empty,
			propertyChanged: OnSpokenTextChanged);

		/// <summary>
		/// Identifies the <see cref="Subtitle"/> bindable property.
		/// </summary>
		public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
			nameof(Subtitle),
			typeof(string),
			typeof(ListRow),
			null,
			propertyChanged: OnSpokenTextChanged);

		/// <summary>
		/// Identifies the <see cref="SubtitleMaxLines"/> bindable property.
		/// </summary>
		public static readonly BindableProperty SubtitleMaxLinesProperty = BindableProperty.Create(
			nameof(SubtitleMaxLines),
			typeof(int),
			typeof(ListRow),
			-1);

		/// <summary>
		/// Identifies the <see cref="TrailingText"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TrailingTextProperty = BindableProperty.Create(
			nameof(TrailingText),
			typeof(string),
			typeof(ListRow),
			null,
			propertyChanged: OnSpokenTextChanged);

		/// <summary>
		/// Identifies the <see cref="TrailingDescription"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TrailingDescriptionProperty = BindableProperty.Create(
			nameof(TrailingDescription),
			typeof(string),
			typeof(ListRow),
			null,
			propertyChanged: OnSpokenTextChanged);

		/// <summary>
		/// Identifies the <see cref="TrailingContent"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TrailingContentProperty = BindableProperty.Create(
			nameof(TrailingContent),
			typeof(View),
			typeof(ListRow),
			null,
			propertyChanged: OnTrailingContentChanged);

		/// <summary>
		/// Identifies the <see cref="IsDanger"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsDangerProperty = BindableProperty.Create(
			nameof(IsDanger),
			typeof(bool),
			typeof(ListRow),
			false,
			propertyChanged: OnIsDangerChanged);

		/// <summary>
		/// Identifies the <see cref="IsWarning"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsWarningProperty = BindableProperty.Create(
			nameof(IsWarning),
			typeof(bool),
			typeof(ListRow),
			false,
			propertyChanged: OnIsDangerChanged);

		/// <summary>
		/// Identifies the <see cref="IsVerified"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsVerifiedProperty = BindableProperty.Create(
			nameof(IsVerified),
			typeof(bool),
			typeof(ListRow),
			false,
			propertyChanged: OnSpokenTextChanged);

		/// <summary>
		/// Identifies the <see cref="Accessory"/> bindable property.
		/// </summary>
		public static readonly BindableProperty AccessoryProperty = BindableProperty.Create(
			nameof(Accessory),
			typeof(ListRowAccessory),
			typeof(ListRow),
			ListRowAccessory.None,
			propertyChanged: OnAccessoryChanged);

		/// <summary>
		/// Identifies the <see cref="IsToggled"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsToggledProperty = BindableProperty.Create(
			nameof(IsToggled),
			typeof(bool),
			typeof(ListRow),
			false,
			BindingMode.TwoWay);

		/// <summary>
		/// Identifies the <see cref="CardPosition"/> bindable property.
		/// </summary>
		public static readonly BindableProperty CardPositionProperty = BindableProperty.Create(
			nameof(CardPosition),
			typeof(ListCardPosition?),
			typeof(ListRow),
			null,
			propertyChanged: OnCardPositionChanged);

		/// <summary>
		/// Identifies the <see cref="ShowsDivider"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ShowsDividerProperty = BindableProperty.Create(
			nameof(ShowsDivider),
			typeof(bool),
			typeof(ListRow),
			true);

		/// <summary>
		/// Identifies the <see cref="DividerInset"/> bindable property.
		/// </summary>
		public static readonly BindableProperty DividerInsetProperty = BindableProperty.Create(
			nameof(DividerInset),
			typeof(double),
			typeof(ListRow),
			72.0);

		/// <summary>
		/// Creates a list row.
		/// </summary>
		public ListRow()
		{
			this.InitializeComponent();
			this.Clicked += this.OnRowClicked;
		}

		/// <summary>
		/// The picture at the start of the row, usually an <see cref="Avatar"/>.
		/// </summary>
		public View? Leading
		{
			get => (View?)this.GetValue(LeadingProperty);
			set => this.SetValue(LeadingProperty, value);
		}

		/// <summary>
		/// The row's name.
		/// </summary>
		public string Title
		{
			get => (string)this.GetValue(TitleProperty);
			set => this.SetValue(TitleProperty, value);
		}

		/// <summary>
		/// A line about the row, under the title.
		/// </summary>
		public string? Subtitle
		{
			get => (string?)this.GetValue(SubtitleProperty);
			set => this.SetValue(SubtitleProperty, value);
		}

		/// <summary>
		/// The most lines the subtitle shows, or -1, the default, for no limit. A row whose subtitle is someone else's text,
		/// such as a request's purpose, sets a limit so a long text can't fill the page. The whole text is still spoken.
		/// </summary>
		public int SubtitleMaxLines
		{
			get => (int)this.GetValue(SubtitleMaxLinesProperty);
			set => this.SetValue(SubtitleMaxLinesProperty, value);
		}

		/// <summary>
		/// A short text at the end, such as a time or a count.
		/// </summary>
		public string? TrailingText
		{
			get => (string?)this.GetValue(TrailingTextProperty);
			set => this.SetValue(TrailingTextProperty, value);
		}

		/// <summary>
		/// What screen readers say for <see cref="TrailingContent"/>, such as "3 new" for a badge, since the content itself
		/// is not read.
		/// </summary>
		public string? TrailingDescription
		{
			get => (string?)this.GetValue(TrailingDescriptionProperty);
			set => this.SetValue(TrailingDescriptionProperty, value);
		}

		/// <summary>
		/// Content at the end, under the trailing text, such as an unread badge.
		/// </summary>
		public View? TrailingContent
		{
			get => (View?)this.GetValue(TrailingContentProperty);
			set => this.SetValue(TrailingContentProperty, value);
		}

		/// <summary>
		/// If the row does something that can't be undone, such as reporting an ID as misused. Its title is then in the danger
		/// colour; the title itself says what happens, so this is never told by colour alone.
		/// </summary>
		public bool IsDanger
		{
			get => (bool)this.GetValue(IsDangerProperty);
			set => this.SetValue(IsDangerProperty, value);
		}

		/// <summary>
		/// If the row does something the user should think about first, such as sending an application again without some of
		/// its details. Its title is then in the warning colour, between an ordinary row and a dangerous one; the title, and
		/// its subtitle when it has one, say why, so this is never told by colour alone. <see cref="IsDanger"/> wins over it.
		/// </summary>
		public bool IsWarning
		{
			get => (bool)this.GetValue(IsWarningProperty);
			set => this.SetValue(IsWarningProperty, value);
		}

		/// <summary>
		/// If the verified mark is shown after the title.
		/// </summary>
		public bool IsVerified
		{
			get => (bool)this.GetValue(IsVerifiedProperty);
			set => this.SetValue(IsVerifiedProperty, value);
		}

		/// <summary>
		/// What the row shows at its very end.
		/// </summary>
		public ListRowAccessory Accessory
		{
			get => (ListRowAccessory)this.GetValue(AccessoryProperty);
			set => this.SetValue(AccessoryProperty, value);
		}

		/// <summary>
		/// If the switch is on, when <see cref="Accessory"/> is <see cref="ListRowAccessory.Switch"/>.
		/// </summary>
		public bool IsToggled
		{
			get => (bool)this.GetValue(IsToggledProperty);
			set => this.SetValue(IsToggledProperty, value);
		}

		/// <summary>
		/// Where the row sits in a list drawn as one card, or null when the row draws no card of its own.
		/// </summary>
		[TypeConverter(typeof(NullableEnumTypeConverter<ListCardPosition>))]
		public ListCardPosition? CardPosition
		{
			get => (ListCardPosition?)this.GetValue(CardPositionProperty);
			set => this.SetValue(CardPositionProperty, value);
		}

		/// <summary>
		/// If the card draws a divider above the row when it is not the first. Turn it off for the first row under a
		/// heading inside the card.
		/// </summary>
		public bool ShowsDivider
		{
			get => (bool)this.GetValue(ShowsDividerProperty);
			set => this.SetValue(ShowsDividerProperty, value);
		}

		/// <summary>
		/// How far from the card's left edge the divider above the row starts, so it lines up with the title. It is 72 for a
		/// medium avatar.
		/// </summary>
		public double DividerInset
		{
			get => (double)this.GetValue(DividerInsetProperty);
			set => this.SetValue(DividerInsetProperty, value);
		}

		/// <summary>
		/// If the leading picture is shown.
		/// </summary>
		public bool HasLeading => this.Leading is not null;

		/// <summary>
		/// If the subtitle is shown.
		/// </summary>
		public bool HasSubtitle => !string.IsNullOrEmpty(this.Subtitle);

		/// <summary>
		/// If the trailing text is shown.
		/// </summary>
		public bool HasTrailingText => !string.IsNullOrEmpty(this.TrailingText);

		/// <summary>
		/// If the trailing text shows at the end of the row.
		/// </summary>
		public bool ShowsTrailingBeside => this.HasTrailingText && !this.trailingBelow;

		/// <summary>
		/// If the trailing text shows under the subtitle, because it is too wide for the end of the row.
		/// </summary>
		public bool ShowsTrailingBelow => this.HasTrailingText && this.trailingBelow;

		/// <summary>
		/// If trailing content is set. Without it, the trailing text alone sits level with the title.
		/// </summary>
		public bool HasTrailingContent => this.TrailingContent is not null;

		/// <summary>
		/// If the trailing content shows at the end of the row.
		/// </summary>
		public bool ShowsTrailingContentBeside => this.HasTrailingContent && !this.trailingBelow;

		/// <summary>
		/// If the trailing content shows under the subtitle, because it, or the trailing text, is too wide for the end of the
		/// row.
		/// </summary>
		public bool ShowsTrailingContentBelow => this.HasTrailingContent && this.trailingBelow;

		/// <summary>
		/// If the chevron is shown.
		/// </summary>
		public bool HasChevron => this.Accessory == ListRowAccessory.Chevron;

		/// <summary>
		/// If the switch is shown.
		/// </summary>
		public bool HasSwitch => this.Accessory == ListRowAccessory.Switch;

		/// <inheritdoc/>
		protected override Size ArrangeOverride(Rect Bounds)
		{
			Size Arranged = base.ArrangeOverride(Bounds);
			this.PlaceTrailingText(Bounds.Width);
			return Arranged;
		}

		/// <summary>
		/// Colours the title for <see cref="IsDanger"/> and <see cref="IsWarning"/>: danger first, then warning, else the
		/// ordinary colour.
		/// </summary>
		/// <param name="Bindable">The row.</param>
		/// <param name="OldValue">The value before.</param>
		/// <param name="NewValue">The value now.</param>
		private static void OnIsDangerChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ListRow Row = (ListRow)Bindable;
			string ColorKey = Row.IsDanger ? "TnPDangerContentWL" : Row.IsWarning ? "TintOrangeContentWL" : "ContentPrimaryWL";
			Row.TitleLabel.SetDynamicResource(Label.TextColorProperty, ColorKey);
		}

		private static void OnLeadingChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ListRow Row = (ListRow)Bindable;
			Row.OnPropertyChanged(nameof(HasLeading));
			Row.ResetTrailingPlacement();
		}

		private static void OnTrailingContentChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ListRow Row = (ListRow)Bindable;
			Row.OnPropertyChanged(nameof(HasTrailingContent));
			Row.ResetTrailingPlacement();
		}

		private static void OnAccessoryChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ListRow Row = (ListRow)Bindable;
			Row.OnPropertyChanged(nameof(HasChevron));
			Row.OnPropertyChanged(nameof(HasSwitch));

			// A switch row is read as its switch, which says its name and whether it is on. The row itself steps aside, so
			// the name is not read twice.
			AutomationProperties.SetIsInAccessibleTree(Row, !Row.HasSwitch);
			Row.ResetTrailingPlacement();
		}

		private static void OnCardPositionChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ListRow Row = (ListRow)Bindable;
			ListCardPosition? Position = (ListCardPosition?)NewValue;

			Row.Segment.IsVisible = Position.HasValue;
			if (Position.HasValue)
				Row.Segment.Position = Position.Value;
		}

		private static void OnSpokenTextChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ListRow Row = (ListRow)Bindable;
			Row.OnPropertyChanged(nameof(HasSubtitle));
			Row.OnPropertyChanged(nameof(HasTrailingText));
			Row.UpdateSpokenText();
			Row.ResetTrailingPlacement();
		}

		/// <summary>
		/// Puts the trailing text and content back at the end of the row, after something that decides their place has
		/// changed. The next layout moves them under the subtitle again if they are still too wide.
		/// </summary>
		private void ResetTrailingPlacement()
		{
			this.trailingBelow = false;
			this.NotifyTrailingPlacement();
		}

		/// <summary>
		/// Moves the trailing text and content under the subtitle when, laid out at the end of the row, either takes more than
		/// <see cref="maxTrailingShare"/> of the room for text. It reads the sizes from the layout that just ran, and moves
		/// them after it, so the layout is not changed while it runs.
		/// </summary>
		/// <param name="RowWidth">The row's width.</param>
		private void PlaceTrailingText(double RowWidth)
		{
			if (this.trailingBelow || (!this.HasTrailingText && !this.HasTrailingContent) || RowWidth <= 0)
				return;

			double TrailingWidth = 0;
			if (this.HasTrailingText)
				TrailingWidth = this.TrailingBesideLabel.DesiredSize.Width;
			if (this.HasTrailingContent)
				TrailingWidth = Math.Max(TrailingWidth, this.TrailingContentBesideHost.DesiredSize.Width);

			if (TrailingWidth <= this.RoomForText(RowWidth) * maxTrailingShare)
				return;

			this.trailingBelow = true;
			this.Dispatcher.Dispatch(this.NotifyTrailingPlacement);
		}

		/// <summary>
		/// Shows the trailing text and content where they now belong, at the end of the row or under the subtitle.
		/// </summary>
		private void NotifyTrailingPlacement()
		{
			this.OnPropertyChanged(nameof(this.ShowsTrailingBeside));
			this.OnPropertyChanged(nameof(this.ShowsTrailingBelow));
			this.MoveTrailingContent();
		}

		/// <summary>
		/// Puts the trailing content in the host at the end of the row or in the one under the subtitle. A view has one
		/// parent, so it leaves the other host first.
		/// </summary>
		private void MoveTrailingContent()
		{
			View? Trailing = this.TrailingContent;

			if (this.trailingBelow)
			{
				this.TrailingContentBesideHost.Content = null;
				this.TrailingContentBelowHost.Content = Trailing;
			}
			else
			{
				this.TrailingContentBelowHost.Content = null;
				this.TrailingContentBesideHost.Content = Trailing;
			}

			this.OnPropertyChanged(nameof(this.ShowsTrailingContentBeside));
			this.OnPropertyChanged(nameof(this.ShowsTrailingContentBelow));
		}

		/// <summary>
		/// Gets the room for the title, subtitle and trailing text: the row's width without its padding, the picture and the
		/// accessory, and the space beside them, as the layout that just ran measured them.
		/// </summary>
		/// <param name="RowWidth">The row's width.</param>
		/// <returns>The room.</returns>
		private double RoomForText(double RowWidth)
		{
			double Room = RowWidth - this.RowGrid.Padding.HorizontalThickness;

			if (this.HasLeading)
				Room -= this.LeadingHost.DesiredSize.Width + this.RowGrid.ColumnSpacing;

			if (this.HasChevron)
				Room -= this.ChevronIcon.DesiredSize.Width + this.RowGrid.ColumnSpacing;
			else if (this.HasSwitch)
				Room -= this.AccessorySwitch.DesiredSize.Width + this.RowGrid.ColumnSpacing;

			return Math.Max(Room, 0);
		}

		/// <summary>
		/// Tells screen readers the row's name, if it is verified, and the rest of what it shows.
		/// </summary>
		private void UpdateSpokenText()
		{
			string Description = this.Title;
			if (this.IsVerified)
				Description += ", " + ServiceRef.Localizer[nameof(AppResources.ContactIdVerified)];

			SemanticProperties.SetDescription(this, Description);
			SemanticProperties.SetHint(this, string.Join(", ", new[] { this.Subtitle, this.TrailingText, this.TrailingDescription }.Where(Text => !string.IsNullOrEmpty(Text))));
		}

		private void OnRowClicked(object? Sender, EventArgs Args)
		{
			if (this.HasSwitch)
				this.IsToggled = !this.IsToggled;
		}
	}
}
