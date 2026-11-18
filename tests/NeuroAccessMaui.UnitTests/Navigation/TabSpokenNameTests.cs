using NeuroAccessMaui.UI.Controls.Tabs;

namespace NeuroAccessMaui.UnitTests.Navigation;

/// <summary>Checks the names screen readers say for the tabs.</summary>
[TestClass, TestCategory("Unit")]
public sealed class TabSpokenNameTests
{
	private const string countFormat = "{0}, {1} new";
	private const string selectedFormat = "{0}, selected";

	/// <summary>Says only the title for a tab without a count that is not selected.</summary>
	[TestMethod]
	public void Test_01_TitleOnly()
	{
		Assert.AreEqual("Wallet", TabSpokenName.Compose("Wallet", null, false, countFormat, selectedFormat));
	}

	/// <summary>Adds the count after the title, as the design's "Chats, 5 new".</summary>
	[TestMethod]
	public void Test_02_Count_AfterTitle()
	{
		Assert.AreEqual("Chats, 5 new", TabSpokenName.Compose("Chats", 5, false, countFormat, selectedFormat));
	}

	/// <summary>Says nothing about a count of zero or less.</summary>
	[TestMethod]
	public void Test_03_ZeroCount_NotSaid()
	{
		Assert.AreEqual("Contracts", TabSpokenName.Compose("Contracts", 0, false, countFormat, selectedFormat));
		Assert.AreEqual("Contracts", TabSpokenName.Compose("Contracts", -2, false, countFormat, selectedFormat));
	}

	/// <summary>Adds the selected state last, after the count.</summary>
	[TestMethod]
	public void Test_04_Selected_SaidLast()
	{
		Assert.AreEqual("Home, selected", TabSpokenName.Compose("Home", null, true, countFormat, selectedFormat));
		Assert.AreEqual("Chats, 5 new, selected", TabSpokenName.Compose("Chats", 5, true, countFormat, selectedFormat));
	}

	/// <summary>Follows formats that put the parts in another order, as a translation may.</summary>
	[TestMethod]
	public void Test_05_Formats_OrderFromTranslation()
	{
		Assert.AreEqual("selected: 3 new in Chats", TabSpokenName.Compose("Chats", 3, true, "{1} new in {0}", "selected: {0}"));
	}
}
