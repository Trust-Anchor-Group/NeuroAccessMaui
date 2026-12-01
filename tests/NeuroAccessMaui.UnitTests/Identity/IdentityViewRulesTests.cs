using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks what the ID page shows for each ID: whose it is, its state, its name, and which actions it offers.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdentityViewRulesTests
{
	private const string ownId = "2c6f4e0a-1111@legal.example.org";
	private const string ownAddress = "elin@example.org";

	/// <summary>Takes the ID the app uses for the user as the user's own ID.</summary>
	[TestMethod]
	public void Test_01_ViewerOf_SameId_IsOwn()
	{
		Assert.AreEqual(IdentityViewer.Own, IdentityViewRules.ViewerOf(ownId, ownAddress, ownId, ownAddress));
	}

	/// <summary>Takes another ID with the user's chat address, such as an older one, as another ID of the user's.</summary>
	[TestMethod]
	public void Test_02_ViewerOf_SameAddressOtherId_IsOwnOther()
	{
		Assert.AreEqual(IdentityViewer.OwnOther, IdentityViewRules.ViewerOf("old@legal.example.org", ownAddress, ownId, ownAddress));
	}

	/// <summary>Compares chat addresses without regard to case, as chat addresses are.</summary>
	[TestMethod]
	public void Test_02a_ViewerOf_AddressCase_IsOwnOther()
	{
		Assert.AreEqual(IdentityViewer.OwnOther, IdentityViewRules.ViewerOf("old@legal.example.org", "Elin@Example.org", ownId, ownAddress));
	}

	/// <summary>Takes an ID with another chat address as someone else's.</summary>
	[TestMethod]
	public void Test_03_ViewerOf_OtherAddress_IsOther()
	{
		Assert.AreEqual(IdentityViewer.Other, IdentityViewRules.ViewerOf("lucas@legal.example.org", "lucas@example.org", ownId, ownAddress));
	}

	/// <summary>Takes an ID as someone else's when the app has no ID or address for the user, or the ID has no address.</summary>
	[TestMethod]
	public void Test_03a_ViewerOf_NothingKnown_IsOther()
	{
		Assert.AreEqual(IdentityViewer.Other, IdentityViewRules.ViewerOf("lucas@legal.example.org", "lucas@example.org", null, null));
		Assert.AreEqual(IdentityViewer.Other, IdentityViewRules.ViewerOf("lucas@legal.example.org", null, ownId, ownAddress));
		Assert.AreEqual(IdentityViewer.Other, IdentityViewRules.ViewerOf(null, null, null, null));
	}

	/// <summary>Shows an approved ID with a name that has not expired as verified, and one that has as expired.</summary>
	[TestMethod]
	public void Test_04_StateOf_ApprovedWithName()
	{
		Assert.AreEqual(IdCardState.Verified, IdentityViewRules.StateOf(IdCardIdentityStatus.Approved, false, true));
		Assert.AreEqual(IdCardState.Expired, IdentityViewRules.StateOf(IdCardIdentityStatus.Approved, true, true));
	}

	/// <summary>Shows someone else's approved ID without a name, such as a basic ID that only confirms a phone number, as a
	/// basic ID, never as verified.</summary>
	[TestMethod]
	public void Test_04a_StateOf_ApprovedWithoutName_IsBasicId()
	{
		IdCardState State = IdentityViewRules.StateOf(IdCardIdentityStatus.Approved, false, false);

		Assert.AreEqual(IdCardState.BasicId, State);
		Assert.IsFalse(IdentityViewRules.UsesAccentCard(State));
		Assert.AreEqual(IdKind.None, IdentityViewRules.KindOf(IdentityViewer.Other, State, false));
	}

	/// <summary>Never gives another person's ID without a name the verified state, the teal card or the shield, whatever
	/// state it is in and whether or not it has expired. The verified label is shown only for those states.</summary>
	[TestMethod]
	public void Test_04b_StateOf_OtherBasicId_NeverVerified()
	{
		foreach (IdCardIdentityStatus Status in Enum.GetValues<IdCardIdentityStatus>())
		{
			foreach (bool IsExpired in new[] { false, true })
			{
				IdCardState State = IdentityViewRules.StateOf(Status, IsExpired, false);
				string Case = Status + (IsExpired ? ", expired" : string.Empty);

				Assert.AreNotEqual(IdCardState.Verified, State, Case);
				Assert.AreNotEqual(IdCardState.ExpiresSoon, State, Case);
				Assert.IsFalse(IdentityViewRules.UsesAccentCard(State), Case);
			}
		}
	}

	/// <summary>Shows an expired ID as expired, with a name or without.</summary>
	[TestMethod]
	public void Test_04c_StateOf_ApprovedExpired_IsExpired()
	{
		Assert.AreEqual(IdCardState.Expired, IdentityViewRules.StateOf(IdCardIdentityStatus.Approved, true, false));
	}

	/// <summary>Shows an ID that waits for approval as being checked.</summary>
	[TestMethod]
	public void Test_05_StateOf_Created_IsChecking()
	{
		Assert.AreEqual(IdCardState.Checking, IdentityViewRules.StateOf(IdCardIdentityStatus.Created, false, true));
	}

	/// <summary>Shows an ID that was turned down as not approved.</summary>
	[TestMethod]
	public void Test_06_StateOf_Rejected_IsNotApproved()
	{
		Assert.AreEqual(IdCardState.NotApproved, IdentityViewRules.StateOf(IdCardIdentityStatus.Rejected, false, true));
	}

	/// <summary>Shows a revoked or replaced ID as replaced.</summary>
	[TestMethod]
	public void Test_07_StateOf_Obsoleted_IsReplaced()
	{
		Assert.AreEqual(IdCardState.Replaced, IdentityViewRules.StateOf(IdCardIdentityStatus.Obsoleted, false, true));
	}

	/// <summary>Shows an ID reported as misused as blocked, also after its last valid day.</summary>
	[TestMethod]
	public void Test_08_StateOf_Compromised_IsBlocked()
	{
		Assert.AreEqual(IdCardState.Blocked, IdentityViewRules.StateOf(IdCardIdentityStatus.Compromised, false, true));
		Assert.AreEqual(IdCardState.Blocked, IdentityViewRules.StateOf(IdCardIdentityStatus.Compromised, true, true));
	}

	/// <summary>Never shows an ID whose state is not known as valid.</summary>
	[TestMethod]
	public void Test_09_StateOf_Unknown_IsNeverValid()
	{
		IdCardState State = IdentityViewRules.StateOf(IdCardIdentityStatus.None, false, true);

		Assert.AreEqual(IdCardState.NotApproved, State);
		Assert.IsFalse(IdentityViewRules.UsesAccentCard(State));
	}

	/// <summary>Calls the user's own ID with a name a Personal ID, in every state.</summary>
	[TestMethod]
	public void Test_10_KindOf_OwnWithName_IsPersonalId()
	{
		Assert.AreEqual(IdKind.PersonalId, IdentityViewRules.KindOf(IdentityViewer.Own, IdCardState.Verified, true));
		Assert.AreEqual(IdKind.PersonalId, IdentityViewRules.KindOf(IdentityViewer.Own, IdCardState.Expired, true));
		Assert.AreEqual(IdKind.PersonalId, IdentityViewRules.KindOf(IdentityViewer.Own, IdCardState.Blocked, true));
	}

	/// <summary>Leaves out the name of the basic ID when its chip already says "Basic ID".</summary>
	[TestMethod]
	public void Test_11_KindOf_OwnBasicState_NotSaidTwice()
	{
		Assert.AreEqual(IdKind.None, IdentityViewRules.KindOf(IdentityViewer.Own, IdCardState.BasicId, false));
	}

	/// <summary>Calls the user's own ID without a name the basic ID while an application or another state shows.</summary>
	[TestMethod]
	public void Test_11a_KindOf_OwnWithoutName_IsBasicId()
	{
		Assert.AreEqual(IdKind.BasicId, IdentityViewRules.KindOf(IdentityViewer.Own, IdCardState.Checking, false));
		Assert.AreEqual(IdKind.BasicId, IdentityViewRules.KindOf(IdentityViewer.Own, IdCardState.NeedsChanges, false));
		Assert.AreEqual(IdKind.BasicId, IdentityViewRules.KindOf(IdentityViewer.Own, IdCardState.Expired, false));
	}

	/// <summary>Never names someone else's ID, or another ID of the user's, since the ID card service does not describe
	/// them.</summary>
	[TestMethod]
	public void Test_12_KindOf_NotOwn_IsNone()
	{
		Assert.AreEqual(IdKind.None, IdentityViewRules.KindOf(IdentityViewer.Other, IdCardState.Verified, true));
		Assert.AreEqual(IdKind.None, IdentityViewRules.KindOf(IdentityViewer.OwnOther, IdCardState.Verified, true));
	}

	/// <summary>Offers every action on the user's own basic ID while it can be shown, starting over included.</summary>
	[TestMethod]
	public void Test_13_ActionsFor_OwnShowable_All()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, true, true, false);

		Assert.IsTrue(Actions.ShowsShowId);
		Assert.IsTrue(Actions.ShowsRenew);
		Assert.IsTrue(Actions.ShowsMove);
		Assert.IsTrue(Actions.ShowsReportMisused);
		Assert.IsTrue(Actions.ShowsStartOver);
		Assert.IsTrue(Actions.HasOwnActions);
		Assert.IsFalse(Actions.HasContactActions);
	}

	/// <summary>Hides Show my ID and Share when the user's own ID can't be shown, such as after its last valid day.</summary>
	[TestMethod]
	public void Test_14_ActionsFor_OwnNotShowable_NoShowId()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, false, true, false);

		Assert.IsFalse(Actions.ShowsShowId);
		Assert.IsTrue(Actions.ShowsReportMisused);
		Assert.IsTrue(Actions.ShowsStartOver);
	}

	/// <summary>Never shows an ID that is not approved, even if asked to.</summary>
	[TestMethod]
	public void Test_14a_ActionsFor_OwnBeingChecked_NoShowId()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Created, true, true, false);

		Assert.IsFalse(Actions.ShowsShowId);
		Assert.IsTrue(Actions.ShowsReportMisused);
		Assert.IsTrue(Actions.ShowsStartOver);
	}

	/// <summary>Offers no report for an ID that is blocked, revoked or not approved, since it can't be misused, but keeps
	/// starting over, which is the way to a new ID.</summary>
	[TestMethod]
	public void Test_15_ActionsFor_OwnUnusable_NoReport()
	{
		foreach (IdCardIdentityStatus Status in new[] { IdCardIdentityStatus.Compromised, IdCardIdentityStatus.Obsoleted, IdCardIdentityStatus.Rejected })
		{
			IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, Status, false, true, false);

			Assert.IsFalse(Actions.ShowsShowId, Status.ToString());
			Assert.IsFalse(Actions.ShowsReportMisused, Status.ToString());
			Assert.IsTrue(Actions.ShowsStartOver, Status.ToString());
			Assert.IsTrue(Actions.ShowsRenew, Status.ToString());
			Assert.IsTrue(Actions.ShowsMove, Status.ToString());
		}
	}

	/// <summary>Offers only renewing when the app has no ID for the user.</summary>
	[TestMethod]
	public void Test_15a_ActionsFor_OwnWithoutId_RenewOnly()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.None, false, false, false);

		Assert.IsTrue(Actions.ShowsRenew);
		Assert.IsFalse(Actions.ShowsMove);
		Assert.IsFalse(Actions.ShowsReportMisused);
		Assert.IsFalse(Actions.ShowsStartOver);
		Assert.IsFalse(Actions.ShowsEndActions);
	}

	/// <summary>Offers nothing for another ID of the user's, such as an older one.</summary>
	[TestMethod]
	public void Test_16_ActionsFor_OwnOther_Nothing()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.OwnOther, IdCardIdentityStatus.Approved, true, true, false);

		Assert.AreEqual(new IdentityPageActions(), Actions);
		Assert.IsFalse(Actions.HasOwnActions);
		Assert.IsFalse(Actions.HasContactActions);
	}

	/// <summary>Offers to message someone who is not a contact, and to add them, and nothing for the user's own ID.</summary>
	[TestMethod]
	public void Test_17_ActionsFor_OtherNotContact_MessageAndAdd()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, true, true, false);

		Assert.IsTrue(Actions.ShowsMessage);
		Assert.IsTrue(Actions.ShowsAddContact);
		Assert.IsFalse(Actions.ShowsRemoveContact);
		Assert.IsFalse(Actions.ShowsShowId);
		Assert.IsFalse(Actions.HasOwnActions);
	}

	/// <summary>Offers to message a contact, and to remove them.</summary>
	[TestMethod]
	public void Test_18_ActionsFor_OtherContact_MessageAndRemove()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, true, true);

		Assert.IsTrue(Actions.ShowsMessage);
		Assert.IsFalse(Actions.ShowsAddContact);
		Assert.IsTrue(Actions.ShowsRemoveContact);
	}

	/// <summary>Offers nothing for someone else's ID without a chat address, as there is nobody to message or add.</summary>
	[TestMethod]
	public void Test_19_ActionsFor_OtherWithoutAddress_Nothing()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, false, false);

		Assert.IsFalse(Actions.HasContactActions);
		Assert.IsFalse(Actions.HasOwnActions);
	}

	/// <summary>Draws the card in the main colour only for an ID that can be used, so status never rests on colour alone
	/// and an unusable ID never looks usable.</summary>
	[TestMethod]
	public void Test_20_UsesAccentCard_UsableOnly()
	{
		foreach (IdCardState State in Enum.GetValues<IdCardState>())
		{
			bool Expected = State is IdCardState.Verified or IdCardState.ExpiresSoon;
			Assert.AreEqual(Expected, IdentityViewRules.UsesAccentCard(State), State.ToString());
		}
	}

	/// <summary>Makes the picture's initials from the full name, else the name used elsewhere, never the ID number.</summary>
	[TestMethod]
	public void Test_21_PersonNameOf()
	{
		Assert.AreEqual("Elin Berg", IdentityViewRules.PersonNameOf(" Elin Berg ", "Elin", ownId));
		Assert.AreEqual("Example AB", IdentityViewRules.PersonNameOf(null, "Example AB", ownId));
		Assert.IsNull(IdentityViewRules.PersonNameOf(null, ownId, ownId));
		Assert.IsNull(IdentityViewRules.PersonNameOf("", " ", ownId));
	}

	/// <summary>Names the basic ID, which has no name, by its phone number, else its email address.</summary>
	[TestMethod]
	public void Test_22_DisplayNameOf_BasicId()
	{
		Assert.AreEqual("+46 70 000 00 00", IdentityViewRules.DisplayNameOf(null, ownId, ownId, "+46 70 000 00 00", "elin@example.org"));
		Assert.AreEqual("elin@example.org", IdentityViewRules.DisplayNameOf(null, ownId, ownId, "", "elin@example.org"));
		Assert.AreEqual("Elin Berg", IdentityViewRules.DisplayNameOf("Elin Berg", ownId, ownId, "+46 70 000 00 00", null));
	}

	/// <summary>Shows no name when the ID holds none of them.</summary>
	[TestMethod]
	public void Test_23_DisplayNameOf_Nothing_IsNull()
	{
		Assert.IsNull(IdentityViewRules.DisplayNameOf(null, ownId, ownId, null, null));
	}

	/// <summary>Heads the user's own ID "Your ID", another of the user's IDs "Your other ID", and anyone else's ID by their
	/// name.</summary>
	[TestMethod]
	public void Test_24_HeadingOf()
	{
		Assert.AreEqual(IdHeading.YourId, IdentityViewRules.HeadingOf(IdentityViewer.Own));
		Assert.AreEqual(IdHeading.YourOtherId, IdentityViewRules.HeadingOf(IdentityViewer.OwnOther));
		Assert.AreEqual(IdHeading.TheirId, IdentityViewRules.HeadingOf(IdentityViewer.Other));
	}

	/// <summary>Names the service that issued an ID by its domain, without the account and the ID component's part.</summary>
	[TestMethod]
	public void Test_25_ProviderNameOf()
	{
		Assert.AreEqual("example.org", IdentityViewRules.ProviderNameOf("legal.example.org"));
		Assert.AreEqual("example.org", IdentityViewRules.ProviderNameOf("provider@legal.example.org"));
		Assert.AreEqual("example.org", IdentityViewRules.ProviderNameOf(" Legal.example.org/resource "));
		Assert.AreEqual("id.example.org", IdentityViewRules.ProviderNameOf("id.example.org"));
		Assert.IsNull(IdentityViewRules.ProviderNameOf(null));
		Assert.IsNull(IdentityViewRules.ProviderNameOf(" "));
		Assert.IsNull(IdentityViewRules.ProviderNameOf("legal."));
	}

	/// <summary>Lists moving the ID, reporting it and starting over together while any of them shows, as Profile does.</summary>
	[TestMethod]
	public void Test_26_HasPhoneActions()
	{
		Assert.IsTrue(IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, true, true, false).HasPhoneActions);
		Assert.IsTrue(IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Compromised, false, true, false).HasPhoneActions);
		Assert.IsFalse(IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.None, false, false, false).HasPhoneActions);
		Assert.IsFalse(IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, true, false).HasPhoneActions);
	}

	/// <summary>Lists another ID of the user's that was made before the current one as an older ID.</summary>
	[TestMethod]
	public void Test_27_IsOlderId_MadeBefore_Listed()
	{
		DateTime Current = new(2026, 11, 19, 10, 0, 0, DateTimeKind.Utc);

		Assert.IsTrue(IdentityViewRules.IsOlderId("old@legal.example.org", Current.AddYears(-1), ownId, Current, null));
	}

	/// <summary>Leaves out an ID made after the current one, such as a newer application.</summary>
	[TestMethod]
	public void Test_28_IsOlderId_MadeAfter_LeftOut()
	{
		DateTime Current = new(2026, 11, 19, 10, 0, 0, DateTimeKind.Utc);

		Assert.IsFalse(IdentityViewRules.IsOlderId("new@legal.example.org", Current.AddDays(1), ownId, Current, null));
	}

	/// <summary>Leaves out the application that waits for approval, also if the server dates it earlier.</summary>
	[TestMethod]
	public void Test_29_IsOlderId_PendingApplication_LeftOut()
	{
		DateTime Current = new(2026, 11, 19, 10, 0, 0, DateTimeKind.Utc);

		Assert.IsFalse(IdentityViewRules.IsOlderId("app@legal.example.org", Current.AddDays(-1), ownId, Current, "APP@legal.example.org"));
	}

	/// <summary>Never lists the current ID, or an ID without a number, as an older one.</summary>
	[TestMethod]
	public void Test_30_IsOlderId_CurrentOrEmpty_LeftOut()
	{
		DateTime Current = new(2026, 11, 19, 10, 0, 0, DateTimeKind.Utc);

		Assert.IsFalse(IdentityViewRules.IsOlderId(ownId, Current.AddDays(-1), ownId, Current, null));
		Assert.IsFalse(IdentityViewRules.IsOlderId(null, Current.AddDays(-1), ownId, Current, null));
	}

	/// <summary>Offers someone else's code, to show, share or copy, also without a chat address, as the old page did. The
	/// user's own IDs keep their own ways to show their code.</summary>
	[TestMethod]
	public void Test_31_ActionsFor_TheirCode()
	{
		Assert.IsTrue(IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, true, false).ShowsTheirCode);
		Assert.IsTrue(IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Compromised, false, false, false).ShowsTheirCode);
		Assert.IsFalse(IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, true, true, false).ShowsTheirCode);
		Assert.IsFalse(IdentityViewRules.ActionsFor(IdentityViewer.OwnOther, IdCardIdentityStatus.Approved, true, true, false).ShowsTheirCode);
	}

	/// <summary>A forged "Approved" ID written into a chat message as a code block: it can't be found authentic, so it is
	/// never drawn as verified, never named, and offers no Add contact, which would send the user's whole ID to the address
	/// it claims, nor anything else.</summary>
	[TestMethod]
	public void Test_32_ForgedApprovedCodeBlockId_NeverVerified()
	{
		IdCheck Check = IdCheckRules.OutcomeOf(false, true, false);
		bool ShowsDetails = IdentityViewRules.ShowsDetails(IdentityViewer.Other, Check);
		IdCardState Claimed = IdentityViewRules.StateOf(IdCardIdentityStatus.Approved, false, true);
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, true,
			false, Check, true);

		Assert.AreEqual(IdCheck.NotAuthentic, Check);
		Assert.IsFalse(ShowsDetails);
		Assert.AreEqual(IdCardState.Verified, Claimed, "The forged ID claims to be verified.");
		Assert.IsFalse(IdentityViewRules.UsesAccentCard(Claimed, Check), "It is never drawn as a verified ID.");
		Assert.AreEqual(IdHeading.Unverified, IdentityViewRules.HeadingOf(IdentityViewer.Other, Check), "It is not headed by a name.");
		Assert.IsNull(IdentityViewRules.ShownName("Mallory Bank", ShowsDetails), "The name it holds is not shown.");
		Assert.IsFalse(Actions.ShowsAddContact, "No Add contact, which would send the user's ID.");
		Assert.IsFalse(Actions.ShowsMessage);
		Assert.IsFalse(Actions.ShowsTheirCode);
		Assert.IsFalse(Actions.ShowsRemoveContact);
		Assert.IsFalse(Actions.HasContactActions);
	}

	/// <summary>A forged ID with the user's own chat address is not taken as another ID of the user's.</summary>
	[TestMethod]
	public void Test_33_ForgedIdWithOwnAddress_Unverified()
	{
		IdentityViewer Viewer = IdentityViewRules.ViewerOf("forged@legal.example.org", ownAddress, ownId, ownAddress);
		IdCheck Check = IdCheckRules.OutcomeOf(false, true, false);

		Assert.AreEqual(IdentityViewer.OwnOther, Viewer);
		Assert.IsFalse(IdentityViewRules.ShowsDetails(Viewer, Check));
		Assert.AreEqual(IdHeading.Unverified, IdentityViewRules.HeadingOf(Viewer, Check));
		Assert.IsFalse(IdentityViewRules.ActionsFor(Viewer, IdCardIdentityStatus.Approved, true, true, false, Check).HasContactActions);
	}

	/// <summary>Shows the details of the user's own ID, and of any other ID found authentic now or before; nothing else.</summary>
	[TestMethod]
	public void Test_34_ShowsDetails()
	{
		Assert.IsTrue(IdentityViewRules.ShowsDetails(IdentityViewer.Own, IdCheck.NotAuthentic));
		Assert.IsTrue(IdentityViewRules.ShowsDetails(IdentityViewer.Other, IdCheck.Checked));
		Assert.IsTrue(IdentityViewRules.ShowsDetails(IdentityViewer.OwnOther, IdCheck.CheckedEarlier));
		Assert.IsFalse(IdentityViewRules.ShowsDetails(IdentityViewer.Other, IdCheck.CouldNotCheck));
		Assert.IsFalse(IdentityViewRules.ShowsDetails(IdentityViewer.Other, IdCheck.NotAuthentic));
	}

	/// <summary>An ID checked now and valid now is shown as before: verified, named, and with Add contact.</summary>
	[TestMethod]
	public void Test_35_CheckedCurrentId_ShownAsBefore()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, true,
			false, IdCheck.Checked, IdentityViewRules.IsCurrent(IdCardState.Verified));

		Assert.IsTrue(IdentityViewRules.UsesAccentCard(IdCardState.Verified, IdCheck.Checked));
		Assert.AreEqual(IdHeading.TheirId, IdentityViewRules.HeadingOf(IdentityViewer.Other, IdCheck.Checked));
		Assert.AreEqual("Erik Ek", IdentityViewRules.ShownName("Erik Ek", true));
		Assert.IsTrue(Actions.ShowsAddContact);
		Assert.IsTrue(Actions.ShowsMessage);
	}

	/// <summary>The user's own ID is never shown as unverified, as the app has it itself.</summary>
	[TestMethod]
	public void Test_36_OwnId_NeverUnverified()
	{
		Assert.AreEqual(IdHeading.YourId, IdentityViewRules.HeadingOf(IdentityViewer.Own, IdCheck.NotAuthentic));
		Assert.IsTrue(IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, true, true, false,
			IdCheck.NotAuthentic).ShowsShowId);
	}

	/// <summary>An authentic ID that has expired, been replaced or turned down shows its name and state, but offers nothing that
	/// sends to its address or treats it as current: no Message or Add contact. Removing a contact and its code stay.</summary>
	[TestMethod]
	public void Test_37_AuthenticNotCurrent_DetailsButNoSending()
	{
		foreach (IdCardState State in new[] { IdCardState.Expired, IdCardState.Replaced, IdCardState.NotApproved, IdCardState.Blocked,
			IdCardState.Checking })
		{
			bool IsCurrent = IdentityViewRules.IsCurrent(State);
			IdentityPageActions NotContact = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Obsoleted, false, true,
				false, IdCheck.Checked, IsCurrent);
			IdentityPageActions Contact = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Obsoleted, false, true,
				true, IdCheck.Checked, IsCurrent);

			Assert.IsFalse(IsCurrent, State.ToString());
			Assert.IsTrue(IdentityViewRules.ShowsDetails(IdentityViewer.Other, IdCheck.Checked));
			Assert.AreEqual(IdHeading.TheirId, IdentityViewRules.HeadingOf(IdentityViewer.Other, IdCheck.Checked));
			Assert.IsFalse(IdentityViewRules.UsesAccentCard(State, IdCheck.Checked));
			Assert.IsFalse(NotContact.ShowsMessage, State.ToString());
			Assert.IsFalse(NotContact.ShowsAddContact, State.ToString());
			Assert.IsTrue(NotContact.ShowsTheirCode);
			Assert.IsTrue(Contact.ShowsRemoveContact);
		}
	}

	/// <summary>An ID found authentic only before, while the app is offline, shows its details, never as verified, says when it
	/// was last checked instead, and offers nothing.</summary>
	[TestMethod]
	public void Test_38_CheckedEarlier_NeverVerifiedNoActions()
	{
		IdCheck Check = IdCheckRules.OutcomeOf(null, true, true);
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, true,
			true, Check, true);

		Assert.AreEqual(IdCheck.CheckedEarlier, Check);
		Assert.IsTrue(IdentityViewRules.ShowsDetails(IdentityViewer.Other, Check));
		Assert.IsFalse(IdentityViewRules.UsesAccentCard(IdCardState.Verified, Check));
		Assert.IsTrue(IdentityViewRules.ShowsLastChecked(IdCardState.Verified, Check));
		Assert.IsTrue(IdentityViewRules.ShowsLastChecked(IdCardState.ExpiresSoon, Check));
		Assert.IsFalse(IdentityViewRules.ShowsLastChecked(IdCardState.Expired, Check), "Its own state shows when it isn't usable.");
		Assert.IsFalse(IdentityViewRules.ShowsLastChecked(IdCardState.Verified, IdCheck.Checked));
		Assert.IsFalse(Actions.HasContactActions);
		Assert.IsFalse(Actions.ShowsTheirCode);
		Assert.AreEqual(IdHeading.YourOtherId, IdentityViewRules.HeadingOf(IdentityViewer.OwnOther, Check),
			"An older ID of the user's, opened offline, is still the user's.");
	}

	/// <summary>An ID the app can't check now and hasn't checked before shows nothing it says and offers nothing.</summary>
	[TestMethod]
	public void Test_39_CouldNotCheck_Unverified()
	{
		IdCheck Check = IdCheckRules.OutcomeOf(null, true, false);

		Assert.AreEqual(IdCheck.CouldNotCheck, Check);
		Assert.AreEqual(IdHeading.Unverified, IdentityViewRules.HeadingOf(IdentityViewer.Other, Check));
		Assert.IsFalse(IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, true, true, Check)
			.HasContactActions);
	}

	/// <summary>Offers stopping the user's own Personal ID while it is approved, in place of starting over.</summary>
	[TestMethod]
	public void Test_40_ActionsFor_OwnPersonalId_StopNotStartOver()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, true, true, false,
			IsPersonalId: true);

		Assert.IsTrue(Actions.ShowsStopPersonalId);
		Assert.IsFalse(Actions.ShowsStartOver);
		Assert.IsTrue(Actions.ShowsReportMisused);
		Assert.IsTrue(Actions.ShowsMove);
		Assert.IsTrue(Actions.ShowsRenew);
		Assert.IsTrue(Actions.ShowsEndActions);
		Assert.IsTrue(Actions.HasPhoneActions);
	}

	/// <summary>Also offers stopping a Personal ID that has expired, which stays approved but can't be shown.</summary>
	[TestMethod]
	public void Test_41_ActionsFor_OwnExpiredPersonalId_Stop()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, false, true, false,
			IsPersonalId: true);

		Assert.IsFalse(Actions.ShowsShowId);
		Assert.IsTrue(Actions.ShowsStopPersonalId);
		Assert.IsFalse(Actions.ShowsStartOver);
	}

	/// <summary>Keeps starting over, and offers no stopping, for the basic ID.</summary>
	[TestMethod]
	public void Test_42_ActionsFor_OwnBasicId_StartOverNotStop()
	{
		IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, true, true, false,
			IsPersonalId: false);

		Assert.IsFalse(Actions.ShowsStopPersonalId);
		Assert.IsTrue(Actions.ShowsStartOver);
	}

	/// <summary>Offers no stopping for a Personal ID that waits for approval or has ended, and keeps starting over, which is
	/// the way to a new ID.</summary>
	[TestMethod]
	public void Test_43_ActionsFor_OwnPersonalIdNotApproved_StartOverNotStop()
	{
		foreach (IdCardIdentityStatus Status in new[] { IdCardIdentityStatus.Created, IdCardIdentityStatus.Obsoleted,
			IdCardIdentityStatus.Compromised, IdCardIdentityStatus.Rejected })
		{
			IdentityPageActions Actions = IdentityViewRules.ActionsFor(IdentityViewer.Own, Status, false, true, false, IsPersonalId: true);

			Assert.IsFalse(Actions.ShowsStopPersonalId, Status.ToString());
			Assert.IsTrue(Actions.ShowsStartOver, Status.ToString());
		}
	}

	/// <summary>Offers neither stopping nor starting over without an ID, or for anyone else's ID.</summary>
	[TestMethod]
	public void Test_44_ActionsFor_NoIdOrOther_NoStop()
	{
		IdentityPageActions NoId = IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.None, false, false, false,
			IsPersonalId: true);
		IdentityPageActions Other = IdentityViewRules.ActionsFor(IdentityViewer.Other, IdCardIdentityStatus.Approved, false, true, false,
			IsPersonalId: true);
		IdentityPageActions OwnOther = IdentityViewRules.ActionsFor(IdentityViewer.OwnOther, IdCardIdentityStatus.Approved, true, true,
			false, IsPersonalId: true);

		Assert.IsFalse(NoId.ShowsStopPersonalId);
		Assert.IsFalse(NoId.ShowsStartOver);
		Assert.IsFalse(Other.ShowsStopPersonalId);
		Assert.IsFalse(OwnOther.ShowsStopPersonalId);
	}

	/// <summary>Shows the stop action only for an approved Personal ID.</summary>
	[TestMethod]
	public void Test_45_ShowsStopPersonalId()
	{
		Assert.IsTrue(IdentityViewRules.ShowsStopPersonalId(IdCardIdentityStatus.Approved, true));
		Assert.IsFalse(IdentityViewRules.ShowsStopPersonalId(IdCardIdentityStatus.Approved, false));
		Assert.IsFalse(IdentityViewRules.ShowsStopPersonalId(IdCardIdentityStatus.Created, true));
		Assert.IsFalse(IdentityViewRules.ShowsStopPersonalId(IdCardIdentityStatus.None, true));
	}
}
