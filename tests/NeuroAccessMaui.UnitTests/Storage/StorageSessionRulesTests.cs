using NeuroAccessMaui.Services.Storage;

namespace NeuroAccessMaui.UnitTests.Storage;

/// <summary>
/// Checks when the database is repaired at startup: after a crash or a kill while the app used it, never after it was left
/// saved, and as the database itself says the first time, as after an update from an earlier version.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class StorageSessionRulesTests
{
	/// <summary>Selects a repair strategy from the saved session note.</summary>
	/// <param name="Note">The note the app kept, or null when there is none.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(null, StorageRepair.AskDatabase)]
	[DataRow(StorageSessionRules.OpenNote, StorageRepair.Full)]
	[DataRow(StorageSessionRules.ClosedNote, StorageRepair.None)]
	[DataRow(StorageSessionRules.ClosedNote + "\r\n", StorageRepair.None)]
	[DataRow("", StorageRepair.Full)]
	[DataRow("closed", StorageRepair.Full)]
	[DataRow("Clo", StorageRepair.Full)]
	public void Test_01_ChooseRepair(string? Note, StorageRepair Expected)
	{
		Assert.AreEqual(Expected, StorageSessionRules.ChooseRepair(Note));
	}

	/// <summary>A collection found damaged during the session keeps the note open, so the next start repairs it.</summary>
	[TestMethod]
	public void Test_05_MayClose_OnlyWithoutDamage()
	{
		Assert.IsTrue(StorageSessionRules.MayClose(0));
		Assert.IsFalse(StorageSessionRules.MayClose(1));
		Assert.IsFalse(StorageSessionRules.MayClose(3));
	}
}
