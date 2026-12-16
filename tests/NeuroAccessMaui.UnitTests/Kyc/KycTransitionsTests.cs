using NeuroAccessMaui.Services.Kyc.Domain;

namespace NeuroAccessMaui.UnitTests.Kyc
{
	/// <summary>Checks form navigation independently of field values and the UI.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class KycTransitionsTests
	{
		/// <summary>Skips hidden pages in both directions and keeps the first page when there is no previous page.</summary>
		[TestMethod]
		public void Test_01_MoveBetweenVisiblePages()
		{
			KycNavigationSnapshot First = new(1, -1, KycFlowState.Form);
			int[] Visible = [1, 4, 6];
			KycNavigationSnapshot Next = KycTransitions.Advance(First, Visible, false);

			Assert.AreEqual(First with { CurrentPageIndex = 4 }, Next);
			Assert.AreEqual(First, KycTransitions.Back(Next, Visible));
			Assert.AreEqual(First, KycTransitions.Back(First, Visible));
		}

		/// <summary>An ID contents step preserves the return page, even when later pages become visible.</summary>
		[TestMethod]
		public void Test_02_IdContentsPreservesAnchor()
		{
			KycNavigationSnapshot Form = new(3, 1, KycFlowState.Form);
			KycNavigationSnapshot Contents = KycTransitions.EnterIdContents(Form, 3);
			KycNavigationSnapshot Summary = KycTransitions.Advance(Contents, [1, 3], false);

			Assert.AreEqual(new KycNavigationSnapshot(1, 1, KycFlowState.IdContents), Contents);
			Assert.AreEqual(Contents with { State = KycFlowState.Summary }, Summary);
			Assert.AreEqual(Form with { CurrentPageIndex = 1 }, KycTransitions.Back(Summary, [1, 3]));
			Assert.AreEqual(Summary, KycTransitions.EnterSummary(Summary, false));
		}

		/// <summary>Opening a submitted application saves an anchor, while reaching the end leaves the old anchor intact.</summary>
		[TestMethod]
		public void Test_03_SubmittedApplicationShowsPendingSummary()
		{
			KycNavigationSnapshot Form = new(4, -1, KycFlowState.Form);
			KycNavigationSnapshot Pending = Form with { State = KycFlowState.PendingSummary };

			Assert.AreEqual(Pending, KycTransitions.Advance(Form, [2, 4], true));
			Assert.AreEqual(Pending, KycTransitions.Advance(Pending, [2, 4, 5], true));
			Assert.AreEqual(Pending with { AnchorPageIndex = 4 }, KycTransitions.EnterSummary(Form, true));
		}
	}
}
