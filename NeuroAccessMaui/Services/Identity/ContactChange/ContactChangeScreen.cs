namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// What the page that changes the phone number or email address shows.
	/// </summary>
	public enum ContactChangeScreen
	{
		/// <summary>
		/// The new phone number or email address, with Send code.
		/// </summary>
		Form,

		/// <summary>
		/// Nothing can be changed now, since an application for another ID waits, or the ID is not approved.
		/// </summary>
		Blocked,

		/// <summary>
		/// The application for the new ID is being sent or checked.
		/// </summary>
		Working,

		/// <summary>
		/// The check takes longer than usual. The user may leave and come back.
		/// </summary>
		Slow,

		/// <summary>
		/// The new ID is in use.
		/// </summary>
		Approved,

		/// <summary>
		/// The new ID was not approved, and the current ID still works.
		/// </summary>
		Rejected,

		/// <summary>
		/// The application could not be sent, and the current ID still works.
		/// </summary>
		Failed
	}
}
