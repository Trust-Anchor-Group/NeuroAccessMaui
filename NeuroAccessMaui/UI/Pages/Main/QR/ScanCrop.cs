namespace NeuroAccessMaui.UI.Pages.Main.QR
{
	/// <summary>
	/// A part of a camera frame, in the frame's own pixels.
	/// </summary>
	/// <param name="Left">The first column.</param>
	/// <param name="Top">The first row.</param>
	/// <param name="Width">How many columns.</param>
	/// <param name="Height">How many rows.</param>
	public readonly record struct ScanCrop(int Left, int Top, int Width, int Height);
}
