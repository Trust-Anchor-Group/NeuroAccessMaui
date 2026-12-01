namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// What the ID card's action button does, besides Show my ID.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum IdCardAction
	{
		/// <summary>
		/// The card has no action button.
		/// </summary>
		None,

		/// <summary>
		/// Starts an application for a Personal ID, from the basic ID.
		/// </summary>
		GetPersonalId,

		/// <summary>
		/// Starts a new application to renew a Personal ID that expires soon or has expired.
		/// </summary>
		Renew,

		/// <summary>
		/// Confirms the phone number and email address again, to get a new basic ID or keep the one the user has.
		/// </summary>
		ConfirmPhoneAndEmail,

		/// <summary>
		/// Opens the status of the ID in use, while it waits for approval.
		/// </summary>
		SeeStatus,

		/// <summary>
		/// Opens the ID in use that was not approved, where the user applies again.
		/// </summary>
		ApplyAgain
	}
}
