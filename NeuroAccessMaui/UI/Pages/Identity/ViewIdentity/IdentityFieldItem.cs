namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// One detail of an ID as the ID page lists it, such as "Personal number" and its value. Its automation ids are keyed by
	/// the detail's schema key, never by its value.
	/// </summary>
	/// <param name="Key">The detail's schema key, such as <c>PNR</c>.</param>
	/// <param name="Label">What the detail is, in words.</param>
	/// <param name="Value">The detail's value, as shown.</param>
	/// <param name="ShowsDivider">If a line is drawn above it. Off for the first detail of a card.</param>
	public sealed class IdentityFieldItem(string Key, string Label, string Value, bool ShowsDivider)
	{
		/// <summary>
		/// The detail's schema key, such as <c>PNR</c>.
		/// </summary>
		public string Key { get; } = Key;

		/// <summary>
		/// What the detail is, in words.
		/// </summary>
		public string Label { get; } = Label;

		/// <summary>
		/// The detail's value, as shown.
		/// </summary>
		public string Value { get; } = Value;

		/// <summary>
		/// If a line is drawn above it. Off for the first detail of a card.
		/// </summary>
		public bool ShowsDivider { get; } = ShowsDivider;
	}
}
