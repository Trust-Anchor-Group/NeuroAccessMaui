namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A line of a details card: a quiet name, and its value at the end, such as "Expires" and "Fri 20 Nov". The rows of one
	/// card are stacked, with a line above each row but the first. A row is at least 48 high and grows with its text; the
	/// name and the value each wrap in their half, so neither is pushed out at large text sizes.
	/// </summary>
	public class DetailRow : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="Title"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(
			nameof(Title),
			typeof(string),
			typeof(DetailRow),
			string.Empty,
			propertyChanged: OnTitleChanged);

		/// <summary>
		/// Identifies the <see cref="Value"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ValueProperty = BindableProperty.Create(
			nameof(Value),
			typeof(string),
			typeof(DetailRow),
			string.Empty,
			propertyChanged: OnValueChanged);

		/// <summary>
		/// Identifies the <see cref="ShowsDivider"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ShowsDividerProperty = BindableProperty.Create(
			nameof(ShowsDivider),
			typeof(bool),
			typeof(DetailRow),
			true,
			propertyChanged: OnShowsDividerChanged);

		/// <summary>
		/// Identifies the <see cref="ValueAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ValueAutomationIdProperty = BindableProperty.Create(
			nameof(ValueAutomationId),
			typeof(string),
			typeof(DetailRow),
			null,
			propertyChanged: OnValueAutomationIdChanged);

		/// <summary>
		/// Identifies the <see cref="TrailingContent"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TrailingContentProperty = BindableProperty.Create(
			nameof(TrailingContent),
			typeof(View),
			typeof(DetailRow),
			null,
			propertyChanged: OnTrailingContentChanged);

		private readonly BoxView divider;
		private readonly Label titleLabel;
		private readonly Label valueLabel;
		private readonly ContentView trailing;

		/// <summary>
		/// Creates a details row.
		/// </summary>
		public DetailRow()
		{
			this.divider = new BoxView();
			this.divider.SetDynamicResource(HeightRequestProperty, "ThinStrokeThickness");
			this.divider.SetDynamicResource(BoxView.ColorProperty, "SurfaceDividerWL");

			this.titleLabel = new Label
			{
				FontFamily = "HaasGroteskRegular",
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.titleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");
			this.titleLabel.SetDynamicResource(Label.TextColorProperty, "ContentSecondaryWL");

			this.valueLabel = new Label
			{
				FontFamily = "HaasGroteskMedium",
				VerticalOptions = LayoutOptions.Center,
				HorizontalTextAlignment = TextAlignment.End,
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.valueLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");
			this.valueLabel.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");

			this.trailing = new ContentView
			{
				VerticalOptions = LayoutOptions.Center,
				IsVisible = false
			};

			Grid Line = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(0, 8),
				MinimumHeightRequest = 48
			};
			Line.Add(this.titleLabel, 0, 0);
			Line.Add(this.valueLabel, 1, 0);
			Line.Add(this.trailing, 2, 0);

			this.Content = new VerticalStackLayout
			{
				Children = { this.divider, Line }
			};
		}

		/// <summary>
		/// The name of the value, in the quiet text colour.
		/// </summary>
		public string Title
		{
			get => (string)this.GetValue(TitleProperty);
			set => this.SetValue(TitleProperty, value);
		}

		/// <summary>
		/// The value, at the end of the row.
		/// </summary>
		public string Value
		{
			get => (string)this.GetValue(ValueProperty);
			set => this.SetValue(ValueProperty, value);
		}

		/// <summary>
		/// If a line is drawn above the row. Turn it off for the first row of a card.
		/// </summary>
		public bool ShowsDivider
		{
			get => (bool)this.GetValue(ShowsDividerProperty);
			set => this.SetValue(ShowsDividerProperty, value);
		}

		/// <summary>
		/// The automation id of the value's label, so a test can read the value.
		/// </summary>
		public string? ValueAutomationId
		{
			get => (string?)this.GetValue(ValueAutomationIdProperty);
			set => this.SetValue(ValueAutomationIdProperty, value);
		}

		/// <summary>
		/// Something after the value, such as a 48 by 48 copy button.
		/// </summary>
		public View? TrailingContent
		{
			get => (View?)this.GetValue(TrailingContentProperty);
			set => this.SetValue(TrailingContentProperty, value);
		}

		private static void OnTitleChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((DetailRow)Bindable).titleLabel.Text = NewValue as string;
		}

		private static void OnValueChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((DetailRow)Bindable).valueLabel.Text = NewValue as string;
		}

		private static void OnShowsDividerChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((DetailRow)Bindable).divider.IsVisible = (bool)NewValue;
		}

		private static void OnValueAutomationIdChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			KitAutomation.Forward(((DetailRow)Bindable).valueLabel, NewValue as string);
		}

		private static void OnTrailingContentChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			DetailRow Row = (DetailRow)Bindable;
			Row.trailing.Content = NewValue as View;
			Row.trailing.IsVisible = NewValue is not null;
		}
	}
}
