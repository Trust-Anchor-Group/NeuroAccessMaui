namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Decides what it means when the server ends a preview identity. The server removes a preview some days after it was
	/// made, whatever its state, and marks it obsoleted just before. The user never obsoletes a preview that waits:
	/// withdrawing it turns it down instead. So a preview that is obsoleted before it was finished ran out of time.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class KycPreviewEndRules
	{
		/// <summary>
		/// Gets if an application ran out of time when its preview is obsoleted: the final application made from the preview
		/// was not sent, and the preview had not already ended. A final application that was sent goes on without its preview,
		/// and a preview that was turned down keeps the end it had.
		/// </summary>
		/// <param name="HasFinalApplication">If the final application made from the approved preview has been sent.</param>
		/// <param name="StateBefore">The preview's state as the phone knew it before it was obsoleted, or null when it is not
		/// known.</param>
		/// <returns>If the application ran out of time.</returns>
		public static bool RanOutOfTime(bool HasFinalApplication, KycServerState? StateBefore)
		{
			return !HasFinalApplication && StateBefore != KycServerState.Ended;
		}

		/// <summary>
		/// Gets if an update of a preview is left out because the preview had already ended. Only the update that it is
		/// obsoleted is left out: it tells nothing new, and the application keeps what it showed, such as a review that asks
		/// for changes. The server always obsoletes a preview last, so a turn-down that arrives after it is older news that
		/// was handled late, and it still counts.
		/// </summary>
		/// <param name="EndedBefore">If the preview had ended, as the phone knew it before the update: turned down, obsoleted
		/// or reported as misused.</param>
		/// <param name="ObsoletedNow">If the update says the preview is obsoleted.</param>
		/// <returns>If the update is left out.</returns>
		public static bool KeepsEndedPreview(bool EndedBefore, bool ObsoletedNow)
		{
			return EndedBefore && ObsoletedNow;
		}
	}
}
