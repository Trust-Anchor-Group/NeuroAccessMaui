namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// What the server holds for an application for a Personal ID, as <see cref="KycChipReadoutRules"/> reads it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycServerState
	{
		/// <summary>
		/// The server could not be asked, such as when the phone is offline.
		/// </summary>
		Unreachable,

		/// <summary>
		/// The server has no such application, or refuses to show it.
		/// </summary>
		NotFound,

		/// <summary>
		/// The application waits: a reserved preview not sent yet, or a sent application the provider still checks.
		/// </summary>
		Created,

		/// <summary>
		/// The provider approved the application.
		/// </summary>
		Approved,

		/// <summary>
		/// The application has ended: rejected, obsoleted or compromised.
		/// </summary>
		Ended
	}
}
