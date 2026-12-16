using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UnitTests.Scan;

/// <summary>Checks whether the user's ID lets the general scanner open codes that need one, and if not, why.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ScanIdStatusTests
{
	private static readonly DateTime now = new(2028, 6, 1, 12, 0, 0);

	/// <summary>A valid Basic ID keeps all its links while a Personal ID is being checked.</summary>
	[TestMethod]
	public void Test_01_ApprovedId_AllSchemesWithOrWithoutPendingApplication()
	{
		string[] Expected = ["tagsign", "iotid", "iotsc", "iotdisco", "xmpp", "edaler", "nfeat"];
		foreach (bool Pending in new[] { false, true })
		{
			ScanIdStatus Status = ScanDecider.ClassifyId(true, Pending, now.AddYears(1), now);
			Assert.AreEqual(ScanIdStatus.Valid, Status);
			CollectionAssert.AreEquivalent(Expected, ScanCodeKinds.AllowedSchemes(Status));
		}
	}

	/// <summary>Both ends of the validity period are inclusive. An absent end date does not expire an ID.</summary>
	[TestMethod]
	public void Test_01a_ApprovedId_ValidityBoundaries()
	{
		Assert.AreEqual(ScanIdStatus.Valid, ScanDecider.ClassifyId(true, false, null, now));
		Assert.AreEqual(ScanIdStatus.Valid, ScanDecider.ClassifyId(true, false, DateTime.MinValue, now));
		Assert.AreEqual(ScanIdStatus.Valid, ScanDecider.ClassifyId(true, false, now, now, now));
		Assert.AreEqual(ScanIdStatus.Missing, ScanDecider.ClassifyId(true, false, null, now, now.AddTicks(1)));
		Assert.AreEqual(ScanIdStatus.Expired, ScanDecider.ClassifyId(true, false, now.AddTicks(-1), now));
		Assert.AreEqual(ScanIdStatus.BeingChecked, ScanDecider.ClassifyId(true, true, now.AddTicks(-1), now));
	}

	/// <summary>Only the sign-in request can open without a valid ID. Sign-in itself has its own check.</summary>
	[TestMethod]
	public void Test_01b_NoValidId_OnlySignInScheme()
	{
		foreach (ScanIdStatus Status in new[] { ScanIdStatus.Missing, ScanIdStatus.Expired, ScanIdStatus.BeingChecked })
			CollectionAssert.AreEqual(new[] { "tagsign" }, ScanCodeKinds.AllowedSchemes(Status));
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
