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
	/// <param name="CopyValue">What copying the detail copies, when it differs from what is shown, such as a name as the ID
	/// writes it. The shown value is copied if <c>null</c>.</param>
	public sealed class IdentityFieldItem(string Key, string Label, string Value, bool ShowsDivider, string? CopyValue = null)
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

		/// <summary>
		/// What copying the detail copies: the value as the ID holds it where it is shown otherwise, such as a name.
		/// </summary>
		public string CopyValue { get; } = CopyValue ?? Value;
	}
}
