using System.Collections.Generic;

namespace NeuroAccessMaui.Services.Kyc.Domain
{
	/// <summary>
	/// Computes navigation changes from the current step and the pages visible in the form.
	/// </summary>
	internal static class KycTransitions
	{
		/// <summary>
		/// Advances to the next visible page, or the summary after the form or ID contents.
		/// </summary>
		/// <param name="Nav">Current navigation state.</param>
		/// <param name="VisibleIndices">Visible page indices in form order.</param>
		/// <param name="ApplicationSent">Whether the application has been submitted.</param>
		/// <returns>The next step, keeping the anchor for the trip back.</returns>
		internal static KycNavigationSnapshot Advance(KycNavigationSnapshot Nav, IReadOnlyList<int> VisibleIndices, bool ApplicationSent)
		{
			if (Nav.State is KycFlowState.Summary or KycFlowState.PendingSummary)
				return Nav;

			if (Nav.State != KycFlowState.IdContents)
			{
				foreach (int Index in VisibleIndices)
				{
					if (Index > Nav.CurrentPageIndex)
						return Nav with { CurrentPageIndex = Index };
				}
			}

			return Nav with { State = ApplicationSent ? KycFlowState.PendingSummary : KycFlowState.Summary };
		}

		/// <summary>
		/// Returns from the summary or ID contents to the anchor, or steps back through the form.
		/// </summary>
		/// <param name="Nav">Current navigation state.</param>
		/// <param name="VisibleIndices">Visible page indices in form order.</param>
		/// <returns>The previous step, or the same step at the start of the form.</returns>
		internal static KycNavigationSnapshot Back(KycNavigationSnapshot Nav, IReadOnlyList<int> VisibleIndices)
		{
			if (Nav.State is KycFlowState.Summary or KycFlowState.IdContents)
			{
				int Anchor = Nav.AnchorPageIndex >= 0 ? Nav.AnchorPageIndex : Nav.CurrentPageIndex;
				return Nav with { State = KycFlowState.Form, CurrentPageIndex = Anchor };
			}

			for (int i = VisibleIndices.Count - 1; i >= 0; i--)
			{
				if (VisibleIndices[i] < Nav.CurrentPageIndex)
					return Nav with { CurrentPageIndex = VisibleIndices[i] };
			}

			return Nav;
		}

		/// <summary>
		/// Enters the step where the user chooses which optional details the finished identity shows.
		/// </summary>
		/// <param name="Nav">Current navigation state.</param>
		/// <param name="AnchorPageIndex">Return page if none has been saved yet.</param>
		/// <returns>The ID contents step with the original anchor preserved.</returns>
		internal static KycNavigationSnapshot EnterIdContents(KycNavigationSnapshot Nav, int AnchorPageIndex)
		{
			int Anchor = Nav.AnchorPageIndex >= 0 ? Nav.AnchorPageIndex : AnchorPageIndex;
			return Nav with { State = KycFlowState.IdContents, AnchorPageIndex = Anchor, CurrentPageIndex = Anchor >= 0 ? Anchor : Nav.CurrentPageIndex };
		}

		/// <summary>
		/// Opens the summary explicitly, saving the current page as the return point.
		/// </summary>
		/// <param name="Nav">Current navigation state.</param>
		/// <param name="ApplicationSent">Whether the application has been submitted.</param>
		/// <returns>The summary for the application.</returns>
		internal static KycNavigationSnapshot EnterSummary(KycNavigationSnapshot Nav, bool ApplicationSent)
		{
			if (Nav.State == KycFlowState.Summary)
				return Nav;

			return Nav with { State = ApplicationSent ? KycFlowState.PendingSummary : KycFlowState.Summary, AnchorPageIndex = Nav.CurrentPageIndex };
		}
	}
}
