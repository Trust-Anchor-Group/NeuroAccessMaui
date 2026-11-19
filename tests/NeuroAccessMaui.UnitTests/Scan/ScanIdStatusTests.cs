using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UnitTests.Scan;

/// <summary>Checks whether the user's ID lets the general scanner open codes that need one, and if not, why.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ScanIdStatusTests
{
	private static readonly DateTime now = new(2028, 6, 1, 12, 0, 0);

	/// <summary>Takes an approved ID with personal details as valid, also after its end date, as the scanner always has.</summary>
	[TestMethod]
	public void Test_01_ApprovedId_Valid()
	{
		Assert.AreEqual(ScanIdStatus.Valid, ScanDecider.ClassifyId(true, false, null, now));
		Assert.AreEqual(ScanIdStatus.Valid, ScanDecider.ClassifyId(true, true, now.AddYears(-1), now));
	}

	/// <summary>Says the ID is being checked while an application waits.</summary>
	[TestMethod]
	public void Test_02_PendingApplication_BeingChecked()
	{
		Assert.AreEqual(ScanIdStatus.BeingChecked, ScanDecider.ClassifyId(false, true, null, now));
	}

	/// <summary>Says the ID is being checked, rather than expired, when a new application waits after the old ID ended.</summary>
	[TestMethod]
	public void Test_03_PendingApplicationAfterExpiry_BeingChecked()
	{
		Assert.AreEqual(ScanIdStatus.BeingChecked, ScanDecider.ClassifyId(false, true, now.AddDays(-1), now));
	}

	/// <summary>Says the ID has expired when its end date has passed.</summary>
	[TestMethod]
	public void Test_04_EndedValidity_Expired()
	{
		Assert.AreEqual(ScanIdStatus.Expired, ScanDecider.ClassifyId(false, false, now.AddMinutes(-1), now));
	}

	/// <summary>Says the user needs an ID when there is none, or when one that isn't enough has not ended.</summary>
	[TestMethod]
	public void Test_05_NoId_Missing()
	{
		Assert.AreEqual(ScanIdStatus.Missing, ScanDecider.ClassifyId(false, false, null, now));
		Assert.AreEqual(ScanIdStatus.Missing, ScanDecider.ClassifyId(false, false, now.AddYears(1), now));
	}
}
