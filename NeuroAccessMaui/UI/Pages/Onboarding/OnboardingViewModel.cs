using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Xml;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.UI.Pages.Onboarding.ViewModels;
using NeuroAccessMaui.UI.Pages.Startup;
using NeuroAccessMaui.UI.Popups.OnboardingHelp;
using NeuroAccessMaui.UI.Popups.QR;
using NeuroAccessMaui.UI.Popups.Settings;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Coordinates the onboarding steps: which steps a scenario has, which are passed over, where the user is in the bar of
	/// steps, and moving between them.
	/// </summary>
	public partial class OnboardingViewModel : BaseViewModel
	{
		private sealed record StepDescriptor(OnboardingStep Step, Func<bool> Include, Func<bool> Skip);

		private readonly Dictionary<OnboardingStep, BaseOnboardingStepViewModel> stepViewModels = new Dictionary<OnboardingStep, BaseOnboardingStepViewModel>();
		private readonly Dictionary<OnboardingStep, StepDescriptor> descriptorMap = new Dictionary<OnboardingStep, StepDescriptor>();
		private readonly List<StepDescriptor> descriptorOrder = new List<StepDescriptor>();
		private readonly List<OnboardingStep> scenarioSequence = new List<OnboardingStep>();
		private readonly HashSet<OnboardingStep> loggedSkips = new HashSet<OnboardingStep>();
		private readonly HashSet<OnboardingStep> completedSteps = new HashSet<OnboardingStep>();
		private readonly HashSet<OnboardingStep> visitedSteps = new HashSet<OnboardingStep>();
		private List<OnboardingStep> activeSequence = new List<OnboardingStep>();
		private readonly OnboardingNavigationArgs navigationArgs;
		private readonly OnboardingScenario scenario;
		private OnboardingTransferContext? transferContext;
		private bool isUpdatingSelection;
		private bool isCompleting;
		private bool hasLoggedSequence;
		private bool allStepsSkippable;
		private bool hasActivatedStep;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsSummaryStep))]
		[NotifyPropertyChangedFor(nameof(IsOnWelcomeStep))]
		private OnboardingStep currentStep;

		[ObservableProperty]
		private string selectedStateKey = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
		[NotifyPropertyChangedFor(nameof(HeaderBackCommand))]
		private bool canGoBack;

		/// <summary>
		/// The title in the page header, for the PIN step, whose title sits there in the compact style, or an empty string,
		/// which hides it. The other steps show their title in the page.
		/// </summary>
		[ObservableProperty]
		private string headerTitle = string.Empty;

		/// <summary>
		/// The quiet line under the bar of steps, such as "Sign up, step 2 of 4", or an empty string when there is no bar.
		/// </summary>
		[ObservableProperty]
		private string headerCaption = string.Empty;

		/// <summary>
		/// The number of steps in the bar of steps, or 0 when there is no bar.
		/// </summary>
		[ObservableProperty]
		private int headerStepCount;

		/// <summary>
		/// How many steps of the bar are filled: the number of the step shown.
		/// </summary>
		[ObservableProperty]
		private double headerStepIndex;

		[ObservableProperty]
		private ObservableCollection<LanguageInfo> languages = new ObservableCollection<LanguageInfo>(App.SupportedLanguages);

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(LanguageDescription))]
		private LanguageInfo selectedLanguage = App.SelectedLanguage;

		public OnboardingViewModel()
		{
			OnboardingNavigationArgs? Args = ServiceRef.NavigationService.PopLatestArgs<OnboardingNavigationArgs>();
			if (Args is null)
			{
				ServiceRef.LogService.LogWarning("Onboarding navigation arguments missing. Using defaults.");
				Args = new OnboardingNavigationArgs();
			}

			this.navigationArgs = Args;
			this.scenario = this.navigationArgs.Scenario;
			ServiceRef.LogService.LogInformational("Onboarding scenario selected.",
				new KeyValuePair<string, object?>("Scenario", this.scenario.ToString()));
			this.InitializeDescriptors();
		}

		public bool IsSummaryStep => this.CurrentStep == OnboardingStep.Finalize;

		public bool IsOnWelcomeStep => this.CurrentStep == OnboardingStep.Welcome;

		/// <summary>
		/// What the header's Back button does: going back a step, or nothing, which hides the button, when the user can't go
		/// back from the step shown.
		/// </summary>
		public IAsyncRelayCommand? HeaderBackCommand => this.CanGoBack ? this.GoBackCommand : null;

		/// <summary>
		/// The spoken name of the language button, which says the language in use.
		/// </summary>
		public string LanguageDescription => ServiceRef.Localizer[nameof(AppResources.SignUpLanguage), this.SelectedLanguage?.MyNativeName ?? string.Empty];

		public OnboardingScenario Scenario => this.scenario;

		internal bool HasPendingTransfer => this.transferContext is not null;

		internal bool PendingTransferIncludesLegalIdentity => this.transferContext?.HasLegalIdentity == true;

		public void RegisterStep(BaseOnboardingStepViewModel stepViewModel)
		{
			if (this.stepViewModels.ContainsKey(stepViewModel.Step))
			{
				return;
			}

			this.stepViewModels[stepViewModel.Step] = stepViewModel;
			stepViewModel.AttachCoordinator(this);
		}

		/// <summary>
		/// Forgets an account from an old phone that the user decided not to move.
		/// </summary>
		internal void ClearTransferContext()
		{
			if (this.transferContext is null)
				return;

			this.transferContext = null;
			ServiceRef.LogService.LogInformational("Transfer context cleared.");
			this.BuildActiveSequence();
		}

		internal Task ApplyTransferContextAsync(OnboardingTransferContext context)
		{
			this.transferContext = context;
			ServiceRef.LogService.LogInformational("Transfer context applied.",
				new KeyValuePair<string, object?>("HasLegalIdentity", context.HasLegalIdentity));
			this.BuildActiveSequence();
			return Task.CompletedTask;
		}

		internal async Task<bool> TryFinalizeTransferAsync(bool showBusyOverlay)
		{
			OnboardingTransferContext? context = this.transferContext;
			if (context is null)
			{
				return false;
			}

			if (showBusyOverlay)
			{
				await MainThread.InvokeOnMainThreadAsync(() => this.SetIsBusy(true));
			}

			try
			{
				bool connected = await ConnectToAccountAsync(
					context.AccountName,
					context.Password,
					context.PasswordMethod,
					string.Empty,
					context.LegalIdDefinition,
					string.Empty);

				if (connected)
				{
					this.transferContext = null;
					this.BuildActiveSequence();
				}

				return connected;
			}
			finally
			{
				if (showBusyOverlay)
				{
					await MainThread.InvokeOnMainThreadAsync(() => this.SetIsBusy(false));
				}
			}
		}

		/// <summary>
		/// Attempts to connect to the transferred account and import any provided legal identity definition.
		/// </summary>
		/// <param name="AccountName">The account name.</param>
		/// <param name="Password">The password.</param>
		/// <param name="PasswordMethod">The password hashing method.</param>
		/// <param name="LegalIdentityJid">Optional legal identity JID to select, if provided.</param>
		/// <param name="LegalIdDefinition">Optional legal identity definition to import.</param>
		/// <param name="Pin">Optional local PIN to store.</param>
		/// <returns>true if the connection Succeeded; otherwise, false.</returns>
		internal static async Task<bool> ConnectToAccountAsync(string AccountName, string Password, string PasswordMethod, string LegalIdentityJid, XmlElement? LegalIdDefinition, string Pin)
		{
			ServiceRef.LogService.LogInformational("Attempting transferred account connection.",
				new KeyValuePair<string, object?>("Account", AccountName),
				new KeyValuePair<string, object?>("Domain", ServiceRef.TagProfile.Domain));

			try
			{
				async Task OnConnected(XmppClient Client)
				{
					ServiceRef.LogService.LogInformational("XMPP account connected. Discovering identities.");
					DateTime Now = DateTime.Now;
					LegalIdentity? CreatedIdentity = null;
					LegalIdentity? ApprovedIdentity = null;
					bool ServiceDiscoverySucceeded = ServiceRef.TagProfile.NeedsUpdating() ? await ServiceRef.XmppService.DiscoverServices(Client) : true;
					ServiceRef.LogService.LogInformational($"Service discovery result: {ServiceDiscoverySucceeded}.");
					if (ServiceDiscoverySucceeded && !string.IsNullOrEmpty(ServiceRef.TagProfile.LegalJid))
					{
						bool DestroyContractsClient = false;
						if (!Client.TryGetExtension(typeof(ContractsClient), out IXmppExtension Extension) || Extension is not ContractsClient Contracts)
						{
							Contracts = new ContractsClient(Client, ServiceRef.TagProfile.LegalJid);
							DestroyContractsClient = true;
							ServiceRef.LogService.LogDebug("ContractsClient created for identity operations.");
						}

						try
						{
							if (LegalIdDefinition is not null)
							{
								ServiceRef.LogService.LogInformational("Importing provided LegalId keys.");
								await Contracts.ImportKeys(LegalIdDefinition);
							}

							LegalIdentity[] Identities = await Contracts.GetLegalIdentitiesAsync();
							ServiceRef.LogService.LogInformational($"Fetched {Identities.Length} identities.");
							foreach (LegalIdentity Identity in Identities)
							{
								try
								{
									if ((string.IsNullOrEmpty(LegalIdentityJid) || string.Compare(LegalIdentityJid, Identity.Id, StringComparison.OrdinalIgnoreCase) == 0) &&
										Identity.HasClientSignature && Identity.HasClientPublicKey && Identity.From <= Now && Identity.To >= Now &&
										(Identity.State == IdentityState.Approved || Identity.State == IdentityState.Created) && Identity.ValidateClientSignature() && await Contracts.HasPrivateKey(Identity))
									{
										if (Identity.State == IdentityState.Approved)
										{
											ApprovedIdentity = Identity;
											break;
										}

										CreatedIdentity ??= Identity;
									}
								}
								catch (Exception Ex2)
								{
									ServiceRef.LogService.LogException(Ex2);
								}
							}

							LegalIdentity? SelectedIdentity = ApprovedIdentity ?? CreatedIdentity;
							string SelectedId;
							if (SelectedIdentity is not null)
							{
								ServiceRef.LogService.LogInformational($"Selected identity '{SelectedIdentity.Id}' (State={SelectedIdentity.State}).");
								await ServiceRef.TagProfile.SetAccountAndLegalIdentity(AccountName, Client.PasswordHash, Client.PasswordHashMethod, SelectedIdentity);
								SelectedId = SelectedIdentity.Id;
								ServiceRef.TagProfile.SetXmppPasswordNeedsUpdating(true);
							}
							else
							{
								ServiceRef.LogService.LogInformational("No identity selected; storing account only.");
								ServiceRef.TagProfile.SetAccount(AccountName, Client.PasswordHash, Client.PasswordHashMethod);
								SelectedId = string.Empty;
								ServiceRef.TagProfile.SetXmppPasswordNeedsUpdating(true);
							}

							if (!string.IsNullOrEmpty(Pin))
							{
								ServiceRef.LogService.LogInformational("Local PIN set from invitation.");
								ServiceRef.TagProfile.LocalPassword = Pin;
							}

							foreach (LegalIdentity Identity in Identities)
							{
								if (Identity.Id == SelectedId)
									continue;

								switch (Identity.State)
								{
									case IdentityState.Approved:
									case IdentityState.Created:
										ServiceRef.LogService.LogDebug($"Obsoleting identity '{Identity.Id}'.");
										await Contracts.ObsoleteLegalIdentityAsync(Identity.Id);
										break;
								}
							}
						}
						finally
						{
							if (DestroyContractsClient)
							{
								ServiceRef.LogService.LogDebug("Disposing temporary ContractsClient.");
								Contracts.Dispose();
							}
						}
					}
				}

				(string HostName, int PortNumber, bool IsIp) = await ServiceRef.NetworkService.LookupXmppHostnameAndPort(ServiceRef.TagProfile.Domain ?? string.Empty);
				ServiceRef.LogService.LogInformational($"Connecting to XMPP account Host='{HostName}' Port={PortNumber} IsIp={IsIp}.");
				(bool Succeeded, string? ErrorMessage, string[]? _) = await ServiceRef.XmppService.TryConnectAndConnectToAccount(
					ServiceRef.TagProfile.Domain ?? string.Empty,
					IsIp,
					HostName,
					PortNumber,
					AccountName,
					Password,
					PasswordMethod,
					Constants.LanguageCodes.Default,
					typeof(App).Assembly,
					OnConnected);
				ServiceRef.LogService.LogInformational($"XMPP connect result: {(Succeeded ? "Succeeded" : "Failed")} Error='{ErrorMessage}'.");
				if (!Succeeded && !string.IsNullOrEmpty(ErrorMessage))
					ServiceRef.LogService.LogWarning(ErrorMessage);
				return Succeeded;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return false;
		}

		internal OnboardingStep? GetNextActiveStep(OnboardingStep step)
		{
			this.BuildActiveSequence();
			if (this.activeSequence.Contains(step))
				return OnboardingRules.NextShownStep(this.activeSequence, step, this.IsStepSkipped);

			OnboardingStep? Candidate = this.FindStepInDirection(step, NavigationDirection.Forward);
			if (!Candidate.HasValue)
			{
				return null;
			}

			return this.ResolveStepWithSkipping(Candidate.Value, NavigationDirection.Forward, false);
		}

		internal void MarkStepCompleted(OnboardingStep step)
		{
			if (!this.completedSteps.Add(step))
			{
				return;
			}

			ServiceRef.LogService.LogInformational("Onboarding step marked as completed.",
				new KeyValuePair<string, object?>("Step", step.ToString()),
				new KeyValuePair<string, object?>("Scenario", this.scenario.ToString()));

			this.BuildActiveSequence();
		}

		public T GetStepViewModel<T>(OnboardingStep step) where T : BaseOnboardingStepViewModel
		{
			if (this.stepViewModels.TryGetValue(step, out BaseOnboardingStepViewModel? stepViewModel) && stepViewModel is T typed)
			{
				return typed;
			}

			throw new InvalidOperationException($"Step '{step}' has not been registered.");
		}

		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			LocalizationManager.Current.PropertyChanged += this.LocalizationManager_PropertyChanged;

			this.BuildActiveSequence();
			if (this.allStepsSkippable)
			{
				await this.MoveToStepAsync(OnboardingStep.Finalize, NavigationDirection.Forward);
				await this.CompleteOnboardingAsync(false, true);
				return;
			}

			if (this.activeSequence.Count == 0)
			{
				this.activeSequence.Add(OnboardingStep.Finalize);
			}

			OnboardingStep StartStep = this.ResolveInitialStep();
			await this.MoveToStepAsync(StartStep, NavigationDirection.Forward);

			if (!string.IsNullOrEmpty(this.navigationArgs.PendingIntentUri))
			{
				// Find the viewmodel of WelcomeOnboardingPage
				WelcomeOnboardingStepViewModel WelcomeVM = this.GetStepViewModel<WelcomeOnboardingStepViewModel>(OnboardingStep.Welcome);

				// The prepared invitation carries decrypted contents, so the navigation arguments do not keep it once it is handed over.
				Models.Invitation? PreparedInvitation = this.navigationArgs.PreparedInvitation;
				this.navigationArgs.PreparedInvitation = null;

				await WelcomeVM.HandleInviteCodeFromIntent(this.navigationArgs.PendingIntentUri, PreparedInvitation);
			}
		}

		/// <summary>
		/// Advances the onboarding process to the next step, completing onboarding if no further steps are available.
		/// </summary>
		/// <remarks>If the current step does not allow advancement, the method does not proceed to the next step.
		/// When the final step is reached, onboarding is completed automatically.</remarks>
		/// <returns>A task that represents the asynchronous operation of moving to the next onboarding step or completing onboarding.</returns>
		[RelayCommand]
		private async Task GoToNext()
		{
			if (this.stepViewModels.TryGetValue(this.CurrentStep, out BaseOnboardingStepViewModel? CurrentStepViewModel))
			{
				bool CanAdvance = await CurrentStepViewModel.OnNextAsync();
				if (!CanAdvance)
				{
					return;
				}
			}

			this.BuildActiveSequence();
			OnboardingStep? NextStep = this.FindStepInDirection(this.CurrentStep, NavigationDirection.Forward);
			if (NextStep is null)
			{
				await this.CompleteOnboardingAsync();
				return;
			}

			await this.MoveToStepAsync(NextStep.Value, NavigationDirection.Forward);
		}

		/// <summary>
		/// Navigates to the previous onboarding step if backward navigation is permitted from the current step.
		/// </summary>
		/// <remarks>If the current step restricts backward navigation, this method does not perform any navigation.
		/// If there is no previous step available, the method completes without changing the current step.</remarks>
		/// <returns>A task that represents the asynchronous navigation operation. The task completes when the navigation to the
		/// previous step has finished, or immediately if backward navigation is restricted or no previous step exists.</returns>
		public override async Task GoBack()
		{
			if (IsBackRestrictedStep(this.CurrentStep))
			{
				return;
			}

			if (this.stepViewModels.TryGetValue(this.CurrentStep, out BaseOnboardingStepViewModel? CurrentStepViewModel))
			{
				await CurrentStepViewModel.OnBackAsync();
			}

			this.BuildActiveSequence();
			OnboardingStep? PreviousStep = this.FindStepInDirection(this.CurrentStep, NavigationDirection.Backward);
			if (PreviousStep is null)
			{
				return;
			}

			await this.MoveToStepAsync(PreviousStep.Value, NavigationDirection.Backward);
		}

		/// <summary>
		/// Navigates to the specified onboarding step asynchronously, updating the current step and direction as appropriate.
		/// </summary>
		/// <remarks>If navigation to a previous step is restricted, the operation will not proceed. This method
		/// should be called when transitioning between steps in the onboarding workflow.</remarks>
		/// <param name="Step">The onboarding step to navigate to. Must be a valid step within the onboarding process.</param>
		/// <returns>A task that represents the asynchronous navigation operation.</returns>
		[RelayCommand]
		private async Task GoToStep(OnboardingStep Step)
		{
			NavigationDirection Direction = this.DetermineDirection(this.CurrentStep, Step);
			if (Direction == NavigationDirection.Backward && IsBackRestrictedStep(this.CurrentStep))
			{
				return;
			}

			await this.MoveToStepAsync(Step, Direction);
		}

		/// <inheritdoc/>
		/// <remarks>
		/// The page's view switcher keeps the step views and never disposes them, so the coordinator disposes the step view
		/// models it registered. That ends their subscriptions to the language, the connection and the network.
		/// </remarks>
		public override async Task OnDisposeAsync()
		{
			LocalizationManager.Current.PropertyChanged -= this.LocalizationManager_PropertyChanged;

			foreach (BaseOnboardingStepViewModel StepViewModel in this.stepViewModels.Values)
			{
				try
				{
					await StepViewModel.OnDisposeAsync();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			this.stepViewModels.Clear();
			await base.OnDisposeAsync();
		}

		[RelayCommand]
		private async Task ChangeLanguage()
		{
			await ServiceRef.PopupService.PushAsync<SelectLanguagePopup>();
			this.RefreshLanguage();
		}

		/// <summary>
		/// Shows the texts the coordinator makes in the language in use: the language button, the line under the bar of steps
		/// and the title in the header.
		/// </summary>
		private void RefreshLanguage()
		{
			this.SelectedLanguage = App.SelectedLanguage;
			this.OnPropertyChanged(nameof(this.LanguageDescription));
			this.UpdateHeader(this.CurrentStep);
		}

		private void LocalizationManager_PropertyChanged(object? Sender, System.ComponentModel.PropertyChangedEventArgs E)
		{
			MainThread.BeginInvokeOnMainThread(this.RefreshLanguage);
		}

		[RelayCommand]
		private async Task ExistingAccount()
		{
			OnboardingHelpPopup Popup = new();

			await ServiceRef.PopupService.PushAsync(Popup);
		}

		/// <summary>
		/// Initializes the onboarding step descriptors and prepares the internal collections for the current onboarding
		/// scenario.
		/// </summary>
		/// <remarks>This method resets and populates the descriptor and sequence collections to reflect the steps
		/// required for the current scenario. It should be called before accessing onboarding step descriptors to ensure that
		/// all relevant steps and their conditions are up to date. This method is intended for internal use and is not
		/// thread-safe.</remarks>
		private void InitializeDescriptors()
		{
			this.descriptorOrder.Clear();
			this.descriptorMap.Clear();
			this.scenarioSequence.Clear();

			IReadOnlyList<OnboardingStep> BaseSequence = OnboardingRules.BaseSequence(this.scenario);
			foreach (OnboardingStep Step in BaseSequence)
			{
				this.scenarioSequence.Add(Step);
			}

			HashSet<OnboardingStep> ScenarioSet = new HashSet<OnboardingStep>(this.scenarioSequence);

			this.AddDescriptor(OnboardingStep.Welcome,
				() => ScenarioSet.Contains(OnboardingStep.Welcome),
				() => this.TryGetSkipReason(OnboardingStep.Welcome, out _));
			this.AddDescriptor(OnboardingStep.ValidatePhone,
				() => ScenarioSet.Contains(OnboardingStep.ValidatePhone),
				() => this.TryGetSkipReason(OnboardingStep.ValidatePhone, out _));
			this.AddDescriptor(OnboardingStep.ValidateEmail,
				() => ScenarioSet.Contains(OnboardingStep.ValidateEmail),
				() => this.TryGetSkipReason(OnboardingStep.ValidateEmail, out _));
			this.AddDescriptor(OnboardingStep.NameEntry,
				() => ScenarioSet.Contains(OnboardingStep.NameEntry),
				() => this.TryGetSkipReason(OnboardingStep.NameEntry, out _));
			this.AddDescriptor(OnboardingStep.CreateAccount,
				() => ScenarioSet.Contains(OnboardingStep.CreateAccount),
				() => this.TryGetSkipReason(OnboardingStep.CreateAccount, out _));
			this.AddDescriptor(OnboardingStep.DefinePassword,
				() => ScenarioSet.Contains(OnboardingStep.DefinePassword),
				() => this.TryGetSkipReason(OnboardingStep.DefinePassword, out _));
			this.AddDescriptor(OnboardingStep.Biometrics,
				() => ScenarioSet.Contains(OnboardingStep.Biometrics),
				() => this.TryGetSkipReason(OnboardingStep.Biometrics, out _));
			this.AddDescriptor(OnboardingStep.Finalize,
				() => ScenarioSet.Contains(OnboardingStep.Finalize),
				() => false);
			this.AddDescriptor(OnboardingStep.ContactSupport,
				() => false,
				() => false);
		}

		private void AddDescriptor(OnboardingStep step, Func<bool> include, Func<bool> skip)
		{
			StepDescriptor descriptor = new StepDescriptor(step, include, skip);
			this.descriptorOrder.Add(descriptor);
			this.descriptorMap[step] = descriptor;
		}

		/// <summary>
		/// Builds the current sequence of active onboarding steps based on the configured descriptors and their inclusion or
		/// skip status.
		/// </summary>
		/// <remarks>This method updates the active onboarding sequence to reflect the latest configuration and
		/// conditions. If no steps are included, the sequence will contain only the finalization step. Skip decisions are
		/// evaluated during navigation, so this builder only tracks whether any steps remain visible and records changes
		/// to the deterministic sequence for auditing purposes.</remarks>
		private void BuildActiveSequence()
		{
			List<OnboardingStep> PreviousSequence = this.activeSequence;
			List<OnboardingStep> NewSequence = new List<OnboardingStep>();
			bool HasVisibleSteps = false;

			foreach (StepDescriptor Descriptor in this.descriptorOrder)
			{
				if (!Descriptor.Include())
				{
					continue;
				}

				OnboardingStep Step = Descriptor.Step;
				NewSequence.Add(Step);

				if (Step == OnboardingStep.Finalize)
				{
					continue;
				}

				bool Skip = Descriptor.Skip();
				if (!Skip)
				{
					HasVisibleSteps = true;
				}
			}

			if (NewSequence.Count == 0)
			{
				NewSequence.Add(OnboardingStep.Finalize);
			}

			this.activeSequence = NewSequence;
			this.allStepsSkippable = !HasVisibleSteps;

			bool SequencesEqual = this.AreSequencesEqual(PreviousSequence, NewSequence);
			if (!this.hasLoggedSequence || !SequencesEqual)
			{
				this.hasLoggedSequence = true;
				this.LogSequence("Built onboarding sequence.");
			}
		}

		/// <summary>
		/// Determines whether the specified onboarding step should be skipped and provides the reason if it is skipped.
		/// </summary>
		/// <remarks>The skip reason is provided as a string value in <paramref name="Reason"/> when the method
		/// returns <see langword="true"/>. If the step is not skipped, <paramref name="Reason"/> is set to an empty string.
		/// The possible reasons include completed steps, existing identity or account, previously defined password, enabled
		/// biometrics, or unavailable biometric support.</remarks>
		/// <param name="Step">The onboarding step to evaluate for skipping.</param>
		/// <param name="Reason">When this method returns <see langword="true"/>, contains a string describing the reason the step is skipped;
		/// otherwise, set to an empty string.</param>
		/// <returns>true if the step should be skipped; otherwise, false.</returns>
		private bool TryGetSkipReason(OnboardingStep Step, out string Reason)
		{
			return OnboardingRules.TryGetSkipReason(Step, this.GetFacts(), out Reason);
		}

		/// <summary>
		/// Gets if a step is passed over now. <see cref="OnboardingStep.Finalize"/> never is.
		/// </summary>
		/// <param name="Step">The step.</param>
		/// <returns>If the step is passed over.</returns>
		private bool IsStepSkipped(OnboardingStep Step)
		{
			return Step != OnboardingStep.Finalize && this.TryGetSkipReason(Step, out _);
		}

		/// <summary>
		/// Gathers what the rules need to know about the profile, the phone and a pending transfer.
		/// </summary>
		/// <returns>The facts.</returns>
		private OnboardingFacts GetFacts()
		{
			ITagProfile Profile = ServiceRef.TagProfile;

			return new OnboardingFacts
			{
				Scenario = this.scenario,
				Identity = GetIdentityStatus(Profile.LegalIdentity),
				HasAccount = !string.IsNullOrEmpty(Profile.Account),
				HasPendingTransfer = this.transferContext is not null,
				TransferIncludesIdentity = this.transferContext?.HasLegalIdentity == true,
				HasLocalPassword = Profile.HasLocalPassword,
				UsedTemporaryCode = Profile.TestOtpTimestamp is not null,
				BiometricsOn = Profile.AuthenticationMethod == AuthenticationMethod.Fingerprint,
				BiometricsSupported = ServiceRef.PlatformSpecific.SupportsFingerprintAuthentication,
				CompletedSteps = this.completedSteps
			};
		}

		/// <summary>
		/// Gets where an identity stands, as far as onboarding needs to know.
		/// </summary>
		/// <param name="Identity">The identity in the profile, if any.</param>
		/// <returns>The status.</returns>
		private static OnboardingIdentityStatus GetIdentityStatus(LegalIdentity? Identity)
		{
			if (Identity is null)
				return OnboardingIdentityStatus.None;

			return Identity.State switch
			{
				IdentityState.Approved => OnboardingIdentityStatus.Approved,
				IdentityState.Created => OnboardingIdentityStatus.Pending,
				_ => OnboardingIdentityStatus.Other
			};
		}

		private OnboardingStep ResolveInitialStep()
		{
			OnboardingFacts Facts = this.GetFacts();
			OnboardingStep Step = OnboardingRules.InitialStep(Facts, this.activeSequence);

			if (this.scenario == OnboardingScenario.FullSetup && Step == OnboardingStep.ValidatePhone)
			{
				ServiceRef.LogService.LogInformational("Resuming FullSetup with existing account. Restarting 2FA.",
					new KeyValuePair<string, object?>("Account", ServiceRef.TagProfile.Account));
			}

			return Step;
		}

		private async Task MoveToStepAsync(OnboardingStep Step, NavigationDirection Direction)
		{
			this.BuildActiveSequence();

			OnboardingStep TargetStep = this.ResolveStepWithSkipping(Step, Direction);

			// Sign-up goes straight to Home, which says what the basic ID is; the last page only opens the app.
			if (TargetStep == OnboardingStep.Finalize && !OnboardingRules.ShowsFinishPage(this.scenario))
			{
				await this.CompleteOnboardingAsync(false);
				return;
			}

			this.CurrentStep = TargetStep;
			this.hasActivatedStep = true;
			this.visitedSteps.Add(TargetStep);

			try
			{
				this.isUpdatingSelection = true;
				this.SelectedStateKey = TargetStep.ToStateKey();
			}
			finally
			{
				this.isUpdatingSelection = false;
			}

			this.CanGoBack = !IsBackRestrictedStep(TargetStep) && this.FindStepInDirection(TargetStep, NavigationDirection.Backward).HasValue;
			this.UpdateHeader(TargetStep);

			if (this.stepViewModels.TryGetValue(TargetStep, out BaseOnboardingStepViewModel? StepViewModel))
			{
				await StepViewModel.OnActivatedAsync();
			}
		}

		private OnboardingStep ResolveStepWithSkipping(OnboardingStep Step, NavigationDirection Direction, bool logSkips = true)
		{
			if (Step == OnboardingStep.ContactSupport)
			{
				return Step;
			}

			NavigationDirection EffectiveDirection = Direction == NavigationDirection.None ? NavigationDirection.Forward : Direction;
			OnboardingStep TargetStep = Step;
			int Guard = this.descriptorOrder.Count;

			while (Guard > 0)
			{
				if (!this.descriptorMap.TryGetValue(TargetStep, out StepDescriptor? Descriptor))
				{
					return TargetStep;
				}

				bool Include = Descriptor.Include();
				bool Skip = Descriptor.Skip();

				if (Include && (!Skip || TargetStep == OnboardingStep.Finalize))
				{
					return TargetStep;
				}

				if (Skip && logSkips && this.TryGetSkipReason(TargetStep, out string Reason) && !string.IsNullOrEmpty(Reason) && !this.loggedSkips.Contains(TargetStep))
				{
					this.loggedSkips.Add(TargetStep);
					ServiceRef.LogService.LogInformational("Runtime skipped onboarding step.",
						new KeyValuePair<string, object?>("Step", TargetStep.ToString()),
						new KeyValuePair<string, object?>("Reason", Reason));
				}

				OnboardingStep? NextStep = this.FindStepInDirection(TargetStep, EffectiveDirection);
				if (!NextStep.HasValue)
				{
					break;
				}

				TargetStep = NextStep.Value;
				Guard--;
			}

			return TargetStep;
		}

		private OnboardingStep? FindStepInDirection(OnboardingStep ReferenceStep, NavigationDirection Direction)
		{
			NavigationDirection EffectiveDirection = Direction == NavigationDirection.None ? NavigationDirection.Forward : Direction;

			if (this.activeSequence.Count == 0)
			{
				return null;
			}

			int ActiveIndex = this.activeSequence.IndexOf(ReferenceStep);
			if (ActiveIndex >= 0)
			{
				if (EffectiveDirection == NavigationDirection.Forward)
				{
					if (ActiveIndex >= this.activeSequence.Count - 1)
					{
						return null;
					}

					return this.activeSequence[ActiveIndex + 1];
				}

				if (ActiveIndex == 0)
				{
					return null;
				}

				return this.activeSequence[ActiveIndex - 1];
			}

			int CanonicalIndex = this.GetCanonicalIndex(ReferenceStep);
			if (CanonicalIndex < 0)
			{
				return null;
			}

			if (EffectiveDirection == NavigationDirection.Forward)
			{
				for (int i = CanonicalIndex + 1; i < this.descriptorOrder.Count; i++)
				{
					StepDescriptor Descriptor = this.descriptorOrder[i];
					if (!Descriptor.Include())
					{
						continue;
					}

					if (Descriptor.Skip() && Descriptor.Step != OnboardingStep.Finalize)
					{
						continue;
					}

					if (this.activeSequence.Contains(Descriptor.Step))
					{
						return Descriptor.Step;
					}
				}
			}
			else
			{
				for (int i = CanonicalIndex - 1; i >= 0; i--)
				{
					StepDescriptor Descriptor = this.descriptorOrder[i];
					if (!Descriptor.Include())
					{
						continue;
					}

					if (Descriptor.Skip() && Descriptor.Step != OnboardingStep.Finalize)
					{
						continue;
					}

					if (this.activeSequence.Contains(Descriptor.Step))
					{
						return Descriptor.Step;
					}
				}
			}

			return null;
		}

		private int GetCanonicalIndex(OnboardingStep Step)
		{
			for (int i = 0; i < this.descriptorOrder.Count; i++)
			{
				if (this.descriptorOrder[i].Step == Step)
				{
					return i;
				}
			}

			return -1;
		}

		private NavigationDirection DetermineDirection(OnboardingStep OriginStep, OnboardingStep TargetStep)
		{
			if (OriginStep == TargetStep)
			{
				return NavigationDirection.None;
			}

			int OriginIndex = this.scenarioSequence.IndexOf(OriginStep);
			int TargetIndex = this.scenarioSequence.IndexOf(TargetStep);
			if (OriginIndex >= 0 && TargetIndex >= 0)
			{
				return TargetIndex >= OriginIndex ? NavigationDirection.Forward : NavigationDirection.Backward;
			}

			int CanonicalOriginIndex = this.GetCanonicalIndex(OriginStep);
			int CanonicalTargetIndex = this.GetCanonicalIndex(TargetStep);
			if (CanonicalOriginIndex >= 0 && CanonicalTargetIndex >= 0)
			{
				return CanonicalTargetIndex >= CanonicalOriginIndex ? NavigationDirection.Forward : NavigationDirection.Backward;
			}

			return NavigationDirection.None;
		}

		/// <summary>
		/// Gets the title a step shows in the page header: only the PIN step has one there.
		/// </summary>
		/// <param name="Step">The step shown.</param>
		/// <returns>The title, or an empty string, which hides it.</returns>
		private string GetHeaderTitle(OnboardingStep Step)
		{
			if (!OnboardingRules.HasTitleInHeader(Step))
				return string.Empty;

			return this.stepViewModels.TryGetValue(Step, out BaseOnboardingStepViewModel? StepViewModel) ? StepViewModel.Title : string.Empty;
		}

		private async Task CompleteOnboardingAsync(bool EnsureFinalizeVisible = true, bool AllStepsSkipped = false)
		{
			if (this.isCompleting)
			{
				return;
			}

			this.isCompleting = true;

			if (EnsureFinalizeVisible && this.CurrentStep != OnboardingStep.Finalize)
			{
				await this.MoveToStepAsync(OnboardingStep.Finalize, NavigationDirection.Forward);
			}

			ServiceRef.LogService.LogInformational("Onboarding completion triggered.",
				new KeyValuePair<string, object?>("Scenario", this.scenario.ToString()),
				new KeyValuePair<string, object?>("Path", AllStepsSkipped ? "AllStepsSkipped" : "Standard"));

			await Task.Delay(TimeSpan.FromMilliseconds(300));
			await ServiceRef.NavigationService.SetRootAsync(nameof(LoadingPage));
		}

		private void LogSequence(string Message)
		{
			string StepsValue = string.Join(",", this.activeSequence);
			ServiceRef.LogService.LogInformational(Message,
				new KeyValuePair<string, object?>("Scenario", this.scenario.ToString()),
				new KeyValuePair<string, object?>("Steps", StepsValue));
		}

		private bool AreSequencesEqual(List<OnboardingStep> Left, List<OnboardingStep> Right)
		{
			if (ReferenceEquals(Left, Right))
			{
				return true;
			}

			if (Left.Count != Right.Count)
			{
				return false;
			}

			for (int i = 0; i < Left.Count; i++)
			{
				if (Left[i] != Right[i])
				{
					return false;
				}
			}

			return true;
		}

		partial void OnSelectedStateKeyChanged(string value)
		{
			if (this.isUpdatingSelection)
			{
				return;
			}

			bool IsKnownStep = Enum.TryParse(value, out OnboardingStep ParsedStep);
			if (this.hasActivatedStep && (!IsKnownStep || !this.activeSequence.Contains(ParsedStep)))
			{
				// The view switcher fell back to a step that is not part of this scenario, such as Welcome while changing
				// the PIN. Show the current step again instead of leaving the user on an unrelated page.
				string CurrentStateKey = this.CurrentStep.ToStateKey();
				if (!string.Equals(value, CurrentStateKey, StringComparison.Ordinal))
				{
					MainThread.BeginInvokeOnMainThread(() =>
					{
						if (this.SelectedStateKey == value)
						{
							this.isUpdatingSelection = true;
							try
							{
								this.SelectedStateKey = CurrentStateKey;
							}
							finally
							{
								this.isUpdatingSelection = false;
							}
						}
					});
				}

				return;
			}

			if (IsKnownStep && ParsedStep != this.CurrentStep && this.activeSequence.Contains(ParsedStep))
			{
				NavigationDirection Direction = this.DetermineDirection(this.CurrentStep, ParsedStep);
				if (Direction == NavigationDirection.Backward && IsBackRestrictedStep(this.CurrentStep))
				{
					return;
				}

				_ = this.MoveToStepAsync(ParsedStep, Direction);
			}
		}

		partial void OnSelectedLanguageChanged(LanguageInfo value)
		{
			if (value is null)
			{
				return;
			}

			if (!Equals(App.SelectedLanguage, value))
			{
				// Language synchronization handled elsewhere.
			}
		}

		private enum NavigationDirection
		{
			None = 0,
			Forward = 1,
			Backward = 2
		}

		private static bool IsBackRestrictedStep(OnboardingStep Step)
		{
			return OnboardingRules.IsBackRestricted(Step);
		}

		/// <summary>
		/// Shows where the user is in the bar of steps. Only sign-up and confirming the phone and email again have a bar; a
		/// part is counted when one of its steps is shown now, or was shown before.
		/// </summary>
		/// <param name="Step">The step shown.</param>
		private void UpdateHeader(OnboardingStep Step)
		{
			this.HeaderTitle = this.GetHeaderTitle(Step);

			SignUpPosition Position = this.scenario == OnboardingScenario.ChangePin
				? SignUpPosition.None
				: SignUpProgress.Of(Step, this.activeSequence, this.IsStepCounted);

			if (!Position.IsShown)
			{
				this.HeaderStepCount = 0;
				this.HeaderStepIndex = 0;
				this.HeaderCaption = string.Empty;
				return;
			}

			this.HeaderStepCount = Position.Count;
			this.HeaderStepIndex = Position.Index;
			this.HeaderCaption = this.scenario == OnboardingScenario.FullSetup
				? ServiceRef.Localizer[nameof(AppResources.SignUpStepOf), Position.Index, Position.Count]
				: ServiceRef.Localizer[nameof(AppResources.ContractWizardStepFormat), Position.Index, Position.Count];
		}

		/// <summary>
		/// Gets if a step counts in the bar of steps: it is shown now, or was shown before.
		/// </summary>
		/// <param name="Step">The step.</param>
		/// <returns>If the step is counted.</returns>
		private bool IsStepCounted(OnboardingStep Step)
		{
			return this.visitedSteps.Contains(Step) || !this.IsStepSkipped(Step);
		}
	}
}
