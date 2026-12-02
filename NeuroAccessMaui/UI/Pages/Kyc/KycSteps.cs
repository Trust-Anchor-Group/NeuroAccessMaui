namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Counts the steps of an application for a Personal ID the same way on every page: scanning the document, when the
	/// provider's form uses the document's chip, then each page of the form, then choosing what the ID shows, when the form
	/// lets the user leave details off, then checking and sending. The step bar draws them; no text counts them.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class KycSteps
	{
		/// <summary>
		/// Gets the number of steps.
		/// </summary>
		/// <param name="VisibleFormPages">How many pages of the form are shown.</param>
		/// <param name="HasScanStep">If the application starts by scanning the document, to read its chip.</param>
		/// <param name="HasKeepStep">If the user chooses what the ID shows in a step of its own, before checking and
		/// sending.</param>
		/// <returns>The number of steps, or 0 when the form shows no page.</returns>
		public static int Total(int VisibleFormPages, bool HasScanStep, bool HasKeepStep)
		{
			if (VisibleFormPages <= 0)
				return 0;

			return (HasScanStep ? 1 : 0) + VisibleFormPages + (HasKeepStep ? 1 : 0) + 1;
		}

		/// <summary>
		/// Gets the number of a step of the form.
		/// </summary>
		/// <param name="FormPosition">Where the form is: 1 for its first shown page, one more than the number of shown pages
		/// for choosing what the ID shows, when there is such a step, and one more again for checking and sending. 0 when the
		/// form shows no page.</param>
		/// <param name="HasScanStep">If the application starts by scanning the document.</param>
		/// <returns>The step's number, or 0 when the form shows no page.</returns>
		public static int Number(int FormPosition, bool HasScanStep)
		{
			if (FormPosition <= 0)
				return 0;

			return (HasScanStep ? 1 : 0) + FormPosition;
		}
	}
}
