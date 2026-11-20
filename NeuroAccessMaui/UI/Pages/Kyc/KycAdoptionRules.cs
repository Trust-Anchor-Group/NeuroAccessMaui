namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Decides what happens with an application that already waits for review on the server when the user sends a new one.
	/// </summary>
	/// <remarks>
	/// <para>
	/// An application is only taken in when the phone's keys can sign for it: once approved it becomes the ID in use, and an
	/// ID the phone can't sign for would replace one it can. A final application made from a preview, which links to that
	/// preview, belongs to the application that sent the preview, and is never given to another one. In both cases the new
	/// application is sent as usual.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycAdoptionRules
	{
		/// <summary>
		/// Decides what happens with the waiting application.
		/// </summary>
		/// <param name="HasOwner">If an application on the phone follows the waiting one, by its identifier or by its link to
		/// a preview.</param>
		/// <param name="HasPreviewLink">If the waiting application links to a preview, which makes it a final application.</param>
		/// <param name="CanSignWithCurrentKeys">If the phone's keys can sign for the waiting application.</param>
		/// <returns>What happens.</returns>
		public static KycAdoptionDecision Decide(bool HasOwner, bool HasPreviewLink, bool CanSignWithCurrentKeys)
		{
			if (!CanSignWithCurrentKeys)
				return KycAdoptionDecision.SendNormally;

			if (HasOwner)
				return KycAdoptionDecision.ShowOwner;

			return HasPreviewLink ? KycAdoptionDecision.SendNormally : KycAdoptionDecision.AttachToCurrent;
		}
	}
}
