namespace NeuroAccessMaui.UI.Popups
{
	/// <summary>
	/// Works out how tall a bottom sheet may be, how it meets the bottom of the screen, and the height a sheet that keeps its
	/// opening height holds on to.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The popup layer keeps popups clear of the system bars and the keyboard by padding itself with the current page's safe
	/// area, and with the room the keyboard takes while it is open. A page can leave its bottom edge to its own layout, as the
	/// main page does for its tab bar, so that padding holds the bottom system bar on some pages and not on others.
	/// </para>
	/// <para>
	/// A sheet at the bottom therefore reaches down past the part of that padding the system bar can take, and keeps its
	/// content clear of the bar with its own padding instead, so it looks the same on every page. While the keyboard is open,
	/// the part it reaches past lies behind the keyboard, and the content stays above the keyboard.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class BottomSheetSizing
	{
		/// <summary>
		/// The most of the popup's own height a sheet takes. The popup fills the popup layer inside its padding, and, for a
		/// sheet at the bottom, also the part of that padding the sheet reaches past. Content taller than that scrolls inside
		/// the sheet.
		/// </summary>
		public const double MaxHeightFraction = 0.9;

		/// <summary>
		/// The room below a sheet's content, above the bottom system bar.
		/// </summary>
		public const double SpaceBelowContent = 28;

		/// <summary>
		/// Gets where a sheet's bottom edge goes, and its padding below its content. A sheet at the bottom reaches down past
		/// the popup layer's bottom padding by as much as the bottom system bar takes of it, and pads its content clear of
		/// the bar. A sheet placed anywhere else does neither.
		/// </summary>
		/// <param name="Placement">Where the sheet is placed.</param>
		/// <param name="LayerBottomPadding">The popup layer's bottom padding: the page's bottom safe area, and the room the
		/// keyboard takes while it is open.</param>
		/// <param name="BottomInset">The height of the system bar at the bottom of the screen, such as the navigation bar or
		/// the home indicator.</param>
		/// <returns>The popup's bottom margin, negative when the sheet reaches down past the layer's padding, and the sheet's
		/// padding below its content.</returns>
		public static (double BottomMargin, double BottomPadding) BottomEdge(PopupPlacement Placement, double LayerBottomPadding,
			double BottomInset)
		{
			if (!IsAtBottom(Placement))
				return (0, SpaceBelowContent);

			double Inset = Usable(BottomInset);
			double Reach = Math.Min(Usable(LayerBottomPadding), Inset);

			return (Reach > 0 ? -Reach : 0, SpaceBelowContent + Inset);
		}

		/// <summary>
		/// Gets the least height of the scroll view of a sheet that keeps its opening height: the height it opened with, but
		/// never more than the sheet's height limit leaves room for, which shrinks while the keyboard is open.
		/// </summary>
		/// <param name="OpenedHeight">The scroll view's height once the sheet had appeared.</param>
		/// <param name="PopupHeight">The popup's own height now.</param>
		/// <param name="HeightFraction">The most of the popup's height the sheet takes, such as
		/// <see cref="MaxHeightFraction"/>.</param>
		/// <param name="SheetVerticalPadding">The sheet's padding above and below its scroll view.</param>
		/// <returns>The height, or 0 when there is no height to keep.</returns>
		public static double KeptScrollHeight(double OpenedHeight, double PopupHeight, double HeightFraction,
			double SheetVerticalPadding)
		{
			double Opened = Usable(OpenedHeight);
			double Popup = Usable(PopupHeight);
			if (Opened <= 0 || Popup <= 0)
				return 0;

			double Room = (Popup * Usable(HeightFraction)) - Usable(SheetVerticalPadding);

			return Math.Max(0, Math.Min(Opened, Room));
		}

		/// <summary>
		/// Gets if a placement puts the sheet against the bottom of the screen.
		/// </summary>
		/// <param name="Placement">The placement.</param>
		/// <returns>If the sheet is at the bottom.</returns>
		private static bool IsAtBottom(PopupPlacement Placement)
		{
			return Placement is PopupPlacement.Bottom or PopupPlacement.BottomLeft or PopupPlacement.BottomRight;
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
