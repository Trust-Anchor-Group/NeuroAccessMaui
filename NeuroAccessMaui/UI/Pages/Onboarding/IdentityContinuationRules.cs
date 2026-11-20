using System;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides what the step that sets up the basic ID does with an application it sent before: continue it by marking it
	/// ready for approval again, take it in when the provider approved it meanwhile, or apply again with new keys.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can link it.</para>
	/// <para>An application is used again only when all of these hold:</para>
	/// <list type="bullet">
	/// <item>it is the application the step sent, matched by the identifier remembered when applying;</item>
	/// <item>the check for adopting an application that ID applications use, <see cref="KycAdoptionRules.Decide"/>, would
	/// take it in: the phone's keys can sign for it, and it is neither followed by an ID application nor linked to a
	/// preview;</item>
	/// <item>it carries the phone number, email address and country just confirmed.</item>
	/// </list>
	/// <para>Such an application is taken in when it is approved, in any scenario: it carries keys the phone holds, and new
	/// keys would make an approved ID unusable. It is continued when it still waits, except when the ID is confirmed again,
	/// where a waiting application is never continued. Anything else is not used, and the step applies again with new
	/// keys.</para>
	/// </remarks>
	public static class IdentityContinuationRules
	{
		/// <summary>
		/// Decides what is done with an application the step sent before.
		/// </summary>
		/// <param name="Scenario">The onboarding scenario.</param>
		/// <param name="Remembered">The identifier of the application the step sent, or null if it sent none.</param>
		/// <param name="Candidate">The application at the provider.</param>
		/// <param name="Confirmed">The details just confirmed.</param>
		/// <returns>What is done with the application.</returns>
		public static IdentityContinuation Decide(OnboardingScenario Scenario, string? Remembered, WaitingApplication Candidate, ApplicationDetails Confirmed)
		{
			if (!KycPendingApplications.SameIdentity(Candidate.Id, Remembered))
				return IdentityContinuation.ApplyAgain;

			KycAdoptionDecision Adoption = KycAdoptionRules.Decide(Candidate.HasOwner, Candidate.HasPreviewLink, Candidate.CanSignWithCurrentKeys);
			if (Adoption != KycAdoptionDecision.AttachToCurrent || !SameDetails(Candidate.Details, Confirmed))
				return IdentityContinuation.ApplyAgain;

			if (Candidate.IsApproved)
				return IdentityContinuation.TakeIn;

			if (Candidate.IsPending && Scenario != OnboardingScenario.ReverifyIdentity)
				return IdentityContinuation.Continue;

			return IdentityContinuation.ApplyAgain;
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
