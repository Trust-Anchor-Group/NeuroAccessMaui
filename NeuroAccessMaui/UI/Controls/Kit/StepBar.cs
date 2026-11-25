namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A bar of equal, rounded segments that shows how far something has come in a fixed number of steps, such as an
	/// application for a Personal ID. Steps before the current one are drawn in the main accent, the current step in the
	/// content colour of <see cref="CurrentTint"/>, and the steps to come in a neutral grey.
	/// </summary>
	/// <remarks>
	/// The bar has no text of its own, and status is never told by colour alone: screen readers read
	/// <see cref="SpokenText"/>, such as "Step 3 of 4: In review", and skip the segments. Show the step in words next to the
	/// bar too, such as with a status chip. Each segment has its own shape, so no shape is shared between views.
	/// </remarks>
	public class StepBar : ContentView
	{
		/// <summary>
		/// The height of each segment.
		/// </summary>
		private const double segmentHeight = 6;

		/// <summary>
		/// The space between two segments.
		/// </summary>
		private const double segmentSpacing = 4;

		/// <summary>
		/// The theme key of the colour of a step that is done.
		/// </summary>
		private const string doneColorKey = "ButtonAccessPrimarybgWL";

		/// <summary>
		/// Identifies the <see cref="Count"/> bindable property.
		/// </summary>
		public static readonly BindableProperty CountProperty = BindableProperty.Create(
			nameof(Count),
			typeof(int),
			typeof(StepBar),
			4,
			propertyChanged: OnStepsChanged);

		/// <summary>
		/// Identifies the <see cref="Current"/> bindable property.
		/// </summary>
		public static readonly BindableProperty CurrentProperty = BindableProperty.Create(
			nameof(Current),
			typeof(int),
			typeof(StepBar),
			0,
			propertyChanged: OnStepsChanged);

		/// <summary>
		/// Identifies the <see cref="CurrentTint"/> bindable property.
		/// </summary>
		public static readonly BindableProperty CurrentTintProperty = BindableProperty.Create(
			nameof(CurrentTint),
			typeof(Tint),
			typeof(StepBar),
			Tint.Teal,
			propertyChanged: OnStepsChanged);

		/// <summary>
		/// Identifies the <see cref="SpokenText"/> bindable property.
		/// </summary>
		public static readonly BindableProperty SpokenTextProperty = BindableProperty.Create(
			nameof(SpokenText),
			typeof(string),
			typeof(StepBar),
			null,
			propertyChanged: OnSpokenTextChanged);

		private readonly Grid layout;
		private readonly List<Border> segments = [];

		/// <summary>
		/// Creates a step bar.
		/// </summary>
		public StepBar()
		{
			this.layout = new Grid
			{
				ColumnSpacing = segmentSpacing,
				RowSpacing = 0
			};

			this.Content = this.layout;
			this.Update();
		}

		/// <summary>
		/// The number of steps, at least 1. It is 4 unless set.
		/// </summary>
		public int Count
		{
			get => (int)this.GetValue(CountProperty);
			set => this.SetValue(CountProperty, value);
		}

		/// <summary>
		/// The current step, counted from 1. Steps before it are done, and steps after it are to come. 0 shows every step as
		/// to come, and a number above <see cref="Count"/> shows every step as done.
		/// </summary>
		public int Current
		{
			get => (int)this.GetValue(CurrentProperty);
			set => this.SetValue(CurrentProperty, value);
		}

		/// <summary>
		/// The colour family of the current step, drawn in its content colour: such as blue while something is checked,
		/// orange while it waits, red when it is stopped, and teal when it is nearly done. Teal unless set.
		/// </summary>
		public Tint CurrentTint
		{
			get => (Tint)this.GetValue(CurrentTintProperty);
			set => this.SetValue(CurrentTintProperty, value);
		}

		/// <summary>
		/// What screen readers say for the bar, such as "Step 3 of 4: In review". The segments are hidden from them.
		/// </summary>
		public string? SpokenText
		{
			get => (string?)this.GetValue(SpokenTextProperty);
			set => this.SetValue(SpokenTextProperty, value);
		}

		private static void OnStepsChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((StepBar)Bindable).Update();
		}

		private static void OnSpokenTextChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			SemanticProperties.SetDescription((StepBar)Bindable, NewValue as string);
		}

		/// <summary>
		/// Makes one segment per step, and colours each from the theme, so the bar follows light and dark mode and operator
		/// branding.
		/// </summary>
		private void Update()
		{
			int Steps = Math.Max(1, this.Count);

			if (this.segments.Count != Steps)
				this.MakeSegments(Steps);

			for (int i = 0; i < this.segments.Count; i++)
				this.segments[i].SetDynamicResource(BackgroundColorProperty, this.ColorKeyOf(i + 1));
		}

		/// <summary>
		/// Makes the segments, in equal columns.
		/// </summary>
		/// <param name="Steps">The number of steps.</param>
		private void MakeSegments(int Steps)
		{
			this.layout.Children.Clear();
			this.layout.ColumnDefinitions.Clear();
			this.segments.Clear();

			for (int i = 0; i < Steps; i++)
			{
				Border Segment = new()
				{
					HeightRequest = segmentHeight,
					StrokeThickness = 0,
					StrokeShape = KitShapes.Rounded("SmallCornerRadius")
				};
				AutomationProperties.SetIsInAccessibleTree(Segment, false);

				this.layout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
				this.layout.Add(Segment, i, 0);
				this.segments.Add(Segment);
			}
		}

		/// <summary>
		/// Gets the theme key of the colour of a step.
		/// </summary>
		/// <param name="Step">The step, counted from 1.</param>
		/// <returns>The key.</returns>
		private string ColorKeyOf(int Step)
		{
			if (Step < this.Current)
				return doneColorKey;

			if (Step == this.Current)
				return TintKeys.Content(this.CurrentTint);

			return TintKeys.Background(Tint.Grey);
		}
	}
}
