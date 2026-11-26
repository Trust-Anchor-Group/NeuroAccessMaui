namespace NeuroAccessMaui.Services.UI
{
	/// <summary>
	/// Works out how far the keyboard reaches above the bottom safe area a page already keeps clear, which is the room the
	/// shell adds below a page, the popup layer and the toast layer while the keyboard is open.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The platforms report the keyboard's height differently. iOS measures it from the bottom of the screen, home indicator
	/// included. Android leaves out the system bar at the bottom of the screen, which lies under the keyboard. The keyboard's
	/// top edge is therefore the reported height on iOS, and the reported height plus the bottom system bar on Android.
	/// </para>
	/// <para>
	/// A page's own bottom safe area already keeps that much clear, so only the rest is added. A page that leaves its bottom
	/// edge to itself keeps nothing clear, and gets the whole distance to the keyboard's top edge.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KeyboardOverlap
	{
		/// <summary>
		/// Gets how far the keyboard reaches above the bottom safe area a page keeps clear.
		/// </summary>
		/// <param name="KeyboardHeight">The keyboard's height as the platform reports it, or 0 while it is closed.</param>
		/// <param name="HeightIncludesBottomBar">If the reported height is measured from the bottom of the screen, bottom system
		/// bar included, as on iOS. On Android it is not.</param>
		/// <param name="BottomBarInset">The height of the system bar at the bottom of the screen.</param>
		/// <param name="PageBottomSafeArea">The bottom safe area the page keeps clear itself.</param>
		/// <returns>The room to add, never negative, and 0 while the keyboard is closed.</returns>
		public static double AboveSafeArea(double KeyboardHeight, bool HeightIncludesBottomBar, double BottomBarInset,
			double PageBottomSafeArea)
		{
			double Height = Usable(KeyboardHeight);
			if (Height <= 0)
				return 0;

			double KeyboardTop = HeightIncludesBottomBar ? Height : Height + Usable(BottomBarInset);

			return Math.Max(0, KeyboardTop - Usable(PageBottomSafeArea));
		}

		/// <summary>
		/// Treats a length the platform could not give, such as one that is not known yet, as no length.
		/// </summary>
		/// <param name="Length">The length.</param>
		/// <returns>The length, or 0 when it is negative or not a number.</returns>
		private static double Usable(double Length)
		{
			return double.IsNaN(Length) || double.IsInfinity(Length) || Length < 0 ? 0 : Length;
		}
	}
}
