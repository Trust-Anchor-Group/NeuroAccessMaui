namespace NeuroAccessMaui.Services.Kyc.Domain
{
	/// <summary>
	/// High-level flow states for the KYC process UI.
	/// </summary>
	public enum KycFlowState
	{
		Form,
		Summary,
		EditingFromSummary,
		RejectedSummary,
		PendingSummary,

		/// <summary>
		/// The user chooses which optional details the finished identity shows. This step sits between the last form page and the summary.
		/// </summary>
		IdContents
	}

	/// <summary>
	/// Navigation snapshot capturing minimal mutable UI navigation state.
	/// </summary>
	/// <param name="CurrentPageIndex">Current visible page index among visible pages.</param>
	/// <param name="AnchorPageIndex">Anchor page to return to when exiting summary/edit flows.</param>
	/// <param name="State">Current flow state.</param>
	public sealed record KycNavigationSnapshot(int CurrentPageIndex, int AnchorPageIndex, KycFlowState State);
}
