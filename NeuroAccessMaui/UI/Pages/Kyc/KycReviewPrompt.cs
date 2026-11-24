using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Asks the user, with <see cref="KycAddReviewSheet"/>, if a confirmation of their details is added to their application.
	/// </summary>
	public sealed class KycReviewPrompt : IKycReviewPrompt
	{
		/// <inheritdoc/>
		public Task<bool> AskToAddConfirmationAsync(string? ConfirmedBy)
		{
			return MainThread.InvokeOnMainThreadAsync(() => KycAddReviewSheet.AskAsync(ConfirmedBy));
		}
	}
}
