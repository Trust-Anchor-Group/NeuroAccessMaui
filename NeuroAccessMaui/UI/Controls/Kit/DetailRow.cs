namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A line of a details card: a quiet name, and its value at the end, such as "Expires" and "Fri 20 Nov". The rows of one
	/// card are stacked, with a line above each row but the first. A row is at least 48 high and grows with its text; the
	/// name and the value each wrap in their half, so neither is pushed out at large text sizes. A value whose longest word
	/// doesn't fit in its half, such as a phone number or an e-mail address at a large text size, moves under the name, so
	/// it is never broken in the middle of a word.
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
		private readonly Grid line;

		/// <summary>
		/// If the value shows under the name, because its longest word is too wide for its half of the row.
		/// </summary>
		private bool valueBelow;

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

			this.line = new Grid
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				RowDefinitions =
				{
					new RowDefinition(GridLength.Auto),
					new RowDefinition(GridLength.Auto)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(0, 8),
				MinimumHeightRequest = 48
			};
			this.line.Add(this.titleLabel, 0, 0);
			this.line.Add(this.valueLabel, 1, 0);
			this.line.Add(this.trailing, 2, 0);
			Grid.SetRowSpan(this.trailing, 2);

			this.Content = new VerticalStackLayout
			{
				Children = { this.divider, this.line }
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

		/// <inheritdoc/>
		protected override Size MeasureOverride(double WidthConstraint, double HeightConstraint)
		{
			// The value's place is decided before the row is measured, so the row measures the value last, at the width it
			// gets, and draws it once, in the right place.
			this.PlaceValue(WidthConstraint);
			return base.MeasureOverride(WidthConstraint, HeightConstraint);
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

		/// <summary>
		/// Decides if the value shows beside the name or under it, before the row is measured: under it when the value's
		/// longest word is wider than the value's half of the row. The decision depends only on the text, its size and the
		/// width the row gets, so it doesn't flip back and forth.
		/// </summary>
		/// <param name="RowWidth">The width the row gets.</param>
		private void PlaceValue(double RowWidth)
		{
			string? Text = this.valueLabel.Text;
			if (double.IsInfinity(RowWidth) || RowWidth <= 0 || this.valueLabel.Handler is null)
				return;

			// An emptied value goes back beside the name, so it leaves no empty line under it.
			bool Below;
			if (string.IsNullOrWhiteSpace(Text))
				Below = false;
			else
			{
				// The width of the value on one line. The row measures the label again, at the width it gets, right after this.
				double OneLine = this.valueLabel.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
				double LongestWord = OneLine * LongestWordLength(Text) / Text.Length;
				Below = LongestWord > this.HalfWidth(RowWidth - this.Padding.HorizontalThickness);
			}

			if (Below == this.valueBelow)
				return;

			this.valueBelow = Below;
			this.ApplyValuePlacement();
		}

		/// <summary>
		/// Gets the width of each half of the row, beside the trailing content.
		/// </summary>
		/// <param name="RowWidth">The width the row gets.</param>
		/// <returns>The width of one half.</returns>
		private double HalfWidth(double RowWidth)
		{
			double TrailingWidth = this.trailing.IsVisible ? this.trailing.Measure(double.PositiveInfinity, double.PositiveInfinity).Width : 0;
			double Room = RowWidth - this.line.Padding.HorizontalThickness - 2 * this.line.ColumnSpacing - TrailingWidth;
			return Math.Max(Room / 2, 0);
		}

		/// <summary>
		/// Puts the value beside the name, aligned to the end, or under it across the row, aligned to the start.
		/// </summary>
		private void ApplyValuePlacement()
		{
			bool Below = this.valueBelow;

			Grid.SetColumnSpan(this.titleLabel, Below ? 2 : 1);
			Grid.SetRow(this.valueLabel, Below ? 1 : 0);
			Grid.SetColumn(this.valueLabel, Below ? 0 : 1);
			Grid.SetColumnSpan(this.valueLabel, Below ? 2 : 1);
			this.valueLabel.HorizontalTextAlignment = Below ? TextAlignment.Start : TextAlignment.End;
			this.valueLabel.Margin = Below ? new Thickness(0, 2, 0, 0) : new Thickness(0);
		}

		/// <summary>
		/// Gets the length of the longest word in a text, in characters.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The length, at least 1.</returns>
		private static int LongestWordLength(string Text)
		{
			int Longest = 1;
			int Current = 0;

			foreach (char Ch in Text)
			{
				if (char.IsWhiteSpace(Ch))
					Current = 0;
				else if (++Current > Longest)
					Longest = Current;
			}

			return Longest;
		}
	}
}
