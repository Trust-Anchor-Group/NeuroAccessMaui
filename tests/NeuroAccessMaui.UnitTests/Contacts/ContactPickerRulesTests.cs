using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;

namespace NeuroAccessMaui.UnitTests.Contacts;

/// <summary>Checks the line under the contact picker's title, and what the contacts list says when it shows no one.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContactPickerRulesTests
{
	private const string filterLine = "Only contacts with a digital ID are listed.";

	/// <summary>Joins the purpose and filter with appropriate punctuation.</summary>
	/// <param name="Purpose">What the pick is for, as the caller wrote it, or null.</param>
	/// <param name="FilterLine">The sentence that says which contacts are listed, or null when all are.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(null, null, null)]
	[DataRow("  ", " ", null)]
	[DataRow(" Choose who gets the credits. ", null, "Choose who gets the credits.")]
	[DataRow(null, filterLine, filterLine)]
	[DataRow("They confirm the details that are still open.", filterLine, "They confirm the details that are still open. " + filterLine)]
	[DataRow("Who signs?", filterLine, "Who signs? " + filterLine)]
	[DataRow("Rental agreement", filterLine, "Rental agreement. " + filterLine)]
	public void Test_01_SubtextOf(string? Purpose, string? FilterLine, string? Expected)
	{
		Assert.AreEqual(Expected, ContactPickerRules.SubtextOf(Purpose, FilterLine));
	}

	/// <summary>Chooses guidance for an empty list based on search, requests and picker mode.</summary>
	/// <param name="ShownCount">The number of contacts shown.</param>
	/// <param name="ShowsOnlyRequests">If the list shows only requests, which say nothing when there are none.</param>
	/// <param name="IsSearching">If the user searches for someone.</param>
	/// <param name="IsFiltered">If a filter other than All is on.</param>
	/// <param name="IsPicking">Whether the user is choosing a contact.</param>
	/// <param name="OnlyDigitalIds">If only contacts with a digital ID are listed.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(3, false, true, false, true, true, ContactListEmptyKind.None)]
	[DataRow(0, true, false, true, false, false, ContactListEmptyKind.None)]
	[DataRow(0, false, true, false, true, true, ContactListEmptyKind.NoMatch)]
	[DataRow(0, false, true, false, false, false, ContactListEmptyKind.NoMatch)]
	[DataRow(0, false, false, true, false, false, ContactListEmptyKind.NoMatch)]
	[DataRow(0, false, false, false, false, false, ContactListEmptyKind.AddFirst)]
	[DataRow(0, false, false, false, true, true, ContactListEmptyKind.NoDigitalIds)]
	[DataRow(0, false, false, false, true, false, ContactListEmptyKind.NoContacts)]
	public void Test_06_EmptyKindOf(int ShownCount, bool ShowsOnlyRequests, bool IsSearching, bool IsFiltered,
		bool IsPicking, bool OnlyDigitalIds, ContactListEmptyKind Expected)
	{
		Assert.AreEqual(Expected, ContactPickerRules.EmptyKindOf(ShownCount, ShowsOnlyRequests, IsSearching, IsFiltered, IsPicking, OnlyDigitalIds));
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
