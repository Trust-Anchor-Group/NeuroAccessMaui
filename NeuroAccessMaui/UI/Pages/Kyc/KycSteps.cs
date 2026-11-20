namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Counts the steps of an application for a Personal ID the same way on every page: scanning the document, when the
	/// provider's form uses the document's chip, then each page of the form, then checking and sending.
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
		/// <returns>The number of steps, or 0 when the form shows no page.</returns>
		public static int Total(int VisibleFormPages, bool HasScanStep)
		{
			if (VisibleFormPages <= 0)
				return 0;

			return (HasScanStep ? 1 : 0) + VisibleFormPages + 1;
		}

		/// <summary>
		/// Gets the number of a step of the form.
		/// </summary>
		/// <param name="FormPosition">Where the form is: 1 for its first shown page, and one more than the number of shown
		/// pages for checking and sending. 0 when the form shows no page.</param>
		/// <param name="HasScanStep">If the application starts by scanning the document.</param>
		/// <returns>The step's number, or 0 when the form shows no page.</returns>
		public static int Number(int FormPosition, bool HasScanStep)
		{
			if (FormPosition <= 0)
				return 0;

			return (HasScanStep ? 1 : 0) + FormPosition;
		}

		/// <summary>
		/// Gets the number of the scan step. Scanning the document is the first step. Reading the chip right before the
		/// application is sent is part of the last step, checking and sending.
		/// </summary>
		/// <param name="VisibleFormPages">How many pages of the form are shown.</param>
		/// <param name="ReadsChipBeforeSending">If the chip is read right before the application is sent.</param>
		/// <returns>The step's number, or 0 when the form shows no page.</returns>
		public static int ScanStepNumber(int VisibleFormPages, bool ReadsChipBeforeSending)
		{
			int StepTotal = Total(VisibleFormPages, true);
			if (StepTotal == 0)
				return 0;

			return ReadsChipBeforeSending ? StepTotal : 1;
		}
	}
}
