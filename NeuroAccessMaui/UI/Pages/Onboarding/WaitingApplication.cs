namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// What is known about an identity application at the provider that the step that sets up the basic ID sent before, and
	/// might continue or take in instead of applying again.
	/// </summary>
	/// <param name="Id">The application's identifier.</param>
	/// <param name="IsPending">If it waits for the provider, in the Created state.</param>
	/// <param name="IsApproved">If the provider has approved it, in the Approved state.</param>
	/// <param name="HasOwner">If an ID application on the phone follows it, by its identifier or by its link to a preview.</param>
	/// <param name="HasPreviewLink">If it links to a preview, which makes it a final application of an ID application.</param>
	/// <param name="CanSignWithCurrentKeys">If the phone's keys can sign for it.</param>
	/// <param name="Details">The phone number, email address and country it carries.</param>
	public sealed record WaitingApplication(
		string Id,
		bool IsPending,
		bool IsApproved,
		bool HasOwner,
		bool HasPreviewLink,
		bool CanSignWithCurrentKeys,
		ApplicationDetails Details);
}
