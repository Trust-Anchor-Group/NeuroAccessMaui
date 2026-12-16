using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DevTestPlatform.Catalog;
using DevTestPlatform.Fakes;
using DevTestPlatform.Navigation;
using DevTestPlatform.ProductionAdapters;
using DevTestPlatform.Rendering;
using DevTestPlatform.Resources;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Pages.Onboarding.ViewModels;

namespace DevTestPlatform.UI.ViewModels;

/// <summary>Owns developer chrome and a current-production render session without substituting its BindingContext.</summary>
public partial class PreviewViewModel : BaseViewModel
{
    private readonly ProductionScreenAdapter adapter;
    private readonly DevNavigationService navigation;
    private readonly ScenarioSimulationService simulations;
    private RenderSession? session;
    private CancellationTokenSource? simulationCancellation;
    private ScenarioDefinition? scenario;
    /// <summary>The localized subject and scenario title.</summary>
    [ObservableProperty] private string title = string.Empty;
    /// <summary>The title shown in the production header for this step.</summary>
    [ObservableProperty] private string headerTitle = string.Empty;
    /// <summary>The step caption for a full sign-up.</summary>
    [ObservableProperty] private string headerCaption = string.Empty;
    /// <summary>The step position, shared by a destination and its verification screen.</summary>
    [ObservableProperty] private SignUpPosition position;
    /// <summary>The interaction scope of the preview.</summary>
    [ObservableProperty] private string details = string.Empty;
    /// <summary>The current render or simulation diagnostic.</summary>
    [ObservableProperty] private string diagnostics = string.Empty;
    /// <summary>The production view with its developer preview host.</summary>
    [ObservableProperty] private View? preview;
    /// <summary>The current framed or fullscreen presentation mode.</summary>
    [ObservableProperty] private PreviewMode mode;

    /// <summary>Creates a production preview coordinator.</summary>
    /// <param name="Adapter">The current-production subject factory.</param>
    /// <param name="Navigation">The developer catalog navigation.</param>
    /// <param name="Simulations">The local simulated outcome service.</param>
    public PreviewViewModel(ProductionScreenAdapter Adapter, DevNavigationService Navigation, ScenarioSimulationService Simulations)
    {
        this.adapter = Adapter;
        this.navigation = Navigation;
        this.simulations = Simulations;
    }
    /// <summary>Gets whether developer scenario chrome is visible.</summary>
    public bool ShowChrome => this.Mode == PreviewMode.Framed;
    /// <summary>Gets whether developer diagnostics contain a message.</summary>
    public bool HasDiagnostics => this.Diagnostics.Length > 0;
    partial void OnModeChanged(PreviewMode value) => this.OnPropertyChanged(nameof(this.ShowChrome));
    partial void OnDiagnosticsChanged(string value) => this.OnPropertyChanged(nameof(this.HasDiagnostics));

    /// <summary>Creates a fresh controlled production view and catches construction failures.</summary>
    /// <param name="Screen">The production render subject.</param>
    /// <param name="Scenario">Its controlled visual state.</param>
    /// <returns>The preview preparation operation.</returns>
    public Task LoadAsync(ScreenDefinition Screen, ScenarioDefinition Scenario)
        => MainThread.InvokeOnMainThreadAsync(() => this.LoadOnMainThreadAsync(Screen, Scenario));

    private async Task LoadOnMainThreadAsync(ScreenDefinition Screen, ScenarioDefinition Scenario)
    {
        await this.ReleaseAsync();
        this.scenario = Scenario;
        this.Title = $"{DevText.Get(Screen.NameKey)} — {DevText.Get(Scenario.NameKey)}";
        this.Details = Screen.IsComponent ? DevText.Get("ComponentNotice") : DevText.Get("VisualNotice");
        this.Diagnostics = Scenario.OutcomeKey.Length > 0 ? DevText.Get(Scenario.OutcomeKey) : string.Empty;
        try
        {
            this.session = this.adapter.Create(Screen, Scenario);
            this.session.Failed += this.OnRenderFailed;
            this.session.Content.InputTransparent = !Screen.IsComponent;
            this.Preview = this.CreateHost(this.session.Content);
        }
        catch (Exception Exception)
        {
            this.Diagnostics = $"{DevText.Get("RenderFailure")} {Exception.GetType().Name}: {Exception.Message}";
            System.Diagnostics.Debug.WriteLine(Exception);
            await this.ReleaseAsync();
        }
    }

