using DevTestPlatform.Catalog;
using DevTestPlatform.Fixtures;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Pages.Onboarding.ViewModels;

namespace DevTestPlatform.ProductionAdapters
{
	/// <summary>Records the synthetic destination without sending an SMS or starting a resend timer.</summary>
	internal sealed class PreviewPhoneStep : ValidatePhoneOnboardingStepViewModel
	{
		/// <summary>Creates a phone entry or verification preview.</summary>
		/// <param name="Scenario">The selected fixture and visual state.</param>
		public PreviewPhoneStep(ScenarioDefinition Scenario)
		{
			this.SelectedCountry = ISO_3166_1.Countries.First(Country => Country.Alpha2 == (Scenario.Key == "country-se" ? "SE" : "US"));
			this.PhoneNumber = Scenario.ScreenKey == "verification.phone-code" ? OnboardingFixtures.phone : Scenario.Value;
			this.IsBusy = Scenario.IsBusy;
			this.IsPhoneReadOnly = Scenario.Key == "read-only";
			this.SentTo = this.CurrentDestination;
		}

		/// <inheritdoc/>
		protected override string SentToDisplay => SignUpText.GroupPhoneNumber(this.SentTo, this.SelectedCountry.DialCode);
	}
}
