using System;
using System.Collections.Generic;
using System.Linq;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides which steps an onboarding scenario has, where it starts, which steps are passed over, which step comes next,
	/// and from which steps the user can't go back.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The onboarding coordinator asks these rules before every move, so a
	/// step that becomes unnecessary during the flow is passed over from then on.
	/// </remarks>
	public static class OnboardingRules
	{
		/// <summary>
		/// The reason given when the user has finished a step that is not shown again.
		/// </summary>
		public const string StepCompletedReason = "StepCompleted";

		/// <summary>
		/// The reason given when the profile already has an approved or pending identity.
		/// </summary>
		public const string IdentityAlreadyEstablishedReason = "IdentityAlreadyEstablished";

		/// <summary>
		/// The reason given when the phone number was confirmed with a temporary test code.
		/// </summary>
		public const string TemporaryOtpUsedReason = "TemporaryOtpUsed";

		/// <summary>
		/// The reason given when an account from another phone is taken over.
		/// </summary>
		public const string AccountTransferredReason = "AccountTransferred";

		/// <summary>
		/// The reason given when the profile already has an account.
		/// </summary>
		public const string AccountAlreadySelectedReason = "AccountAlreadySelected";

		/// <summary>
		/// The reason given when the profile already has an approved identity.
		/// </summary>
		public const string IdentityAlreadyPresentReason = "IdentityAlreadyPresent";

		/// <summary>
		/// The reason given when the profile already has a PIN.
		/// </summary>
		public const string PasswordAlreadyDefinedReason = "PasswordAlreadyDefined";

		/// <summary>
		/// The reason given when the app is already unlocked with the fingerprint or face.
		/// </summary>
		public const string BiometricsAlreadyEnabledReason = "BiometricsAlreadyEnabled";

		/// <summary>
		/// The reason given when the phone can't unlock the app with a fingerprint or face.
		/// </summary>
		public const string BiometricsUnavailableReason = "BiometricsUnavailable";

		/// <summary>
		/// Gets the steps of a scenario, in the order they are shown.
		/// </summary>
		/// <param name="Scenario">The scenario.</param>
		/// <returns>The steps. The last one is always <see cref="OnboardingStep.Finalize"/>.</returns>
		public static IReadOnlyList<OnboardingStep> BaseSequence(OnboardingScenario Scenario)
		{
			OnboardingStep[] Steps = Scenario switch
			{
				OnboardingScenario.FullSetup => new OnboardingStep[]
				{
					OnboardingStep.Welcome,
					OnboardingStep.ValidatePhone,
					OnboardingStep.ValidateEmail,
					OnboardingStep.NameEntry,
					OnboardingStep.CreateAccount,
					OnboardingStep.DefinePassword,
					OnboardingStep.Biometrics,
					OnboardingStep.Finalize
				},
				OnboardingScenario.ChangePin => new OnboardingStep[]
				{
					OnboardingStep.DefinePassword,
					OnboardingStep.Biometrics,
					OnboardingStep.Finalize
				},
				OnboardingScenario.ReverifyIdentity => new OnboardingStep[]
				{
					OnboardingStep.ValidatePhone,
					OnboardingStep.ValidateEmail,
					OnboardingStep.CreateAccount,
					OnboardingStep.Finalize
				},
				_ => new OnboardingStep[]
				{
					OnboardingStep.Welcome,
					OnboardingStep.Finalize
				}
			};

			return Steps;
		}

		/// <summary>
		/// Decides if a step is passed over, and why.
		/// </summary>
		/// <param name="Step">The step.</param>
		/// <param name="Facts">What is known about the profile and the phone.</param>
		/// <param name="Reason">Why the step is passed over, for the log, or an empty string when it is shown.</param>
		/// <returns>If the step is passed over. <see cref="OnboardingStep.Welcome"/> and <see cref="OnboardingStep.Finalize"/>
		/// are never passed over, unless the user has finished them.</returns>
		public static bool TryGetSkipReason(OnboardingStep Step, OnboardingFacts Facts, out string Reason)
		{
			Reason = string.Empty;

			if (Facts.CompletedSteps.Contains(Step))
			{
				Reason = StepCompletedReason;
				return true;
			}

			bool KeepsIdentity = Facts.Scenario != OnboardingScenario.ReverifyIdentity &&
				(Facts.TransferIncludesIdentity || Facts.HasEstablishedIdentity);

			switch (Step)
			{
				case OnboardingStep.ValidatePhone:
					if (KeepsIdentity)
						Reason = IdentityAlreadyEstablishedReason;
					break;

				case OnboardingStep.ValidateEmail:
					if (Facts.UsedTemporaryCode)
						Reason = TemporaryOtpUsedReason;
					else if (KeepsIdentity)
						Reason = IdentityAlreadyEstablishedReason;
					break;

				case OnboardingStep.NameEntry:
					if (Facts.Scenario != OnboardingScenario.ReverifyIdentity && (Facts.HasAccount || Facts.HasPendingTransfer))
						Reason = Facts.HasPendingTransfer ? AccountTransferredReason : AccountAlreadySelectedReason;
					break;

				case OnboardingStep.CreateAccount:
					if (Facts.Scenario != OnboardingScenario.ReverifyIdentity)
					{
						if (Facts.TransferIncludesIdentity)
							Reason = AccountTransferredReason;
						else if (Facts.Identity == OnboardingIdentityStatus.Approved)
							Reason = IdentityAlreadyPresentReason;
					}
					break;

				case OnboardingStep.DefinePassword:
					if (Facts.Scenario != OnboardingScenario.ChangePin && Facts.HasLocalPassword)
						Reason = PasswordAlreadyDefinedReason;
					break;

				case OnboardingStep.Biometrics:
					if (Facts.BiometricsOn)
						Reason = BiometricsAlreadyEnabledReason;
					else if (!Facts.BiometricsSupported)
						Reason = BiometricsUnavailableReason;
					break;
			}

			return Reason.Length > 0;
		}

		/// <summary>
		/// Gets the step a scenario starts at. A sign-up left halfway starts where it was left: at the PIN when the profile has
		/// an identity, and at the phone number when it has an account but no identity.
		/// </summary>
		/// <param name="Facts">What is known about the profile and the phone.</param>
		/// <param name="Sequence">The steps of the scenario, used for scenarios without a rule of their own.</param>
		/// <returns>The first step to show. The coordinator still passes over it if it should be skipped.</returns>
		public static OnboardingStep InitialStep(OnboardingFacts Facts, IReadOnlyList<OnboardingStep> Sequence)
		{
			switch (Facts.Scenario)
			{
				case OnboardingScenario.FullSetup:
					if (Facts.HasEstablishedIdentity)
						return OnboardingStep.DefinePassword;
					if (Facts.HasAccount)
						return OnboardingStep.ValidatePhone;
					return OnboardingStep.Welcome;

				case OnboardingScenario.ReverifyIdentity:
					return OnboardingStep.ValidatePhone;

				case OnboardingScenario.ChangePin:
					return OnboardingStep.DefinePassword;

				default:
					return Sequence.Count > 0 ? Sequence[0] : OnboardingStep.Finalize;
			}
		}

		/// <summary>
		/// Gets if the phone step names the provider the user signs up with: during sign-up, once an invite code or a code
		/// from an old phone has chosen one. Without a provider, nothing of any provider is shown.
		/// </summary>
		/// <param name="Scenario">The scenario, if known.</param>
		/// <param name="Domain">The provider's domain in the profile, if any.</param>
		/// <returns>If the provider is named.</returns>
		public static bool NamesProvider(OnboardingScenario? Scenario, string? Domain)
		{
			return Scenario == OnboardingScenario.FullSetup && !string.IsNullOrWhiteSpace(Domain);
		}

		/// <summary>
		/// Gets if the phone step keeps the number on file, so the user confirms it rather than types one: when the identity
		/// is confirmed again, and when a sign-up resumes with an account. Without a number on file, as after an account was
		/// moved from an old phone, there is nothing to keep, and the user types one.
		/// </summary>
		/// <param name="Scenario">The scenario.</param>
		/// <param name="HasAccount">If the profile has an account.</param>
		/// <param name="StoredNumber">The number on file, if any.</param>
		/// <returns>If the number can't be changed.</returns>
		public static bool KeepsStoredPhoneNumber(OnboardingScenario Scenario, bool HasAccount, string? StoredNumber)
		{
			if (string.IsNullOrWhiteSpace(StoredNumber))
				return false;

			return Scenario == OnboardingScenario.ReverifyIdentity || (Scenario == OnboardingScenario.FullSetup && HasAccount);
		}

		/// <summary>
		/// Gets if a step shows its title in the page header, in the compact style, rather than in the page. The PIN step
		/// does, as the design of choosing a PIN has it.
		/// </summary>
		/// <param name="Step">The step.</param>
		/// <returns>If the title is in the header.</returns>
		public static bool HasTitleInHeader(OnboardingStep Step)
		{
			return Step == OnboardingStep.DefinePassword;
		}

		/// <summary>
		/// Gets if a scenario ends on the page that says everything is set. Sign-up goes straight to Home instead, which says
		/// what the basic ID is and offers the next step; the page only opens the app, so nothing is lost.
		/// </summary>
		/// <param name="Scenario">The scenario.</param>
		/// <returns>If the last page is shown.</returns>
		public static bool ShowsFinishPage(OnboardingScenario Scenario)
		{
			return Scenario != OnboardingScenario.FullSetup;
		}

		/// <summary>
		/// Gets if the user can't go back from a step: once the PIN is being chosen, the steps before it are done.
		/// </summary>
		/// <param name="Step">The step.</param>
		/// <returns>If going back is not allowed.</returns>
		public static bool IsBackRestricted(OnboardingStep Step)
		{
			return Step is OnboardingStep.DefinePassword or OnboardingStep.Biometrics or OnboardingStep.Finalize;
		}

		/// <summary>
		/// Gets the step shown once an invitation has been used. Sign-up goes on from the welcome step, where invitations are
		/// read, whatever step is on screen: a link opened from another app is read while sign-up shows the step it resumes at,
		/// such as the phone step when the phone has an account, and the invitation may have set that sign-up aside.
		/// </summary>
		/// <param name="Sequence">The steps of the scenario, in order.</param>
		/// <param name="IsSkipped">Tells if a step is passed over.</param>
		/// <returns>The step, or null if the scenario has no welcome step.</returns>
		public static OnboardingStep? StepAfterInvitation(IReadOnlyList<OnboardingStep> Sequence, Func<OnboardingStep, bool> IsSkipped)
		{
			return NextShownStep(Sequence, OnboardingStep.Welcome, IsSkipped);
		}

		/// <summary>
		/// Gets the step shown after another one: the next step in the sequence that is not passed over.
		/// <see cref="OnboardingStep.Finalize"/> is never passed over.
		/// </summary>
		/// <param name="Sequence">The steps of the scenario, in order.</param>
		/// <param name="From">The step to go on from.</param>
		/// <param name="IsSkipped">Tells if a step is passed over.</param>
		/// <returns>The next step, or null if <paramref name="From"/> is the last one or not in the sequence.</returns>
		public static OnboardingStep? NextShownStep(IReadOnlyList<OnboardingStep> Sequence, OnboardingStep From, Func<OnboardingStep, bool> IsSkipped)
		{
			int Index = -1;

			for (int i = 0; i < Sequence.Count; i++)
			{
				if (Sequence[i] == From)
				{
					Index = i;
					break;
				}
			}

			if (Index < 0)
				return null;

			for (int i = Index + 1; i < Sequence.Count; i++)
			{
				OnboardingStep Candidate = Sequence[i];
				if (Candidate == OnboardingStep.Finalize || !IsSkipped(Candidate))
					return Candidate;
			}

			return null;
		}
	}
}
