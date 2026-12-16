using DevTestPlatform.Catalog;
using DevTestPlatform.Fixtures;
using NeuroAccessMaui.UI.Pages.Onboarding.ViewModels;

namespace DevTestPlatform.ProductionAdapters
{
	/// <summary>Records the synthetic destination without sending an email or starting a resend timer.</summary>
	internal sealed class PreviewEmailStep : ValidateEmailOnboardingStepViewModel
	{
		/// <summary>Creates an email entry or verification preview.</summary>
		/// <param name="Scenario">The selected fixture and visual state.</param>
		public PreviewEmailStep(ScenarioDefinition Scenario)
		{
			this.EmailText = Scenario.ScreenKey == "verification.email-code" ? OnboardingFixtures.email : Scenario.Value;
			this.IsBusy = Scenario.IsBusy;
			this.SentTo = this.CurrentDestination;
		}
	}
}
