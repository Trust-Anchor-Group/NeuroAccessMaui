using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that the number of people who have confirmed the user belongs to the application the status page shows.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycConfirmedCountTests
{
	private const string shownId = "2f1c9a@legal.example.org";
	private const string otherId = "77b0e4@legal.example.org";

	/// <summary>Uses the profile's count for the application the profile holds.</summary>
	[TestMethod]
	public void Test_01_ProfilesApplication_UsesTheCount()
	{
		Assert.AreEqual(2, KycStatusRules.ConfirmedCountFor(shownId, shownId, 2));
		Assert.AreEqual(2, KycStatusRules.ConfirmedCountFor(shownId, shownId.ToUpperInvariant(), 2));
	}

	/// <summary>Shows no confirmations for another application, or when the profile holds none.</summary>
	[TestMethod]
	public void Test_02_OtherApplication_CountsNone()
	{
		Assert.AreEqual(0, KycStatusRules.ConfirmedCountFor(shownId, otherId, 2));
		Assert.AreEqual(0, KycStatusRules.ConfirmedCountFor(shownId, null, 2));
		Assert.AreEqual(0, KycStatusRules.ConfirmedCountFor(null, shownId, 2));
	}

	/// <summary>Never shows a negative count.</summary>
	[TestMethod]
	public void Test_03_NegativeCount_IsNone()
	{
		Assert.AreEqual(0, KycStatusRules.ConfirmedCountFor(shownId, shownId, -1));
	}

	/// <summary>Keeps another application's confirmations from making the page wait for people: the state then says checking.</summary>
	[TestMethod]
	public void Test_04_OtherApplication_StaysChecking()
	{
		int Confirmed = KycStatusRules.ConfirmedCountFor(shownId, otherId, 3);

		Assert.AreEqual(KycStatusState.Checking, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, null, Confirmed));
		Assert.AreEqual(KycStatusState.WaitingForPeople,
			KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, null, KycStatusRules.ConfirmedCountFor(shownId, shownId, 3)));
	}
}
