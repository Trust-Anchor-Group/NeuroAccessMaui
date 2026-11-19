namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Decides how the PIN sheet and the fingerprint or face prompt word their request, from why the user is asked.
	/// </summary>
	/// <remarks>
	/// A payment says that a payment is confirmed; the line with the amount and who gets it is shown with it. Only a
	/// purpose that signs something speaks of a signature that can't be taken back. Everything else, such as unlocking the
	/// app, changing the PIN or viewing the ID, asks for the PIN in plain words.
	/// </remarks>
	public static class PromptWording
	{
		/// <summary>
		/// The ways a prompt can word its request.
		/// </summary>
		public enum Kind
		{
			/// <summary>
			/// Plain words: enter the PIN, to unlock or to go on.
			/// </summary>
			Unlock,

			/// <summary>
			/// Confirm a payment: money is sent, accepted or shown as a code someone can take.
			/// </summary>
			Payment,

			/// <summary>
			/// Confirm a signature: something is signed with the user's keys, which can't be taken back.
			/// </summary>
			Signature
		}

		/// <summary>
		/// Gets how a prompt words its request.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <returns>The wording.</returns>
		public static Kind For(AuthenticationPurpose Purpose)
		{
			return Purpose switch
			{
				AuthenticationPurpose.PayOnline or
				AuthenticationPurpose.PayOffline or
				AuthenticationPurpose.SendPayment or
				AuthenticationPurpose.AcceptEDalerUri or
				AuthenticationPurpose.SubmitEDalerUri or
				AuthenticationPurpose.ShowUriAsQr => Kind.Payment,

				AuthenticationPurpose.SignContract or
				AuthenticationPurpose.SignPetition or
				AuthenticationPurpose.SignApplication or
				AuthenticationPurpose.RequestPeerReview or
				AuthenticationPurpose.TagSignature or
				AuthenticationPurpose.PetitionForSignatureReceived or
				AuthenticationPurpose.AcceptPetitionRequest or
				AuthenticationPurpose.PetitionIdentity or
				AuthenticationPurpose.AcceptPeerReview or
				AuthenticationPurpose.DeclinePeerReview or
				AuthenticationPurpose.AuthenticateReviewer or
				AuthenticationPurpose.ProposeContract => Kind.Signature,

				_ => Kind.Unlock
			};
		}
	}
}