    private View CreateHost(View Content)
    {
        if (Content.BindingContext is not BaseOnboardingStepViewModel Step)
        {
            return new Grid
            {
                Padding = new Thickness(24),
                Children = { new VerticalStackLayout { Children = { Content }, VerticalOptions = LayoutOptions.Center } }
            };
        }

        this.HeaderTitle = OnboardingRules.HasTitleInHeader(Step.Step) ? Step.Title : string.Empty;
        this.Position = SignUpProgress.Of(Step.Step, OnboardingRules.BaseSequence(OnboardingScenario.FullSetup), _ => true);
        this.HeaderCaption = this.Position.IsShown
            ? ServiceRef.Localizer[nameof(AppResources.SignUpStepOf), this.Position.Index, this.Position.Count]
            : string.Empty;
        return new ScrollView { Content = new Grid { Padding = new Thickness(0, 8, 0, 32), Children = { Content } } };
    }

    /// <summary>Shows the production send failure sheet when the selected preview is on screen.</summary>
    /// <returns>The task that completes when the sheet closes.</returns>
    public async Task ShowScenarioAlertAsync()
    {
        if (this.session is null || this.scenario?.ScreenKey != "onboarding.phone")
            return;

        if (this.scenario.Key == "network-error")
            await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertNoConnectionTitle)],
                ServiceRef.Localizer[nameof(AppResources.AlertOnboardingNoCodeOfflineBody)]);
        else if (this.scenario.Key == "backend-error")
            await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertOnboardingCodeNotSentTitle)],
                ServiceRef.Localizer[nameof(AppResources.AlertOnboardingPhoneCodeNotSentBody)]);
    }

    private void OnRenderFailed(Exception Exception) => MainThread.BeginInvokeOnMainThread(() =>
    {
        this.Diagnostics = $"{DevText.Get("RenderFailure")} {Exception.GetType().Name}: {Exception.Message}";
        System.Diagnostics.Debug.WriteLine(Exception);
    });

    [RelayCommand]
    private void ToggleFullscreen() => this.Mode = this.ShowChrome ? PreviewMode.Fullscreen : PreviewMode.Framed;

    [RelayCommand]
    private async Task BackAsync()
    {
        if (!this.ShowChrome)
            this.Mode = PreviewMode.Framed;
        else
            await this.navigation.GoBackAsync();
    }

    [RelayCommand]
    private async Task SimulateAsync()
    {
        if (this.scenario is null)
            return;
        this.simulationCancellation?.Cancel();
        this.simulationCancellation?.Dispose();
        CancellationTokenSource Cancellation = new CancellationTokenSource();
        this.simulationCancellation = Cancellation;
        this.Diagnostics = DevText.Get("Pending");
        try
        {
            this.Diagnostics = await this.simulations.RunAsync(this.scenario, Cancellation.Token);
            await this.ShowScenarioAlertAsync();
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>Stops pending simulations and releases the current production view and ViewModel.</summary>
    /// <returns>The cleanup operation.</returns>
    public Task ReleaseAsync() => MainThread.InvokeOnMainThreadAsync(this.ReleaseOnMainThreadAsync);

    private async Task ReleaseOnMainThreadAsync()
    {
        this.simulationCancellation?.Cancel();
        this.simulationCancellation?.Dispose();
        this.simulationCancellation = null;
        this.Preview = null;
        this.Position = SignUpPosition.None;
        this.HeaderTitle = string.Empty;
        this.HeaderCaption = string.Empty;
        RenderSession? Previous = this.session;
        this.session = null;
        this.scenario = null;
        if (Previous is not null)
        {
            Previous.Failed -= this.OnRenderFailed;
            await Previous.DisposeAsync();
        }
    }
}
