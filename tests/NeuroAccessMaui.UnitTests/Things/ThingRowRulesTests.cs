using NeuroAccessMaui.UI.Pages.Things;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks what a thing's row in My things shows on its right: how many things are behind a hub, or the last main value.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingRowRulesTests
{
	/// <summary>Counts the things in the list behind a thing, ignoring case in the address; a node has none behind it.</summary>
	[TestMethod]
	public void Test_01_CountBehind_NodesWithTheSameAddress()
	{
		KeyValuePair<string, bool>[] Things =
		[
			new("hub@example.org", false),
			new("HUB@example.org", true),
			new("hub@example.org", true),
			new("meter@example.org", true),
			new("meter@example.org", false)
		];

		Assert.AreEqual(2, ThingRowRules.CountBehind("hub@example.org", false, Things));
		Assert.AreEqual(1, ThingRowRules.CountBehind("meter@example.org", false, Things));
		Assert.AreEqual(0, ThingRowRules.CountBehind("hub@example.org", true, Things), "A node.");
		Assert.AreEqual(0, ThingRowRules.CountBehind("door@example.org", false, Things));
	}

	/// <summary>Says one thing or many, and nothing when none are behind it.</summary>
	[TestMethod]
	public void Test_02_CountKey_OneOrMany()
	{
		Assert.IsNull(ThingRowRules.CountKey(0));
		Assert.AreEqual("ThingsBehindOne", ThingRowRules.CountKey(1));
		Assert.AreEqual("ThingsBehindMany", ThingRowRules.CountKey(6));
	}

	/// <summary>Shows the count when there is one, else the last main value, and nothing at all rather than a placeholder.</summary>
	[TestMethod]
	public void Test_03_ValueOf_CountThenLastValue()
	{
		Assert.AreEqual("6 things", ThingRowRules.ValueOf("6 things", "21.4 °C"));
		Assert.AreEqual("21.4 °C", ThingRowRules.ValueOf(null, " 21.4 °C "));
		Assert.IsNull(ThingRowRules.ValueOf(null, null));
		Assert.IsNull(ThingRowRules.ValueOf(" ", " "));
	}

	/// <summary>Shows a count badge only for something to count, and caps it at 99+.</summary>
	[TestMethod]
	public void Test_04_BadgeText_CountOrNone()
	{
		Assert.IsNull(ThingRowRules.BadgeText(0));
		Assert.IsNull(ThingRowRules.BadgeText(-1));
		Assert.AreEqual("1", ThingRowRules.BadgeText(1));
		Assert.AreEqual("99", ThingRowRules.BadgeText(99));
		Assert.AreEqual("99+", ThingRowRules.BadgeText(100));
	}

	/// <summary>Says one unread message or many, and one waiting request or many, and nothing for none.</summary>
	[TestMethod]
	public void Test_05_SpokenKeys_OneOrMany()
	{
		Assert.IsNull(ThingRowRules.UnreadKey(0));
		Assert.AreEqual("ThingChatUnreadOne", ThingRowRules.UnreadKey(1));
		Assert.AreEqual("ThingChatUnreadMany", ThingRowRules.UnreadKey(3));
		Assert.IsNull(ThingRowRules.WaitingKey(0));
		Assert.AreEqual("ThingRequestsWaitingOne", ThingRowRules.WaitingKey(1));
		Assert.AreEqual("ThingRequestsWaitingMany", ThingRowRules.WaitingKey(2));
	}

	/// <summary>Counts a request on the row of its thing and node, ignoring case in the address; a request that names no node goes on the thing's own row.</summary>
	[TestMethod]
	public void Test_06_IsAboutRow_ThingAndNode()
	{
		Assert.IsTrue(ThingRowRules.IsAboutRow("HUB@example.org", "N1", "S1", "", "hub@example.org", "N1", "S1", ""));
		Assert.IsFalse(ThingRowRules.IsAboutRow("hub@example.org", "N1", "", "", "hub@example.org", "N2", "", ""));
		Assert.IsTrue(ThingRowRules.IsAboutRow("hub@example.org", "", "", "", "hub@example.org", null, null, null), "No node: the hub's row.");
		Assert.IsFalse(ThingRowRules.IsAboutRow("hub@example.org", "", "", "", "hub@example.org", "N1", "", ""));
		Assert.IsFalse(ThingRowRules.IsAboutRow("meter@example.org", "", "", "", "hub@example.org", "", "", ""));
	}
}
