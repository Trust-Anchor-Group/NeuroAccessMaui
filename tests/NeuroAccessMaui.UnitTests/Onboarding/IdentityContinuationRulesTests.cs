using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks when the step that sets up the basic ID continues an application it sent, instead of applying again with new keys.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdentityContinuationRulesTests
{
	private const string sentId = "2c1f6a0e-7d5b-4c2a-9f1e-3b8d6a4e1c07@legal.example.org";

	/// <summary>Continues the application this visit sent, when it waits, the phone can sign for it, nothing else claims it, and it carries the confirmed details.</summary>
	[TestMethod]
	public void Test_01_SentThisVisit_Continued()
	{
		Assert.IsTrue(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, CreateCandidate(), CreateConfirmed()));
	}

	/// <summary>Matches the remembered application without its domain and without regard to case, as ID applications do.</summary>
	[TestMethod]
	public void Test_02_SentThisVisit_OtherDomainAndCase_Continued()
	{
		string Remembered = "2C1F6A0E-7D5B-4C2A-9F1E-3B8D6A4E1C07";

		Assert.IsTrue(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, Remembered, CreateCandidate(), CreateConfirmed()));
	}

	/// <summary>Never continues when the ID is confirmed again, where the old keys may just have been reported as misused.</summary>
	[TestMethod]
	public void Test_03_ReverifyIdentity_NeverContinued()
	{
		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.ReverifyIdentity, sentId, CreateCandidate(), CreateConfirmed()));
	}

	/// <summary>Never continues an application this visit didn't send, even one that is otherwise fine.</summary>
	[TestMethod]
	public void Test_04_NotSentThisVisit_NotContinued()
	{
		WaitingApplication Other = CreateCandidate() with { Id = "9e0d1c2b-3a4f-5e6d-7c8b-9a0f1e2d3c4b@legal.example.org" };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, Other, CreateConfirmed()));
	}

	/// <summary>Never continues when this visit sent nothing.</summary>
	[TestMethod]
	public void Test_05_NothingSentThisVisit_NotContinued()
	{
		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, null, CreateCandidate(), CreateConfirmed()));
		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, " ", CreateCandidate(), CreateConfirmed()));
	}

	/// <summary>Never continues an application that no longer waits for the provider.</summary>
	[TestMethod]
	public void Test_06_NotPending_NotContinued()
	{
		WaitingApplication Done = CreateCandidate() with { IsPending = false };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, Done, CreateConfirmed()));
	}

	/// <summary>Never continues a foreign pending application: one the phone's keys can't sign for, even with the same
	/// identifier and details.</summary>
	[TestMethod]
	public void Test_07_Foreign_CantSign_NotContinued()
	{
		WaitingApplication Foreign = CreateCandidate() with { CanSignWithCurrentKeys = false };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, Foreign, CreateConfirmed()));
	}

	/// <summary>Never continues an application an ID application on the phone follows.</summary>
	[TestMethod]
	public void Test_08_FollowedByIdApplication_NotContinued()
	{
		WaitingApplication Owned = CreateCandidate() with { HasOwner = true };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, Owned, CreateConfirmed()));
	}

	/// <summary>Never continues an application linked to a preview, which belongs to whoever sent the preview.</summary>
	[TestMethod]
	public void Test_09_LinkedToPreview_NotContinued()
	{
		WaitingApplication Linked = CreateCandidate() with { HasPreviewLink = true };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, Linked, CreateConfirmed()));
	}

	/// <summary>Never continues an application with another phone number.</summary>
	[TestMethod]
	public void Test_10_OtherPhone_NotContinued()
	{
		ApplicationDetails Confirmed = CreateConfirmed() with { Phone = "+46709876543" };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, CreateCandidate(), Confirmed));
	}

	/// <summary>Never continues an application with another email address, also one that differs only in case.</summary>
	[TestMethod]
	public void Test_11_OtherEmail_NotContinued()
	{
		ApplicationDetails Other = CreateConfirmed() with { Email = "someone.else@example.org" };
		ApplicationDetails OtherCase = CreateConfirmed() with { Email = "Anna@example.org" };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, CreateCandidate(), Other));
		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, CreateCandidate(), OtherCase));
	}

	/// <summary>Never continues an application with another country, but takes a country code in either case.</summary>
	[TestMethod]
	public void Test_12_OtherCountry_NotContinued()
	{
		ApplicationDetails Other = CreateConfirmed() with { Country = "NO" };
		ApplicationDetails LowerCase = CreateConfirmed() with { Country = "se" };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, CreateCandidate(), Other));
		Assert.IsTrue(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, CreateCandidate(), LowerCase));
	}

	/// <summary>Never continues an application that carries no email address when one was confirmed.</summary>
	[TestMethod]
	public void Test_13_MissingDetail_NotContinued()
	{
		WaitingApplication NoEmail = CreateCandidate() with { Details = CreateConfirmed() with { Email = string.Empty } };

		Assert.IsFalse(IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, NoEmail, CreateConfirmed()));
	}

	/// <summary>Leaves out the spaces around the details when comparing them.</summary>
	[TestMethod]
	public void Test_14_SameDetails_IgnoresSurroundingSpaces()
	{
		ApplicationDetails Spaced = new(" +46701234567 ", "anna@example.org ", " SE");

		Assert.IsTrue(IdentityContinuationRules.SameDetails(Spaced, CreateConfirmed()));
	}

	/// <summary>Uses the same check as ID applications: what that check would take in is what can be continued.</summary>
	[TestMethod]
	public void Test_15_FollowsAdoptionCheck()
	{
		bool[] Values = [false, true];

		foreach (bool HasOwner in Values)
		{
			foreach (bool HasPreviewLink in Values)
			{
				foreach (bool CanSign in Values)
				{
					WaitingApplication Candidate = CreateCandidate() with
					{
						HasOwner = HasOwner,
						HasPreviewLink = HasPreviewLink,
						CanSignWithCurrentKeys = CanSign
					};
					bool Expected = NeuroAccessMaui.UI.Pages.Kyc.KycAdoptionRules.Decide(HasOwner, HasPreviewLink, CanSign) ==
						NeuroAccessMaui.UI.Pages.Kyc.KycAdoptionDecision.AttachToCurrent;

					Assert.AreEqual(Expected, IdentityContinuationRules.CanContinue(OnboardingScenario.FullSetup, sentId, Candidate, CreateConfirmed()),
						$"Owner {HasOwner}, preview {HasPreviewLink}, can sign {CanSign}");
				}
			}
		}
	}

	private static WaitingApplication CreateCandidate()
	{
		return new WaitingApplication(sentId, true, false, false, true, CreateConfirmed());
	}

	private static ApplicationDetails CreateConfirmed()
	{
		return new ApplicationDetails("+46701234567", "anna@example.org", "SE");
	}
}
