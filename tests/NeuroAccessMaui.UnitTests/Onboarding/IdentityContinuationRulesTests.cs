using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks what the step that sets up the basic ID does with an application it sent before: continue it, take it in, or apply again with new keys.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdentityContinuationRulesTests
{
	private const string sentId = "2c1f6a0e-7d5b-4c2a-9f1e-3b8d6a4e1c07@legal.example.org";

	/// <summary>Resumes a pending application only during setup and adopts an approved one in either flow.</summary>
	/// <param name="Scenario">Reason for onboarding.</param>
	/// <param name="Pending">Expected handling of an application awaiting approval.</param>
	[TestMethod]
	[DataRow(OnboardingScenario.FullSetup, IdentityContinuation.Continue)]
	[DataRow(OnboardingScenario.ReverifyIdentity, IdentityContinuation.ApplyAgain)]
	public void Test_01_SentApplication(OnboardingScenario Scenario, IdentityContinuation Pending)
	{
		Assert.AreEqual(Pending, Decide(Scenario, sentId, CreateCandidate()));
		Assert.AreEqual(IdentityContinuation.TakeIn, Decide(Scenario, sentId, CreateApproved()));
	}

	/// <summary>Requires an unclaimed application that can be signed with the current keys.</summary>
	/// <param name="Approved">Whether the provider already approved the application.</param>
	[TestMethod]
	[DataRow(false)]
	[DataRow(true)]
	public void Test_01a_UnsuitableApplication_StartsOver(bool Approved)
	{
		WaitingApplication Candidate = Approved ? CreateApproved() : CreateCandidate();
		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, sentId, Candidate with { HasOwner = true }));
		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, sentId, Candidate with { HasPreviewLink = true }));
		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, sentId, Candidate with { CanSignWithCurrentKeys = false }));
	}

	/// <summary>Matches the remembered application without its domain and without regard to case, as ID applications do.</summary>
	[TestMethod]
	public void Test_02_SentBefore_OtherDomainAndCase_Continued()
	{
		string Remembered = "2C1F6A0E-7D5B-4C2A-9F1E-3B8D6A4E1C07";

		Assert.AreEqual(IdentityContinuation.Continue, Decide(OnboardingScenario.FullSetup, Remembered, CreateCandidate()));
	}

	/// <summary>Never uses an application the step didn't send, even one that is otherwise fine or approved.</summary>
	[TestMethod]
	public void Test_04_NotSentBefore_AppliedAgain()
	{
		WaitingApplication Other = CreateCandidate() with { Id = "9e0d1c2b-3a4f-5e6d-7c8b-9a0f1e2d3c4b@legal.example.org" };
		WaitingApplication OtherApproved = CreateApproved() with { Id = Other.Id };

		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, sentId, Other));
		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, sentId, OtherApproved));
	}

	/// <summary>Never uses an application when the step sent none.</summary>
	[TestMethod]
	public void Test_05_NothingSent_AppliedAgain()
	{
		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, null, CreateCandidate()));
		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, " ", CreateApproved()));
	}

	/// <summary>Applies again when the application was turned down, neither waiting nor approved.</summary>
	[TestMethod]
	public void Test_06_TurnedDown_AppliedAgain()
	{
		WaitingApplication Done = CreateCandidate() with { IsPending = false };

		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, sentId, Done));
	}

	/// <summary>Never uses an application with another phone number.</summary>
	[TestMethod]
	public void Test_10_OtherPhone_AppliedAgain()
	{
		ApplicationDetails Confirmed = CreateConfirmed() with { Phone = "+46709876543" };

		Assert.AreEqual(IdentityContinuation.ApplyAgain,
			IdentityContinuationRules.Decide(OnboardingScenario.FullSetup, sentId, CreateCandidate(), Confirmed));
	}

	/// <summary>Never uses an application with another email address, also one that differs only in case.</summary>
	[TestMethod]
	public void Test_11_OtherEmail_AppliedAgain()
	{
		ApplicationDetails Other = CreateConfirmed() with { Email = "someone.else@example.org" };
		ApplicationDetails OtherCase = CreateConfirmed() with { Email = "Anna@example.org" };

		Assert.AreEqual(IdentityContinuation.ApplyAgain, IdentityContinuationRules.Decide(OnboardingScenario.FullSetup, sentId, CreateCandidate(), Other));
		Assert.AreEqual(IdentityContinuation.ApplyAgain, IdentityContinuationRules.Decide(OnboardingScenario.FullSetup, sentId, CreateCandidate(), OtherCase));
	}

	/// <summary>Never uses an application with another country, but takes a country code in either case.</summary>
	[TestMethod]
	public void Test_12_OtherCountry_AppliedAgain()
	{
		ApplicationDetails Other = CreateConfirmed() with { Country = "NO" };
		ApplicationDetails LowerCase = CreateConfirmed() with { Country = "se" };

		Assert.AreEqual(IdentityContinuation.ApplyAgain, IdentityContinuationRules.Decide(OnboardingScenario.FullSetup, sentId, CreateCandidate(), Other));
		Assert.AreEqual(IdentityContinuation.Continue, IdentityContinuationRules.Decide(OnboardingScenario.FullSetup, sentId, CreateCandidate(), LowerCase));
	}

	/// <summary>Never uses an application that carries no email address when one was confirmed.</summary>
	[TestMethod]
	public void Test_13_MissingDetail_AppliedAgain()
	{
		WaitingApplication NoEmail = CreateCandidate() with { Details = CreateConfirmed() with { Email = string.Empty } };

		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, sentId, NoEmail));
	}

	/// <summary>Leaves out the spaces around the details when comparing them.</summary>
	[TestMethod]
	public void Test_14_SameDetails_IgnoresSurroundingSpaces()
	{
		ApplicationDetails Spaced = new(" +46701234567 ", "anna@example.org ", " SE");

		Assert.IsTrue(IdentityContinuationRules.SameDetails(Spaced, CreateConfirmed()));
	}

	/// <summary>Never takes in an approved application with other details.</summary>
	[TestMethod]
	public void Test_18_Approved_OtherDetails_AppliedAgain()
	{
		WaitingApplication Other = CreateApproved() with { Details = CreateConfirmed() with { Phone = "+46709876543" } };

		Assert.AreEqual(IdentityContinuation.ApplyAgain, Decide(OnboardingScenario.FullSetup, sentId, Other));
	}

	private static IdentityContinuation Decide(OnboardingScenario Scenario, string? Remembered, WaitingApplication Candidate)
	{
		return IdentityContinuationRules.Decide(Scenario, Remembered, Candidate, CreateConfirmed());
	}

	private static WaitingApplication CreateCandidate()
	{
		return new WaitingApplication(sentId, true, false, false, false, true, CreateConfirmed());
	}

	private static WaitingApplication CreateApproved()
	{
		return new WaitingApplication(sentId, false, true, false, false, true, CreateConfirmed());
	}

	private static ApplicationDetails CreateConfirmed()
	{
		return new ApplicationDetails("+46701234567", "anna@example.org", "SE");
	}
}
