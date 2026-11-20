using CommunityToolkit.Mvvm.Input;
using DevTestPlatform.Catalog;
using DevTestPlatform.Fixtures;
using DevTestPlatform.Rendering;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages;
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
                ValidatePhoneOnboardingStepViewModel Phone = new ValidatePhoneOnboardingStepViewModel
                {
                    SelectedCountry = ISO_3166_1.Countries.First(Country => Country.Alpha2 == (Scenario.Key == "country-se" ? "SE" : "US")),
                    PhoneNumber = Scenario.Value,
                    IsBusy = Scenario.IsBusy,
                    IsPhoneReadOnly = Scenario.Key == "read-only"
                };
                return new RenderSession(Offline(new ValidatePhoneStepView(Phone)), Phone);
            case "onboarding.email":
                ValidateEmailOnboardingStepViewModel Email = new ValidateEmailOnboardingStepViewModel { EmailText = Scenario.Value, IsBusy = Scenario.IsBusy };
                return new RenderSession(Offline(new ValidateEmailStepView(Email)), Email);
            case "onboarding.username":
                NameEntryOnboardingStepViewModel Username = new NameEntryOnboardingStepViewModel { Username = Scenario.Value };
                return new RenderSession(new NameEntryStepView(Username), Username);
            case "onboarding.account":
                CreateAccountOnboardingStepViewModel Account = new CreateAccountOnboardingStepViewModel { IsBusy = Scenario.IsBusy };
                if (Scenario.Key == "backend-error")
                {
                    Account.ErrorMessage = "Please try again.";
                    Account.ErrorDetails = "Step: CreateAccount" + Environment.NewLine + "TimeoutException: The request timed out.";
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
            case "verification.phone-code":
                ValidatePhoneOnboardingStepViewModel PhoneCode = new ValidatePhoneOnboardingStepViewModel
                {
                    SelectedCountry = ISO_3166_1.Countries.First(Country => Country.Alpha2 == "US"),
                    PhoneNumber = OnboardingFixtures.phone
                };
                ShowCode(PhoneCode, Scenario);
                return new RenderSession(Offline(new ValidatePhoneStepView(PhoneCode)), PhoneCode);
            case "verification.email-code":
                ValidateEmailOnboardingStepViewModel EmailCode = new ValidateEmailOnboardingStepViewModel { EmailText = OnboardingFixtures.email };
                ShowCode(EmailCode, Scenario);
                return new RenderSession(Offline(new ValidateEmailStepView(EmailCode)), EmailCode);
            case "components.text-button":
                TextButton Button = new TextButton
                {
                    LabelData = AppResources.SendCode,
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

    /// <summary>Makes a step that would talk to the live verification service look only: sending a code, checking one and
    /// asking for a new one go to the real service, so the preview takes no taps or typing.</summary>
    /// <param name="View">The step's view.</param>
    /// <returns>The same view.</returns>
    private static View Offline(View View)
    {
        View.InputTransparent = true;
        return View;
    }

    /// <summary>Opens a code step's code entry in a scenario's state. No code is ever checked: the code is set before the entry
    /// is shown, and a code is only checked when its last digit is typed into a shown entry.</summary>
    /// <param name="Step">The phone or email step.</param>
    /// <param name="Scenario">The controlled visual state.</param>
    private static void ShowCode(CodeStepViewModel Step, ScenarioDefinition Scenario)
    {
        Step.CodeText = Scenario.Value;
        Step.IsCodeSent = true;
        Step.CountDownSeconds = Scenario.Key == "empty" ? 0 : 30;
        Step.CodeState = Scenario.Key switch
        {
            "verifying" => CodeEntryState.Checking,
            "verified" => CodeEntryState.Accepted,
            "wrong" => CodeEntryState.Wrong,
            "expired" => CodeEntryState.Expired,
            "backend-error" => CodeEntryState.Failed,
            _ => CodeEntryState.Entering
        };
    }
}
