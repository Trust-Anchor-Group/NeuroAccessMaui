using System;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides if the step that sets up the basic ID continues an application it already sent, by marking it ready for
	/// approval again, instead of applying again with new keys.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can link it.</para>
	/// <para>An application is continued only when all of these hold:</para>
	/// <list type="bullet">
	/// <item>the scenario is not confirming the ID again, where the old keys may just have been reported as misused;</item>
	/// <item>it is the application this visit sent, matched by the identifier remembered when applying;</item>
	/// <item>it still waits for the provider;</item>
	/// <item>the check for adopting an application that ID applications use, <see cref="KycAdoptionRules.Decide"/>, would
	/// take it in: the phone's keys can sign for it, and it is neither followed by an ID application nor linked to a
	/// preview;</item>
	/// <item>it carries the phone number, email address and country just confirmed, so the provider's check can pass.</item>
	/// </list>
	/// <para>Anything else is not continued, and the step applies again with new keys.</para>
	/// </remarks>
	public static class IdentityContinuationRules
	{
		/// <summary>
		/// Decides if a waiting application is continued.
		/// </summary>
		/// <param name="Scenario">The onboarding scenario.</param>
		/// <param name="SentThisVisit">The identifier of the application this visit sent, or null if it sent none.</param>
		/// <param name="Candidate">The application at the provider.</param>
		/// <param name="Confirmed">The details just confirmed.</param>
		/// <returns>If the application is continued.</returns>
		public static bool CanContinue(OnboardingScenario Scenario, string? SentThisVisit, WaitingApplication Candidate, ApplicationDetails Confirmed)
		{
			if (Scenario == OnboardingScenario.ReverifyIdentity)
				return false;

			if (!KycPendingApplications.SameIdentity(Candidate.Id, SentThisVisit))
				return false;

			if (!Candidate.IsPending)
				return false;

			KycAdoptionDecision Decision = KycAdoptionRules.Decide(Candidate.HasOwner, Candidate.HasPreviewLink, Candidate.CanSignWithCurrentKeys);
			if (Decision != KycAdoptionDecision.AttachToCurrent)
				return false;

			return SameDetails(Candidate.Details, Confirmed);
		}

		/// <summary>
		/// Gets if an application carries the details just confirmed. Phone numbers and email addresses are compared as they
		/// are, without the spaces around them; country codes without regard to case.
		/// </summary>
		/// <param name="Carried">The details the application carries.</param>
		/// <param name="Confirmed">The details just confirmed.</param>
		/// <returns>If they are the same.</returns>
		public static bool SameDetails(ApplicationDetails Carried, ApplicationDetails Confirmed)
		{
			return string.Equals(Carried.Phone.Trim(), Confirmed.Phone.Trim(), StringComparison.Ordinal) &&
				string.Equals(Carried.Email.Trim(), Confirmed.Email.Trim(), StringComparison.Ordinal) &&
				string.Equals(Carried.Country.Trim(), Confirmed.Country.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}
}
