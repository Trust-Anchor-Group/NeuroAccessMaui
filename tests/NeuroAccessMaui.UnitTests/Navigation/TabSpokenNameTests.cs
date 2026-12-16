using NeuroAccessMaui.UI.Controls.Tabs;

namespace NeuroAccessMaui.UnitTests.Navigation;

/// <summary>Checks the names screen readers say for the tabs.</summary>
[TestClass, TestCategory("Unit")]
public sealed class TabSpokenNameTests
{
	private const string countFormat = "{0}, {1} new";
	private const string selectedFormat = "{0}, selected";

	/// <summary>Announces new items and selection in the order specified by the translation.</summary>
	/// <param name="Title">The tab's title.</param>
	/// <param name="Count">How many new things the tab has, or null. Zero or less is not said.</param>
	/// <param name="IsSelected">If the tab is the one shown.</param>
	/// <param name="CountFormat">The format that adds the count, with the title as {0} and the count as {1}, such as "{0}, {1} new".</param>
	/// <param name="SelectedFormat">The format that adds the selected state, with the name so far as {0}, such as "{0}, selected".</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("Wallet", null, false, countFormat, selectedFormat, "Wallet")]
	[DataRow("Chats", 5, false, countFormat, selectedFormat, "Chats, 5 new")]
	[DataRow("Contracts", 0, false, countFormat, selectedFormat, "Contracts")]
	[DataRow("Contracts", -2, false, countFormat, selectedFormat, "Contracts")]
	[DataRow("Home", null, true, countFormat, selectedFormat, "Home, selected")]
	[DataRow("Chats", 5, true, countFormat, selectedFormat, "Chats, 5 new, selected")]
	[DataRow("Chats", 3, true, "{1} new in {0}", "selected: {0}", "selected: 3 new in Chats")]
	public void Test_01_Compose(string Title, int? Count, bool IsSelected, string CountFormat, string SelectedFormat, string Expected)
	{
		Assert.AreEqual(Expected, TabSpokenName.Compose(Title, Count, IsSelected, CountFormat, SelectedFormat));
	}
}
