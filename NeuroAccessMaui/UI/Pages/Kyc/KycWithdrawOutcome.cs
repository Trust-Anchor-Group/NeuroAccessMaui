namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// How an attempt to withdraw an application ended.
	/// </summary>
	public enum KycWithdrawOutcome
	{
		/// <summary>
		/// The application was withdrawn.
		/// </summary>
		Withdrawn,

		/// <summary>
		/// The user said no, or did not confirm with the PIN, so nothing was done.
		/// </summary>
		Cancelled,

		/// <summary>
		/// The application changed while the user confirmed, so nothing was done and the user was told.
		/// </summary>
		Changed,

		/// <summary>
		/// Withdrawing failed, and the user was told.
		/// </summary>
		Failed
	}
}
