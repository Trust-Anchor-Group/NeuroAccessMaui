namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What a withdrawal does once the user has confirmed it, after the application is checked again.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycWithdrawCheck
	{
		/// <summary>
		/// The application is the one the user confirmed, and it still waits for review, so it is withdrawn.
		/// </summary>
		Withdraw,

		/// <summary>
		/// The application changed while the user confirmed, for example it was approved and is being made into the ID, so
		/// nothing is withdrawn.
		/// </summary>
		Changed
	}
}
