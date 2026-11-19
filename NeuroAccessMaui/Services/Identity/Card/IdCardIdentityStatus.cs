namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The state of the identity the app uses for the user, as the ID card sees it. It mirrors the server's identity states
	/// without depending on them.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum IdCardIdentityStatus
	{
		/// <summary>
		/// The app has no identity for the user.
		/// </summary>
		None,

		/// <summary>
		/// The identity was sent and waits for the provider's approval.
		/// </summary>
		Created,

		/// <summary>
		/// The identity is approved. It can still have passed its last valid day.
		/// </summary>
		Approved,

		/// <summary>
		/// The identity was not approved.
		/// </summary>
		Rejected,

		/// <summary>
		/// The identity was replaced or revoked.
		/// </summary>
		Obsoleted,

		/// <summary>
		/// The identity was reported as misused.
		/// </summary>
		Compromised
	}
}
