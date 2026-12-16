using Microsoft.Maui.Controls.Shapes;
using SkiaSharp;

namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// A symbol the app draws in the middle of its QR codes, such as the person on an ID code, with its colours. The symbols
	/// are defined once, in <see cref="QrCode"/>, and lists reach them through <see cref="QrCodeSymbols"/>.
	/// </summary>
	public sealed class QrCodeSymbol
	{
		private static readonly PathGeometryConverter geometryConverter = new();

		private Geometry? geometry;
		private Rect? pathBounds;

		/// <summary>
		/// Creates a symbol.
		/// </summary>
		/// <param name="PathData">The symbol, in SVG path syntax.</param>
		/// <param name="Width">The width of the box the path is drawn in.</param>
		/// <param name="Height">The height of the box the path is drawn in.</param>
		/// <param name="LightColor">The symbol's colour in light mode.</param>
		/// <param name="DarkColor">The symbol's colour in dark mode.</param>
		internal QrCodeSymbol(string PathData, int Width, int Height, SKColor LightColor, SKColor DarkColor)
		{
			this.PathData = PathData;
			this.Width = Width;
			this.Height = Height;
			this.LightColor = LightColor;
			this.DarkColor = DarkColor;
		}

		/// <summary>
		/// The symbol, in SVG path syntax.
		/// </summary>
		public string PathData { get; }

		/// <summary>
		/// The width of the box the path is drawn in.
		/// </summary>
		public int Width { get; }

		/// <summary>
		/// The height of the box the path is drawn in.
		/// </summary>
		public int Height { get; }

		/// <summary>
		/// The symbol's colour in light mode.
		/// </summary>
		public SKColor LightColor { get; }

		/// <summary>
		/// The symbol's colour in dark mode.
		/// </summary>
		public SKColor DarkColor { get; }

		/// <summary>
		/// The symbol as a geometry, in the coordinates of its box.
		/// </summary>
		public Geometry Geometry => this.geometry ??= (Geometry)geometryConverter.ConvertFromInvariantString(this.PathData)!;

		/// <summary>
		/// Where the symbol's drawing lies in its box. Drawing the path stretched to this rectangle, scaled with the box, keeps
		/// the symbol's size and place as in the QR codes.
		/// </summary>
		public Rect PathBounds => this.pathBounds ??= this.MeasurePath();

		/// <summary>
		/// Measures where the symbol's drawing lies in its box, or takes the whole box if the path can't be measured.
		/// </summary>
		/// <returns>The rectangle, in the coordinates of the box.</returns>
		private Rect MeasurePath()
		{
			try
			{
				RectF Bounds = PathBuilder.Build(this.PathData).Bounds;
				if (Bounds.Width > 0 && Bounds.Height > 0)
					return new Rect(Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height);
			}
			catch (Exception)
			{
				// The whole box is a safe fallback; the symbol is then only drawn larger than in the QR codes.
			}

			return new Rect(0, 0, this.Width, this.Height);
		}

		/// <summary>
		/// The symbol's colour for light or dark mode.
		/// </summary>
		/// <param name="Dark">Whether the app is in dark mode.</param>
		/// <returns>The colour.</returns>
		public Color ColorFor(bool Dark)
		{
			SKColor Value = Dark ? this.DarkColor : this.LightColor;
			return Color.FromRgba(Value.Red, Value.Green, Value.Blue, Value.Alpha);
		}
	}
}
