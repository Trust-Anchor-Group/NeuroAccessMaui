using CommunityToolkit.Mvvm.Input;
using DevTestPlatform.Catalog;
using DevTestPlatform.Fixtures;
using DevTestPlatform.Rendering;
using DevTestPlatform.Resources;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Pages.Onboarding.ViewModels;
using NeuroAccessMaui.UI.Pages.Onboarding.Views;

namespace DevTestPlatform.ProductionAdapters;

/// <summary>Constructs current production views with their current strongly typed ViewModels.</summary>
public sealed class ProductionScreenAdapter
{
    /// <summary>Creates one independently owned preview from current production code.</summary>
    /// <param name="Screen">The selected production render subject.</param>
    /// <param name="Scenario">Its controlled visual state.</param>
    /// <returns>A new rendering session.</returns>
    public RenderSession Create(ScreenDefinition Screen, ScenarioDefinition Scenario)
    {
        switch (Screen.Key)
        {
            case "onboarding.provider":
                WelcomeOnboardingStepViewModel Welcome = new WelcomeOnboardingStepViewModel { IsLoading = false };
                return new RenderSession(new WelcomeStepView(Welcome), Welcome);
            case "onboarding.phone":
            case "verification.phone-code":
                PreviewPhoneStep Phone = new(Scenario);
                ApplyVerification(Phone, Scenario);
                return new RenderSession(new ValidatePhoneStepView(Phone), Phone);
            case "onboarding.email":
            case "verification.email-code":
                PreviewEmailStep Email = new(Scenario);
                ApplyVerification(Email, Scenario);
                return new RenderSession(new ValidateEmailStepView(Email), Email);
            case "onboarding.username":
                NameEntryOnboardingStepViewModel Username = new NameEntryOnboardingStepViewModel { Username = Scenario.Value };
                if (Username.IsUsernameNotAllowed)
                    Username.AlternativeName = UsernameRules.Suggest(Scenario.Value, 42);
                return new RenderSession(new NameEntryStepView(Username), Username);
            case "onboarding.account":
                CreateAccountOnboardingStepViewModel Account = new CreateAccountOnboardingStepViewModel { IsBusy = Scenario.IsBusy };
                if (Scenario.Key == "backend-error")
                {
                    Account.ErrorMessage = ServiceRef.Localizer[nameof(AppResources.SignUpSetupFailedTitle)];
                    Account.ErrorDetails = nameof(OnboardingStep.CreateAccount) + Environment.NewLine + nameof(TimeoutException);
                    Account.SetupState = AccountSetupState.Failed;
                }
                return new RenderSession(new CreateAccountStepView(Account), Account);
            case "onboarding.pin":
                DefinePasswordOnboardingStepViewModel Password = new DefinePasswordOnboardingStepViewModel
                {
                    PasswordText1 = Scenario.Value,
                    PasswordText2 = Scenario.Key == "mismatch" ? "258048" : Scenario.Value
                };
                return new RenderSession(new DefinePasswordStepView(Password), Password);
            case "onboarding.biometrics":
                BiometricsOnboardingStepViewModel Biometrics = new BiometricsOnboardingStepViewModel();
                return new RenderSession(new BiometricsStepView(Biometrics), Biometrics);
            case "onboarding.finalize":
                FinalizeOnboardingStepViewModel Finalize = new FinalizeOnboardingStepViewModel();
                return new RenderSession(new FinalizeStepView(Finalize), Finalize);
            case "components.text-button":
                TextButton Button = new TextButton
                {
                    LabelData = Scenario.IsBusy ? DevText.Get("Loading") : ServiceRef.Localizer[nameof(AppResources.SendCode)],
                    IsEnabled = Scenario.Key != "disabled" && !Scenario.IsBusy,
                    Command = new RelayCommand(() => { }),
                    AutomationId = NeuroAccessMaui.UI.Automation.AutomationIds.DevButtonComponentsTextbuttonSample
                };
                Button.SetDynamicResource(VisualElement.StyleProperty, "FilledTextButton");
                return new RenderSession(Button);
            case "components.composite-entry":
                CompositeEntry Entry = new CompositeEntry
                {
                    EntryData = Scenario.Value,
                    IsEnabled = Scenario.Key != "disabled",
                    IsValid = Scenario.Key != "invalid",
                    Keyboard = Keyboard.Telephone,
                    AutomationId = NeuroAccessMaui.UI.Automation.AutomationIds.DevInputComponentsCompositeentrySample
                };
                Entry.SetDynamicResource(VisualElement.StyleProperty, "RegularCompositeEntry");
                return new RenderSession(Entry, AfterLoaded: Scenario.Key == "focused" ? () => Entry.Focus() : null);
            default:
                throw new InvalidOperationException($"No current-production adapter for {Screen.Key}.");
        }
    }

    /// <summary>Opens a code step's code entry in a scenario's state. No code is ever checked: the code is set before the entry
    /// is shown, and a code is only checked when its last digit is typed into a shown entry.</summary>
    /// <param name="Step">The phone or email step.</param>
    /// <param name="Scenario">The controlled visual state.</param>
    private static void ApplyVerification(CodeStepViewModel Step, ScenarioDefinition Scenario)
    {
        if (VerificationFixture.For(Scenario) is not VerificationFixture Fixture)
            return;

        Step.CodeText = Fixture.Digits;
        Step.CodeState = Fixture.State;
        Step.CountDownSeconds = Fixture.SecondsLeft;
        Step.IsCodeSent = true;
    }
}
