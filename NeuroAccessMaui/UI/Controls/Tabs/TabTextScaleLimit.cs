namespace NeuroAccessMaui.UI.Controls.Tabs
{
	/// <summary>
	/// Works out a font size that follows the phone's text size up to a limit, so five tab labels still fit side by side
	/// when the phone uses large text.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class TabTextScaleLimit
	{
		/// <summary>
		/// The most a tab label grows, compared with its size at the phone's normal text size.
		/// </summary>
		public const double MaxScale = 1.2;

		/// <summary>
		/// Scales a font size by the phone's text size, but never by more than <see cref="MaxScale"/>. A text size below
		/// normal makes the font smaller, as it does elsewhere.
		/// </summary>
		/// <param name="BaseSize">The font size at the phone's normal text size.</param>
		/// <param name="SystemScale">The phone's text size, as a multiple of the normal size.</param>
		/// <returns>The font size to use.</returns>
		public static double Apply(double BaseSize, double SystemScale)
		{
			if (double.IsNaN(SystemScale) || double.IsInfinity(SystemScale) || SystemScale <= 0)
				return BaseSize;

			return BaseSize * Math.Min(SystemScale, MaxScale);
		}
	}
}
