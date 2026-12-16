using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// Draws a line icon from the app's design at another size than its 24 by 24 grid. Set <c>kit:LineIcon.Size</c> on a
	/// <see cref="Microsoft.Maui.Controls.Shapes.Path"/> that uses the <c>KitLineIcon</c> style.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The icon is scaled as a whole, so its position on the grid and the stroke width are kept. Stretching the path to its
	/// box instead would scale each icon by its own outline, and a chevron would be drawn larger than a plus.
	/// </para>
	/// <para>
	/// A path with <see cref="Stretch.None"/> is first moved by MAUI so that its outline fits inside the box, less half the
	/// stroke on each side, and only then is its render transform applied. An icon drawn on the 24 grid sticks out of a
	/// smaller box, so it would be moved up and to the left before it is scaled, and come out off centre and cut at the
	/// edges. The transform set here takes that move back before it scales, so the icon is drawn where the design has it.
	/// It is worked out again when the icon, its stroke or its size changes.
	/// </para>
	/// </remarks>
	public static class LineIcon
	{
		/// <summary>
		/// The size of the grid the icons are drawn on.
		/// </summary>
		public const double GridSize = 24;

		/// <summary>
		/// The flatness MAUI uses when it measures a path's outline to fit it in its box.
		/// </summary>
		private const float outlineFlatness = 1;

		/// <summary>
		/// Identifies the attached property with the size an icon is drawn at.
		/// </summary>
		public static readonly BindableProperty SizeProperty = BindableProperty.CreateAttached(
			"Size",
			typeof(double),
			typeof(LineIcon),
			GridSize,
			propertyChanged: OnSizeChanged);

		/// <summary>
		/// Gets the size an icon is drawn at.
		/// </summary>
		/// <param name="View">The icon.</param>
		/// <returns>The width and height.</returns>
		public static double GetSize(BindableObject View)
		{
			return (double)View.GetValue(SizeProperty);
		}

		/// <summary>
		/// Sets the size an icon is drawn at.
		/// </summary>
		/// <param name="View">The icon.</param>
		/// <param name="Value">The width and height.</param>
		public static void SetSize(BindableObject View, double Value)
		{
			View.SetValue(SizeProperty, Value);
		}

		/// <summary>
		/// Sizes an icon and scales its drawing to match.
		/// </summary>
		/// <param name="Icon">The icon.</param>
		/// <param name="Size">The width and height.</param>
		public static void Apply(Microsoft.Maui.Controls.Shapes.Path Icon, double Size)
		{
			if (GetSize(Icon) == Size)
				Configure(Icon, Size);
			else
				SetSize(Icon, Size);
		}

		private static void OnSizeChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			if (Bindable is Microsoft.Maui.Controls.Shapes.Path Icon)
				Configure(Icon, (double)NewValue);
		}

		/// <summary>
		/// Sizes an icon, and follows the changes that move its drawing.
		/// </summary>
		/// <param name="Icon">The icon.</param>
		/// <param name="Size">The width and height.</param>
		private static void Configure(Microsoft.Maui.Controls.Shapes.Path Icon, double Size)
		{
			Icon.WidthRequest = Size;
			Icon.HeightRequest = Size;

			Icon.PropertyChanged -= OnIconPropertyChanged;
			Icon.PropertyChanged += OnIconPropertyChanged;

			UpdateTransform(Icon, false);
		}

		private static void OnIconPropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Sender is not Microsoft.Maui.Controls.Shapes.Path Icon)
				return;

			string? Name = Args.PropertyName;

			if (Name == Microsoft.Maui.Controls.Shapes.Path.DataProperty.PropertyName)
			{
				// A new geometry gets a new platform drawing, made after this event and without the transform the old one had.
				// The transform is set again once that drawing exists, even when it is the same, or an icon given a new
				// geometry is drawn at the grid's size, moved and cut at the edges.
				UpdateTransform(Icon, false);
				Icon.Dispatcher?.Dispatch(() => UpdateTransform(Icon, true));
			}
			else if (Name == Shape.StrokeProperty.PropertyName ||
				Name == Shape.StrokeThicknessProperty.PropertyName ||
				Name == Shape.AspectProperty.PropertyName ||
				Name == VisualElement.WidthProperty.PropertyName ||
				Name == VisualElement.HeightProperty.PropertyName)
			{
				UpdateTransform(Icon, false);
			}
		}

		/// <summary>
		/// Sets the transform that draws the icon at its size, at its place on the grid.
		/// </summary>
		/// <param name="Icon">The icon.</param>
		/// <param name="Always">If the transform is set even when the icon already has the same one.</param>
		private static void UpdateTransform(Microsoft.Maui.Controls.Shapes.Path Icon, bool Always)
		{
			double Size = GetSize(Icon);
			double Scale = Size / GridSize;
			double Width = Icon.Width > 0 ? Icon.Width : Size;
			double Height = Icon.Height > 0 ? Icon.Height : Size;
			Point Shift = Icon.Aspect == Stretch.None ? FitShift(Icon, Width, Height) : Point.Zero;

			Matrix Wanted = new(Scale, 0, 0, Scale, -Shift.X * Scale, -Shift.Y * Scale);

			if (Icon.RenderTransform is null && Wanted.IsIdentity)
				return;

			if (!Always && Icon.RenderTransform is MatrixTransform Current && Current.Matrix == Wanted)
				return;

			// Once a transform is set, it is replaced rather than cleared, as the platform keeps the last transform it was given.
			Icon.RenderTransform = new MatrixTransform { Matrix = Wanted };
		}

		/// <summary>
		/// Works out how far MAUI moves a path with <see cref="Stretch.None"/> to fit its outline inside its box.
		/// </summary>
		/// <param name="Icon">The icon.</param>
		/// <param name="Width">The width of the icon's box.</param>
		/// <param name="Height">The height of the icon's box.</param>
		/// <returns>How far the drawing is moved, across and down.</returns>
		private static Point FitShift(Microsoft.Maui.Controls.Shapes.Path Icon, double Width, double Height)
		{
			if (Icon.Data is null)
				return Point.Zero;

			using PathF Outline = new();
			Icon.Data.AppendPath(Outline);

			if (Outline.Count == 0)
				return Point.Zero;

			RectF Bounds = Outline.GetBoundsByFlattening(outlineFlatness);
			double Inset = Icon.Stroke is null ? 0 : Icon.StrokeThickness;

			return new Point(
				ShiftInto(Bounds.Left, Bounds.Right, Inset / 2, Width - Inset / 2),
				ShiftInto(Bounds.Top, Bounds.Bottom, Inset / 2, Height - Inset / 2));
		}

		/// <summary>
		/// Works out how far MAUI moves an outline along one axis to bring it inside its box: to the start when it sticks out
		/// at the start, else to the end when it sticks out at the end.
		/// </summary>
		/// <param name="Start">Where the outline starts.</param>
		/// <param name="End">Where the outline ends.</param>
		/// <param name="BoxStart">Where the box starts.</param>
		/// <param name="BoxEnd">Where the box ends.</param>
		/// <returns>How far the outline is moved.</returns>
		private static double ShiftInto(double Start, double End, double BoxStart, double BoxEnd)
		{
			if (BoxStart > Start)
				return BoxStart - Start;

			if (End > BoxEnd)
				return BoxEnd - End;

			return 0;
		}
	}
}
