using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;

namespace NeuroAccessMaui.UnitTests.Contacts;

/// <summary>Checks the line under the contact picker's title, and what the contacts list says when it shows no one.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContactPickerRulesTests
{
	private const string filterLine = "Only contacts with a digital ID are listed.";

	/// <summary>Says nothing when the caller gives no purpose and all contacts are listed.</summary>
	[TestMethod]
	public void Test_01_SubtextOf_Nothing_Null()
	{
		Assert.IsNull(ContactPickerRules.SubtextOf(null, null));
		Assert.IsNull(ContactPickerRules.SubtextOf("  ", " "));
	}

	/// <summary>Shows the caller's purpose alone, trimmed, when all contacts are listed.</summary>
	[TestMethod]
	public void Test_02_SubtextOf_PurposeOnly_Purpose()
	{
		Assert.AreEqual("Choose who gets the credits.", ContactPickerRules.SubtextOf(" Choose who gets the credits. ", null));
	}

	/// <summary>Shows only which contacts are listed when the caller gives no purpose.</summary>
	[TestMethod]
	public void Test_03_SubtextOf_FilterOnly_Filter()
	{
		Assert.AreEqual(filterLine, ContactPickerRules.SubtextOf(null, filterLine));
	}

	/// <summary>Joins a purpose that is a sentence and the filter line with a space.</summary>
	[TestMethod]
	public void Test_04_SubtextOf_SentenceAndFilter_JoinedWithSpace()
	{
		Assert.AreEqual("They confirm the details that are still open. " + filterLine,
			ContactPickerRules.SubtextOf("They confirm the details that are still open.", filterLine));
		Assert.AreEqual("Who signs? " + filterLine, ContactPickerRules.SubtextOf("Who signs?", filterLine));
	}

	/// <summary>Puts a full stop after a purpose that is a name, such as a contract's, before the filter line.</summary>
	[TestMethod]
	public void Test_05_SubtextOf_NameAndFilter_FullStopAdded()
	{
		Assert.AreEqual("Rental agreement. " + filterLine, ContactPickerRules.SubtextOf("Rental agreement", filterLine));
	}

	/// <summary>Says nothing while contacts show, or when only requests are shown.</summary>
	[TestMethod]
	public void Test_06_EmptyKindOf_ContactsOrRequests_None()
	{
		Assert.AreEqual(ContactListEmptyKind.None, ContactPickerRules.EmptyKindOf(3, false, true, false, true, true));
		Assert.AreEqual(ContactListEmptyKind.None, ContactPickerRules.EmptyKindOf(0, true, false, true, false, false));
	}

	/// <summary>Says a search or a filter finds no one, when picking and in the user's own contacts.</summary>
	[TestMethod]
	public void Test_07_EmptyKindOf_SearchOrFilter_NoMatch()
	{
		Assert.AreEqual(ContactListEmptyKind.NoMatch, ContactPickerRules.EmptyKindOf(0, false, true, false, true, true));
		Assert.AreEqual(ContactListEmptyKind.NoMatch, ContactPickerRules.EmptyKindOf(0, false, true, false, false, false));
		Assert.AreEqual(ContactListEmptyKind.NoMatch, ContactPickerRules.EmptyKindOf(0, false, false, true, false, false));
	}

	/// <summary>Offers to add the first contact in the user's own contacts.</summary>
	[TestMethod]
	public void Test_08_EmptyKindOf_OwnContactsEmpty_AddFirst()
	{
		Assert.AreEqual(ContactListEmptyKind.AddFirst, ContactPickerRules.EmptyKindOf(0, false, false, false, false, false));
	}

	/// <summary>Says no contact has a digital ID when a pick lists only those, and that there are no contacts otherwise.</summary>
	[TestMethod]
	public void Test_09_EmptyKindOf_PickWithNoOne_ByFilter()
	{
		Assert.AreEqual(ContactListEmptyKind.NoDigitalIds, ContactPickerRules.EmptyKindOf(0, false, false, false, true, true));
		Assert.AreEqual(ContactListEmptyKind.NoContacts, ContactPickerRules.EmptyKindOf(0, false, false, false, true, false));
	}

	/// <summary>Shows the one-line card for every kind but none and the user's own empty contacts.</summary>
	[TestMethod]
	public void Test_10_ShowsCard_ByKind()
	{
		Assert.IsFalse(ContactPickerRules.ShowsCard(ContactListEmptyKind.None));
		Assert.IsTrue(ContactPickerRules.ShowsCard(ContactListEmptyKind.NoMatch));
		Assert.IsTrue(ContactPickerRules.ShowsCard(ContactListEmptyKind.NoDigitalIds));
		Assert.IsTrue(ContactPickerRules.ShowsCard(ContactListEmptyKind.NoContacts));
		Assert.IsFalse(ContactPickerRules.ShowsCard(ContactListEmptyKind.AddFirst));
	}

	/// <summary>Points to scanning only when no contact has a digital ID and the pick lets the user scan.</summary>
	[TestMethod]
	public void Test_11_ShowsScanInstead_OnlyNoDigitalIdsWithScan()
	{
		Assert.IsTrue(ContactPickerRules.ShowsScanInstead(ContactListEmptyKind.NoDigitalIds, true));
		Assert.IsFalse(ContactPickerRules.ShowsScanInstead(ContactListEmptyKind.NoDigitalIds, false));
		Assert.IsFalse(ContactPickerRules.ShowsScanInstead(ContactListEmptyKind.NoContacts, true));
		Assert.IsFalse(ContactPickerRules.ShowsScanInstead(ContactListEmptyKind.NoMatch, true));
	}

	/// <summary>Gives each state of the card its own automation key, and none while the card is hidden.</summary>
	[TestMethod]
	public void Test_12_KeyOf_CardStates()
	{
		Assert.AreEqual("nomatch", ContactPickerRules.KeyOf(ContactListEmptyKind.NoMatch));
		Assert.AreEqual("nodigitalids", ContactPickerRules.KeyOf(ContactListEmptyKind.NoDigitalIds));
		Assert.AreEqual("nocontacts", ContactPickerRules.KeyOf(ContactListEmptyKind.NoContacts));
		Assert.IsNull(ContactPickerRules.KeyOf(ContactListEmptyKind.None));
		Assert.IsNull(ContactPickerRules.KeyOf(ContactListEmptyKind.AddFirst));
	}
}
