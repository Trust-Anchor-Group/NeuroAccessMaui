using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Things;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks the state a thing is shown in, how a reading shows what the thing says about a value, and how the tiles share a row.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingDisplayRulesTests
{
	/// <summary>Determines presence from contact membership and visibility.</summary>
	/// <param name="IsInContacts">If the thing is among the app's contacts, so the app follows it.</param>
	/// <param name="CanSeeOnline">If the thing lets the user see when it is online.</param>
	/// <param name="IsAsking">If the user asked to see when it is online, and that is not answered yet.</param>
	/// <param name="IsOnline">If the thing was last seen online.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(true, true, false, true, ThingStatus.Online)]
	[DataRow(true, false, true, true, ThingStatus.Online)]
	[DataRow(true, true, false, false, ThingStatus.Offline)]
	[DataRow(true, false, true, false, ThingStatus.WaitingForOwner)]
	[DataRow(true, false, false, false, ThingStatus.NotConnected)]
	[DataRow(false, false, false, false, ThingStatus.NotConnected)]
	[DataRow(false, true, true, false, ThingStatus.NotConnected)]
	public void Test_01_Decide(bool IsInContacts, bool CanSeeOnline, bool IsAsking, bool IsOnline, ThingStatus Expected)
	{
		Assert.AreEqual(Expected, ThingStatusRules.Decide(IsInContacts, CanSeeOnline, IsAsking, IsOnline));
	}

	/// <summary>Says every state in words, on a chip coloured teal when online and orange while waiting.</summary>
	[TestMethod]
	public void Test_04_States_WordsAndTints()
	{
		HashSet<string> Words = [];
		foreach (ThingStatus Status in Enum.GetValues<ThingStatus>())
			Assert.IsTrue(Words.Add(ThingStatusRules.TextKey(Status)), Status.ToString());

		Assert.AreEqual(Tint.Teal, ThingStatusRules.TintOf(ThingStatus.Online));
		Assert.AreEqual(Tint.Orange, ThingStatusRules.TintOf(ThingStatus.WaitingForOwner));
		Assert.AreEqual(Tint.Grey, ThingStatusRules.TintOf(ThingStatus.Offline));
		Assert.AreEqual(Tint.Grey, ThingStatusRules.TintOf(ThingStatus.NotConnected));
	}

	/// <summary>Shows an error before a warning, a warning before a missing value, and that before an estimate.</summary>
	[TestMethod]
	public void Test_05_ReadingQuality_Priority()
	{
		Assert.AreEqual(ThingReadingQuality.Normal, ThingReadingQualities.Of(32));
		Assert.AreEqual(ThingReadingQuality.Estimated, ThingReadingQualities.Of(4));
		Assert.AreEqual(ThingReadingQuality.Estimated, ThingReadingQualities.Of(8));
		Assert.AreEqual(ThingReadingQuality.Missing, ThingReadingQualities.Of(1 | 4));
		Assert.AreEqual(ThingReadingQuality.Warning, ThingReadingQualities.Of(128 | 1));
		Assert.AreEqual(ThingReadingQuality.Error, ThingReadingQualities.Of(256 | 128));
	}

	/// <summary>Shows no chip on a plain reading, and a word on the others, red for an error and orange for a warning.</summary>
	[TestMethod]
	public void Test_06_ReadingQuality_ChipOnlyWhenSaid()
	{
		Assert.IsNull(ThingReadingQualities.TextKey(ThingReadingQuality.Normal));
		Assert.AreEqual("ThingReadingError", ThingReadingQualities.TextKey(ThingReadingQuality.Error));
		Assert.AreEqual(Tint.Red, ThingReadingQualities.TintOf(ThingReadingQuality.Error));
		Assert.AreEqual(Tint.Orange, ThingReadingQualities.TintOf(ThingReadingQuality.Warning));
		Assert.AreEqual(Tint.Grey, ThingReadingQualities.TintOf(ThingReadingQuality.Estimated));
	}

	/// <summary>Puts four tiles in a row, and two when the phone's text is large.</summary>
	[TestMethod]
	public void Test_07_Tiles_TwoPerRowWithLargeText()
	{
		Assert.AreEqual(4, TileLayout.ActionLimit(1.0));
		Assert.AreEqual(4, TileLayout.ActionLimit(1.15));
		Assert.AreEqual(2, TileLayout.ActionLimit(1.2));
		Assert.AreEqual(2, TileLayout.ActionLimit(2.0));
		Assert.AreEqual(4, TileLayout.ActionLimit(double.NaN));
	}

	/// <summary>Puts all the tiles that show in one row while their words fit, else two in a row, and a lone tile alone.</summary>
	[TestMethod]
	public void Test_08_Tiles_ColumnsFollowWordsAndCount()
	{
		Assert.AreEqual(4, TileLayout.ColumnsFor(4, true, TileLayout.ActionLimit(1.0)));
		Assert.AreEqual(3, TileLayout.ColumnsFor(3, true, TileLayout.ActionLimit(1.0)));
		Assert.AreEqual(2, TileLayout.ColumnsFor(4, false, TileLayout.ActionLimit(1.0)));
		Assert.AreEqual(2, TileLayout.ColumnsFor(3, false, TileLayout.ActionLimit(1.0)));
		Assert.AreEqual(2, TileLayout.ColumnsFor(4, true, TileLayout.ActionLimit(2.0)));
		Assert.AreEqual(2, TileLayout.ColumnsFor(2, false, TileLayout.ActionLimit(2.0)));
		Assert.AreEqual(1, TileLayout.ColumnsFor(1, false, TileLayout.ActionLimit(1.0)));
		Assert.AreEqual(1, TileLayout.ColumnsFor(0, true, TileLayout.ActionLimit(1.0)));
	}
}
