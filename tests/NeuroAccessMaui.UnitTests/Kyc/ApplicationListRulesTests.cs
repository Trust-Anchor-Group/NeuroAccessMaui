using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks what a row in the list of the user's applications says: where it is, in the ID card's words, and which
/// date it shows.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ApplicationListRulesTests
{
	/// <summary>Reads the current application as its status page does, and says withdrawn for one the user withdrew.</summary>
	[TestMethod]
	public void Test_01_StateOf_FollowsStatusPage()
	{
		Assert.AreEqual(ApplicationListState.NotSent, ApplicationListRules.StateOf(KycStatusState.NotSent, false));
		Assert.AreEqual(ApplicationListState.Checking, ApplicationListRules.StateOf(KycStatusState.Checking, false));
		Assert.AreEqual(ApplicationListState.WaitingForConfirmation, ApplicationListRules.StateOf(KycStatusState.WaitingForPeople, false));
		Assert.AreEqual(ApplicationListState.NeedsChanges, ApplicationListRules.StateOf(KycStatusState.NeedsChanges, false));
		Assert.AreEqual(ApplicationListState.Approved, ApplicationListRules.StateOf(KycStatusState.Approved, false));
		Assert.AreEqual(ApplicationListState.Replaced, ApplicationListRules.StateOf(KycStatusState.Replaced, false));
		Assert.AreEqual(ApplicationListState.Withdrawn, ApplicationListRules.StateOf(KycStatusState.Replaced, true));
	}

	/// <summary>Says approved for the ID in use, replaced for an approved one no longer in use, withdrawn for one the user
	/// withdrew, and not approved or blocked as the ID's state says.</summary>
	[TestMethod]
	public void Test_02_StateOfEarlier_FromTheIdsState()
	{
		Assert.AreEqual(ApplicationListState.Approved, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Approved, true, false, false));
		Assert.AreEqual(ApplicationListState.Expired, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Approved, true, true, false));
		Assert.AreEqual(ApplicationListState.Replaced, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Approved, false, false, false));
		Assert.AreEqual(ApplicationListState.Replaced, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Obsoleted, false, false, false));
		Assert.AreEqual(ApplicationListState.Withdrawn, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Obsoleted, false, false, true));
		Assert.AreEqual(ApplicationListState.NotApproved, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Rejected, false, false, false));
		Assert.AreEqual(ApplicationListState.Blocked, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Compromised, false, false, false));
	}

	/// <summary>Says withdrawn for an application the user withdrew, which the server turns into a rejected one: on the
	/// current row, where it reads as not approved or as asking for changes, and on an earlier row.</summary>
	[TestMethod]
	public void Test_02a_WithdrawnApplication_ServerRejectsIt()
	{
		KycStatusState Current = KycStatusRules.StateOf(KycApplicationStatusKind.Rejected, null, 0);

		Assert.AreEqual(KycStatusState.NotApproved, Current, "The server turns a withdrawn application into a rejected one.");
		Assert.AreEqual(ApplicationListState.Withdrawn, ApplicationListRules.StateOf(Current, true));
		Assert.AreEqual(ApplicationListState.NotApproved, ApplicationListRules.StateOf(Current, false), "Turned down by the provider.");
		Assert.AreEqual(ApplicationListState.Withdrawn, ApplicationListRules.StateOf(KycStatusState.NeedsChanges, true));
		Assert.AreEqual(ApplicationListState.NeedsChanges, ApplicationListRules.StateOf(KycStatusState.NeedsChanges, false));

		Assert.AreEqual(ApplicationListState.Withdrawn, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Rejected, false, false, true));
		Assert.AreEqual(ApplicationListState.NotApproved, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Rejected, false, false, false));
		Assert.AreEqual(ApplicationListState.Approved, ApplicationListRules.StateOfEarlier(IdCardIdentityStatus.Approved, true, false, true),
			"An ID in use was never withdrawn.");
	}

	/// <summary>Says ran out of time for an application whose preview the server removed, never withdrawn, since the user
	/// never ends an application that way.</summary>
	[TestMethod]
	public void Test_02b_StateOf_RanOutOfTime()
	{
		Assert.AreEqual(ApplicationListState.RanOutOfTime, ApplicationListRules.StateOf(KycStatusState.RanOutOfTime, false));
		Assert.AreEqual(ApplicationListState.RanOutOfTime, ApplicationListRules.StateOf(KycStatusState.RanOutOfTime, true));
		Assert.AreEqual(Tint.Red, ApplicationListRules.TintOf(ApplicationListState.RanOutOfTime));
		Assert.AreEqual("ranoutoftime", ApplicationListRules.KeyOf(ApplicationListState.RanOutOfTime));
	}

	/// <summary>Dates a draft by when it was started, an approved Personal ID by its approval, the basic ID by sign-up, and
	/// everything else by when it was sent.</summary>
	[TestMethod]
	public void Test_03_DateKindOf_StartedSentApprovedOrSignUp()
	{
		Assert.AreEqual(ApplicationDateKind.Started, ApplicationListRules.DateKindOf(ApplicationListState.NotSent, true));
		Assert.AreEqual(ApplicationDateKind.Sent, ApplicationListRules.DateKindOf(ApplicationListState.WaitingForConfirmation, true));
		Assert.AreEqual(ApplicationDateKind.Approved, ApplicationListRules.DateKindOf(ApplicationListState.Approved, true));
		Assert.AreEqual(ApplicationDateKind.Sent, ApplicationListRules.DateKindOf(ApplicationListState.Withdrawn, true));
		Assert.AreEqual(ApplicationDateKind.MadeAtSignUp, ApplicationListRules.DateKindOf(ApplicationListState.Replaced, false));
		Assert.AreEqual(ApplicationDateKind.MadeAtSignUp, ApplicationListRules.DateKindOf(ApplicationListState.Approved, false));
	}

	/// <summary>Gives every state its own stable key and the ID card's tint.</summary>
	[TestMethod]
	public void Test_04_KeyAndTint_PerState()
	{
		HashSet<string> Keys = new(StringComparer.Ordinal);

		foreach (ApplicationListState State in Enum.GetValues<ApplicationListState>())
		{
			string Key = ApplicationListRules.KeyOf(State);
			Assert.IsTrue(Key.Length > 0 && Key == Key.ToLowerInvariant(), State.ToString());
			Assert.IsTrue(Keys.Add(Key), $"The key {Key} is used twice.");
		}

		Assert.AreEqual(Tint.Orange, ApplicationListRules.TintOf(ApplicationListState.WaitingForConfirmation));
		Assert.AreEqual(Tint.Red, ApplicationListRules.TintOf(ApplicationListState.NeedsChanges));
		Assert.AreEqual(Tint.Blue, ApplicationListRules.TintOf(ApplicationListState.Checking));
		Assert.AreEqual(Tint.Grey, ApplicationListRules.TintOf(ApplicationListState.Withdrawn));
		Assert.AreEqual(Tint.Teal, ApplicationListRules.TintOf(ApplicationListState.Approved));
	}
}
