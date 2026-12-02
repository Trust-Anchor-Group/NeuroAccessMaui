using NeuroAccessMaui.Services.Storage;

namespace NeuroAccessMaui.UnitTests.Storage;

/// <summary>
/// Checks when the database is repaired at startup: after a crash or a kill while the app used it, never after it was left
/// saved, and as the database itself says the first time, as after an update from an earlier version.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class StorageSessionRulesTests
{
	/// <summary>No note yet, as after an update or a fresh install: the database's own start and stop times decide.</summary>
	[TestMethod]
	public void Test_01_NoNote_AsksDatabase()
	{
		Assert.AreEqual(StorageRepair.AskDatabase, StorageSessionRules.ChooseRepair(null));
	}

	/// <summary>The app stopped while it used the database, so every collection is repaired.</summary>
	[TestMethod]
	public void Test_02_OpenNote_FullRepair()
	{
		Assert.AreEqual(StorageRepair.Full, StorageSessionRules.ChooseRepair(StorageSessionRules.OpenNote));
	}

	/// <summary>The app saved everything and nothing was found damaged, so nothing is repaired, also with a line break.</summary>
	[TestMethod]
	public void Test_03_ClosedNote_NoRepair()
	{
		Assert.AreEqual(StorageRepair.None, StorageSessionRules.ChooseRepair(StorageSessionRules.ClosedNote));
		Assert.AreEqual(StorageRepair.None, StorageSessionRules.ChooseRepair(StorageSessionRules.ClosedNote + "\r\n"));
	}

	/// <summary>A note that cannot be understood, such as an empty or damaged one, counts as open.</summary>
	[TestMethod]
	public void Test_04_DamagedNote_FullRepair()
	{
		Assert.AreEqual(StorageRepair.Full, StorageSessionRules.ChooseRepair(string.Empty));
		Assert.AreEqual(StorageRepair.Full, StorageSessionRules.ChooseRepair("closed"));
		Assert.AreEqual(StorageRepair.Full, StorageSessionRules.ChooseRepair("Clo"));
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
