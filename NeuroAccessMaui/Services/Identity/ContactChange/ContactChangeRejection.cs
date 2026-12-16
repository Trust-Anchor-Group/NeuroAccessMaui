namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// Why the provider turned down the new ID, in the few kinds the user is told about.
	/// </summary>
	public enum ContactChangeRejection
	{
		/// <summary>
		/// No reason is known, or it is one the user can't act on.
		/// </summary>
		Other,

		/// <summary>
		/// The phone number or email address could not be confirmed with the codes, as when they grew old or came from another
		/// network.
		/// </summary>
		Codes,

		/// <summary>
		/// The provider gives no IDs for the new ID's country.
		/// </summary>
		Country
	}
}
