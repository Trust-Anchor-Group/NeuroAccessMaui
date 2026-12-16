namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Asks the user, in the app's own look, if a confirmation of their details by a person or a review service is added to
	/// their application. The UI implements it, so services never build screens themselves.
	/// </summary>
	public interface IKycReviewPrompt
	{
		/// <summary>
		/// Asks if the confirmation is added. Adding it signs with the user's keys, so the caller has the user confirm with the
		/// PIN afterwards.
		/// </summary>
		/// <param name="ConfirmedBy">The name of the person or service that confirmed the details, if known.</param>
		/// <returns>If the user chose to add it; closing the question keeps it for later.</returns>
		Task<bool> AskToAddConfirmationAsync(string? ConfirmedBy);
	}
}
