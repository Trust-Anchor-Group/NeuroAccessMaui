namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// Decides how many action tiles a thing's page puts in a row: all four, or two when the phone's text is large, so the
	/// tiles' words fit.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ThingTileLayout
	{
		/// <summary>
		/// The phone's text size, as a multiple of the normal size, from which the tiles go two in a row.
		/// </summary>
		public const double TwoPerRowFromScale = 1.2;

		/// <summary>
		/// Gets how many tiles go in a row.
		/// </summary>
		/// <param name="TextScale">The phone's text size, as a multiple of the normal size.</param>
		/// <returns>4, or 2 with large text.</returns>
		public static int PerRowFor(double TextScale)
		{
			return double.IsFinite(TextScale) && TextScale >= TwoPerRowFromScale ? 2 : 4;
		}
	}
}
