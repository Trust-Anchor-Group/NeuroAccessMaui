using System.Collections.Generic;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// What onboarding knows about the user's profile and the phone when it decides which steps to show.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The coordinator fills it in from the profile each time it decides.
	/// </remarks>
	public sealed class OnboardingFacts
	{
		/// <summary>
		/// The scenario being run.
		/// </summary>
		public OnboardingScenario Scenario { get; init; } = OnboardingScenario.FullSetup;

		/// <summary>
		/// Where the identity in the profile stands.
		/// </summary>
		public OnboardingIdentityStatus Identity { get; init; } = OnboardingIdentityStatus.None;

		/// <summary>
		/// If the profile has an account.
		/// </summary>
		public bool HasAccount { get; init; }

		/// <summary>
		/// If an account from another phone waits to be taken over.
		/// </summary>
		public bool HasPendingTransfer { get; init; }

		/// <summary>
		/// If the account waiting to be taken over comes with its identity.
		/// </summary>
		public bool TransferIncludesIdentity { get; init; }

		/// <summary>
		/// If the profile has a PIN.
		/// </summary>
		public bool HasLocalPassword { get; init; }

		/// <summary>
		/// If the phone number was confirmed with a temporary test code.
		/// </summary>
		public bool UsedTemporaryCode { get; init; }

		/// <summary>
		/// If the app is already unlocked with the fingerprint or face.
		/// </summary>
		public bool BiometricsOn { get; init; }

		/// <summary>
		/// If the phone can unlock the app with a fingerprint or face.
		/// </summary>
		public bool BiometricsSupported { get; init; }

		/// <summary>
		/// The steps the user has finished and that are not shown again.
		/// </summary>
		public IReadOnlyCollection<OnboardingStep> CompletedSteps { get; init; } = [];

		/// <summary>
		/// If the profile has an identity that is approved or waiting for approval.
		/// </summary>
		public bool HasEstablishedIdentity => this.Identity is OnboardingIdentityStatus.Approved or OnboardingIdentityStatus.Pending;
	}
}
