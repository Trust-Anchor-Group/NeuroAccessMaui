namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Decides, before anything is asked, withdrawn or sent, if the application that waits for review can be replaced by one
	/// without the details that wait for a person to check them. The replacement must carry what was sent, minus only those
	/// details, so nothing weaker is ever sent in its place.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A chip check is tied to the application it was made for: the chip is read with a key made from that application's
	/// identifier. A new application can't carry it, and needs a chip check of its own, which needs a new reserved preview.
	/// That can't be made while the application that waits for review is kept, so such an application is never replaced in
	/// place: nothing is withdrawn, and the user is told why.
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

			if (Facts.IsPreview && Facts.ChipEnabled && NeedsChipCheck(Facts))
				return KycReplaceCheck.NeedsOwnChipCheck;

			return KycReplaceCheck.Replace;
		}

		/// <summary>
		/// Gets if a preview replacement would need a chip check of its own: the application that waits carries one, the
		/// provider requires one, or the form would send the user to read the chip before sending.
		/// </summary>
		/// <param name="Facts">The facts.</param>
		/// <returns>If a chip check of its own is needed.</returns>
		private static bool NeedsChipCheck(KycReplaceFacts Facts)
		{
			return Facts.HasChipCheck ||
				Facts.ChipRequired ||
				(Facts.PhoneReadsChips && Facts.HasScannedDocument);
		}
	}
}
