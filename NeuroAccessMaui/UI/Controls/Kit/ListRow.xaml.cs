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
	/// mark, and then the subtitle and trailing text as a hint.
	/// </remarks>
	public partial class ListRow : TemplatedButton
	{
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
			null);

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
		/// If the chevron is shown.
		/// </summary>
		public bool HasChevron => this.Accessory == ListRowAccessory.Chevron;

		/// <summary>
		/// If the switch is shown.
		/// </summary>
		public bool HasSwitch => this.Accessory == ListRowAccessory.Switch;

		private static void OnLeadingChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ListRow)Bindable).OnPropertyChanged(nameof(HasLeading));
		}

		private static void OnAccessoryChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ListRow Row = (ListRow)Bindable;
			Row.OnPropertyChanged(nameof(HasChevron));
			Row.OnPropertyChanged(nameof(HasSwitch));

			// A switch row is read as its switch, which says its name and whether it is on. The row itself steps aside, so
			// the name is not read twice.
			AutomationProperties.SetIsInAccessibleTree(Row, !Row.HasSwitch);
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
