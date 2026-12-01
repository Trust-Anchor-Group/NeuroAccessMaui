namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Which sections of the application status page show for an application, besides its heading: the compact layout of an
	/// application an operator reviews, with its card of the details still open, the Already confirmed row and the card of
	/// what the user can do with the application, or the quiet links the other states keep.
	/// </summary>
	/// <remarks>
	/// <para>
	/// An application is in review when the automatic check left details open and it waits for confirmation. The page then
	/// shows the open details as chips in one card, with the confirmed details folded into one row under them, and the
	/// actions as full-width rows in a card of their own. While a review service works on the application, the page shows the
	/// service instead of the card of open details, and can't send the application again. In every other state, seeing what
	/// was sent and withdrawing stay quiet links in the page.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it. <see cref="KycStatusRules.SectionsOf"/> makes it.
	/// </para>
	/// </remarks>
	public sealed class KycStatusSections
	{
		/// <summary>
		/// No section shows, as when the status could not be read.
		/// </summary>
		public static readonly KycStatusSections None = new KycStatusSections(false, false, false, false, false, false, false);

		/// <summary>
		/// Initializes a new instance of the <see cref="KycStatusSections"/> class.
		/// </summary>
		/// <param name="IsInReview">If the page shows the application in review, in its compact layout.</param>
		/// <param name="ShowsOpenDetails">If the card of the details an operator checks shows.</param>
		/// <param name="ShowsAlreadyConfirmed">If the Already confirmed row shows in that card.</param>
		/// <param name="ShowsSendAgainRow">If the card of the application offers to send it again without the open details.</param>
		/// <param name="ShowsWithdrawRow">If the card of the application offers to withdraw it.</param>
		/// <param name="ShowsSentLink">If the quiet link that opens what was sent shows, outside review.</param>
		/// <param name="ShowsWithdrawLink">If the quiet link that withdraws the application shows, outside review.</param>
		public KycStatusSections(bool IsInReview, bool ShowsOpenDetails, bool ShowsAlreadyConfirmed, bool ShowsSendAgainRow,
			bool ShowsWithdrawRow, bool ShowsSentLink, bool ShowsWithdrawLink)
		{
			this.IsInReview = IsInReview;
			this.ShowsOpenDetails = ShowsOpenDetails;
			this.ShowsAlreadyConfirmed = ShowsAlreadyConfirmed;
			this.ShowsSendAgainRow = ShowsSendAgainRow;
			this.ShowsWithdrawRow = ShowsWithdrawRow;
			this.ShowsSentLink = ShowsSentLink;
			this.ShowsWithdrawLink = ShowsWithdrawLink;
		}

		/// <summary>
		/// Gets a value indicating whether the page shows the application in review, in its compact layout: the automatic
		/// check left details open, and an operator reviews them.
		/// </summary>
		public bool IsInReview { get; }

		/// <summary>
		/// Gets a value indicating whether the card of the details an operator checks shows, each detail as a chip.
		/// </summary>
		public bool ShowsOpenDetails { get; }

		/// <summary>
		/// Gets a value indicating whether the Already confirmed row shows under the open details, folded.
		/// </summary>
		public bool ShowsAlreadyConfirmed { get; }

		/// <summary>
		/// Gets a value indicating whether the card of the application shows, with its row that opens what was sent.
		/// </summary>
		public bool ShowsApplicationCard => this.IsInReview;

		/// <summary>
		/// Gets a value indicating whether the card of the application offers to send it again without the open details.
		/// </summary>
		public bool ShowsSendAgainRow { get; }

		/// <summary>
		/// Gets a value indicating whether the card of the application offers to withdraw it, in the danger colour.
		/// </summary>
		public bool ShowsWithdrawRow { get; }

		/// <summary>
		/// Gets a value indicating whether the quiet link that opens what was sent shows. In review, the card of the
		/// application has a row for it instead.
		/// </summary>
		public bool ShowsSentLink { get; }

		/// <summary>
		/// Gets a value indicating whether the quiet link that withdraws the application shows. In review, the card of the
		/// application has a row for it instead.
		/// </summary>
		public bool ShowsWithdrawLink { get; }
	}
}
