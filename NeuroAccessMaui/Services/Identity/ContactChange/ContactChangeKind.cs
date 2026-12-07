namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// What the user changes on their ID: the phone number or the email address. Either one gives a new ID that replaces the
	/// current one.
	/// </summary>
	public enum ContactChangeKind
	{
		/// <summary>
		/// The phone number, and with it maybe the country.
		/// </summary>
		Phone,

		/// <summary>
		/// The email address.
		/// </summary>
		EMail
	}
}
