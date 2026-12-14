using System;

namespace NeuroAccessMaui.UI.Controls
{
	/// <summary>
	/// The space occupied by a group of actions and each of its visible buttons.
	/// </summary>
	/// <param name="Width">The width of the group, excluding padding.</param>
	/// <param name="ButtonWidth">The width of each visible button.</param>
	/// <param name="Stacked">Whether each button needs its own row.</param>
	internal readonly record struct ActionButtonSizing(double Width, double ButtonWidth, bool Stacked)
	{
		/// <summary>
		/// Space between adjacent actions, horizontally or vertically.
		/// </summary>
		public const double Spacing = 8;

		/// <summary>
		/// Fits equal columns only when the widest button can fit in any column.
		/// </summary>
		/// <param name="AvailableWidth">The space inside the group, which may be unbounded during measurement.</param>
		/// <param name="Count">Number of visible actions.</param>
		/// <param name="WidestButton">The largest unconstrained width of any visible action.</param>
		/// <returns>The group width, button width and arrangement.</returns>
		public static ActionButtonSizing Calculate(double AvailableWidth, int Count, double WidestButton)
		{
			if (Count == 0)
				return default;

			double Gaps = (Count - 1) * Spacing;
			double Required = Count * WidestButton + Gaps;
			double Width = double.IsFinite(AvailableWidth) ? Math.Max(0, AvailableWidth) : Required;
			bool Stacked = Count > 1 && Width < Required;

			return new ActionButtonSizing(Width, Stacked ? Width : (Width - Gaps) / Count, Stacked);
		}
	}
}
