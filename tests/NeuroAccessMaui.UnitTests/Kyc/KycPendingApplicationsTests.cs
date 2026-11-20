using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that a new application for a Personal ID is never sent while another one waits for review on the server.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycPendingApplicationsTests
{
	private static readonly DateTime earlier = new(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc);
	private static readonly DateTime later = new(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc);

	/// <summary>Sends the new application when nothing waits for review: approved, rejected and obsoleted identities don't count.</summary>
	[TestMethod]
	public void Test_01_NothingWaiting_Sends()
	{
		KycServerApplication[] OnServer =
		[
			new("basic@legal.example.org", false, earlier),
			new("rejected@legal.example.org", false, earlier),
			new("obsoleted@legal.example.org", false, later)
		];

		KycSendCheck Check = KycPendingApplications.Check(OnServer, [], null);

		Assert.AreEqual(KycSendCheckKind.Send, Check.Kind);
		Assert.IsNull(Check.ApplicationId);
	}

	/// <summary>Takes in an application that waits for review but that the profile does not hold, instead of sending a second
	/// one. This is the application a reference kept after the profile lost it.</summary>
	[TestMethod]
	public void Test_02_UntrackedWaiting_IsAdopted()
	{
		KycServerApplication[] OnServer = [new("orphan@legal.example.org", true, earlier)];

		KycSendCheck Check = KycPendingApplications.Check(OnServer, [], null);

		Assert.AreEqual(KycSendCheckKind.Adopt, Check.Kind);
		Assert.AreEqual("orphan@legal.example.org", Check.ApplicationId);
	}

	/// <summary>Shows the application the profile holds when it still waits for review, without taking anything in.</summary>
	[TestMethod]
	public void Test_03_TrackedWaiting_IsShown()
	{
		KycServerApplication[] OnServer =
		[
			new("tracked@legal.example.org", true, earlier),
			new("orphan@legal.example.org", true, later)
		];

		KycSendCheck Check = KycPendingApplications.Check(OnServer, [], "tracked@legal.example.org");

		Assert.AreEqual(KycSendCheckKind.ShowTracked, Check.Kind);
		Assert.AreEqual("tracked@legal.example.org", Check.ApplicationId);
	}

	/// <summary>Leaves out applications withdrawn but not yet obsoleted, the ID in use, the reserved preview the new
	/// application completes, and the application being replaced.</summary>
	[TestMethod]
	public void Test_04_Excluded_DoNotCount()
	{
		KycServerApplication[] OnServer =
		[
			new("abandoned@legal.example.org", true, earlier),
			new("inuse@legal.example.org", true, earlier),
			new("reserved@legal.example.org", true, earlier),
			new("replaced@legal.example.org", true, later)
		];
		string?[] Excluded = ["abandoned", "inuse@legal.example.org", "reserved@legal.example.org", "replaced@legal.example.org", null];

		KycSendCheck Check = KycPendingApplications.Check(OnServer, Excluded, "replaced@legal.example.org");

		Assert.AreEqual(KycSendCheckKind.Send, Check.Kind);
	}

	/// <summary>Takes in the newest of several applications that wait for review.</summary>
	[TestMethod]
	public void Test_05_SeveralWaiting_NewestIsAdopted()
	{
		KycServerApplication[] OnServer =
		[
			new("old@legal.example.org", true, earlier),
			new("new@legal.example.org", true, later)
		];

		KycSendCheck Check = KycPendingApplications.Check(OnServer, [], "gone@legal.example.org");

		Assert.AreEqual(KycSendCheckKind.Adopt, Check.Kind);
		Assert.AreEqual("new@legal.example.org", Check.ApplicationId);
	}

	/// <summary>Compares identities without their domain and without regard to case, as the list of withdrawn applications
	/// stores them.</summary>
	[TestMethod]
	public void Test_06_DomainAndCase_AreIgnored()
	{
		Assert.IsTrue(KycPendingApplications.SameIdentity("2F1C@legal.example.org", "2f1c"));
		Assert.IsTrue(KycPendingApplications.SameIdentity(" 2f1c@legal.example.org", "2f1c@LEGAL.example.org"));
		Assert.IsFalse(KycPendingApplications.SameIdentity("2f1c@legal.example.org", "77b0@legal.example.org"));
		Assert.IsFalse(KycPendingApplications.SameIdentity(null, "2f1c"));

		KycSendCheck Check = KycPendingApplications.Check([new("2F1C@legal.example.org", true, earlier)], [], "2f1c");
		Assert.AreEqual(KycSendCheckKind.ShowTracked, Check.Kind);
	}
}
