namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Decides, before anything is asked, withdrawn or sent, if the application that waits for review can be replaced by one
	/// without the details that wait for a person to check them, and, after the withdrawal, when the user is told that the
	/// replacement was not sent. The replacement must carry what was sent, minus only those details, so nothing weaker is ever
	/// sent in its place.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A chip check is tied to the application it was made for: the chip is read with a key made from that application's
	/// identifier. A new application can't carry it, whatever the provider's form now says about the chip, and needs a chip
	/// check of its own, which needs a new reserved preview. That can't be made while the application that waits for review
	/// is kept, so such an application is never replaced in place: nothing is withdrawn, and the user is told why and what to
	/// do instead.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycReplaceRules
	{
		/// <summary>
		/// Checks if the replacement can be sent in the state it has once the details are left out.
		/// </summary>
		/// <param name="Facts">The facts.</param>
		/// <returns>Replace, or why not.</returns>
		public static KycReplaceCheck Check(KycReplaceFacts Facts)
		{
			if (!Facts.MayWithdraw)
				return KycReplaceCheck.NotNow;

			if (!Facts.HasDetailsToLeaveOut)
				return KycReplaceCheck.NothingToLeaveOut;

			if (Facts.HasChipCheck)
				return KycReplaceCheck.CarriesChipCheck;

			// Sending is held back without a chip check whenever the form requires one, in either mode.
			if (Facts.ChipEnabled && Facts.ChipRequired)
				return KycReplaceCheck.ChipRequired;

			if (Facts.IsPreview && Facts.ChipEnabled && Facts.PhoneReadsChips && Facts.HasScannedDocument)
				return KycReplaceCheck.ChipReadFirst;

			return KycReplaceCheck.Replace;
		}

		/// <summary>
		/// Gets if another application that waits for review stops the act. Replace acts only on the application the page
		/// shows, so it stops for any other one, and never takes it over.
		/// </summary>
		/// <param name="Replacing">If the user is replacing the application the page shows.</param>
		/// <param name="Found">What the server's list of the user's own applications showed.</param>
		/// <returns>If the act stops.</returns>
		public static bool OtherApplicationStops(bool Replacing, KycSendCheckKind Found)
		{
			return Replacing && Found != KycSendCheckKind.Send;
		}

		/// <summary>
		/// Gets if the user is told that the waiting application was withdrawn and the new one was not sent. Once the
		/// withdrawal is done, any end other than a sent application is told, so the user is never left with no application
		/// and no word of it.
		/// </summary>
		/// <param name="Withdrawal">How the withdrawal ended.</param>
		/// <param name="Sent">If the new application was sent.</param>
		/// <returns>If the user is told.</returns>
		public static bool ReportsNotSent(KycWithdrawOutcome Withdrawal, bool Sent)
		{
			return Withdrawal == KycWithdrawOutcome.Withdrawn && !Sent;
		}
	}
}
