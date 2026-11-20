using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.StanzaErrors;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The onboarding step where the user picks a username and the account is created at the provider. When the username is
	/// taken, the provider suggests a free one; when it has characters a username can't have, the step suggests one without
	/// them.
	/// </summary>
	/// <remarks>
	/// <see cref="UsernameRules"/> decides what a username may contain. Only the provider can tell if a username is free,
	/// when the account is created.
	/// </remarks>
	public partial class NameEntryOnboardingStepViewModel : BaseOnboardingStepViewModel, IDisposable
	{
		private const int suggestionNumberLimit = 10000;
		private CancellationTokenSource? cooldownCts;
		private bool disposed;

		/// <summary>
		/// The seconds left before the user can try again after an attempt to create the account.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsInCooldown), nameof(LocalizedContinueText))]
		private int cooldownSecondsLeft;

		/// <summary>
		/// The username the user typed.
		/// </summary>
		[ObservableProperty]
		private string? username;

		/// <summary>
		/// If the username can be asked for: it has no characters a username can't have, and the provider hasn't said it is
		/// taken.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CreateAccountCommand))]
		private bool usernameIsValid;

		/// <summary>
		/// A username the user can pick instead: one the provider says is free, or one without the characters a username can't
		/// have. Empty when there is none.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasAlternative), nameof(AlternativeDescription))]
		[NotifyCanExecuteChangedFor(nameof(CreateAccountCommand))]
		private string? alternativeName;

		/// <summary>
		/// If the provider says someone already has the username.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasProblem))]
		private bool isUsernameTaken;

		/// <summary>
		/// If the username has a space, a sign or a control character that a username can't have.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasProblem))]
		private bool isUsernameNotAllowed;

		/// <summary>
		/// Creates the view model of the username step.
		/// </summary>
		public NameEntryOnboardingStepViewModel()
			: base(OnboardingStep.NameEntry)
		{
		}

		/// <inheritdoc/>
		public override string Title => ServiceRef.Localizer[nameof(AppResources.SignUpUsernameTitle)];

		/// <summary>
		/// If the user waits before trying again.
		/// </summary>
		public bool IsInCooldown => this.CooldownSecondsLeft > 0;

		/// <summary>
		/// If the app is connected to the provider.
		/// </summary>
		public bool IsXmppConnected => ServiceRef.XmppService.State == XmppState.Connected;

		/// <summary>
		/// If something is wrong with the username, so the field is marked.
		/// </summary>
		public bool HasProblem => this.IsUsernameTaken || this.IsUsernameNotAllowed;

		/// <summary>
		/// If a username to pick instead is offered.
		/// </summary>
		public bool HasAlternative => !string.IsNullOrEmpty(this.AlternativeName);

		/// <summary>
		/// The spoken name of the button that picks the offered username.
		/// </summary>
		public string AlternativeDescription => ServiceRef.Localizer[nameof(AppResources.SignUpUsernameUse), this.AlternativeName ?? string.Empty];

		/// <summary>
		/// The text of the Continue button, with the seconds left while the user waits.
		/// </summary>
		public string LocalizedContinueText
		{
			get
			{
				if (this.CooldownSecondsLeft > 0)
					return ServiceRef.Localizer[nameof(AppResources.ContinueSecondsFormat), this.CooldownSecondsLeft];

				return ServiceRef.Localizer[nameof(AppResources.Continue)];
			}
		}

		/// <summary>
		/// If the account can be created with the username now.
		/// </summary>
		public bool CanCreateAccount => this.UsernameIsValid &&
			!string.IsNullOrEmpty(this.Username) &&
			string.IsNullOrEmpty(this.AlternativeName) &&
			!this.IsBusy &&
			!this.IsInCooldown;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			ServiceRef.XmppService.ConnectionStateChanged += this.XmppService_ConnectionStateChanged;
			LocalizationManager.Current.PropertyChanged += this.LocalizationManager_PropertyChanged;

			if (!string.IsNullOrEmpty(ServiceRef.TagProfile.Account) && this.CoordinatorViewModel is not null)
			{
				await this.CoordinatorViewModel.GoToStepCommand.ExecuteAsync(OnboardingStep.CreateAccount);
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			ServiceRef.XmppService.ConnectionStateChanged -= this.XmppService_ConnectionStateChanged;
			LocalizationManager.Current.PropertyChanged -= this.LocalizationManager_PropertyChanged;
			this.Dispose();

			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		public override void SetIsBusy(bool IsBusy)
		{
			bool Changed = this.IsBusy != IsBusy;
			base.SetIsBusy(IsBusy);
			if (Changed)
				this.CreateAccountCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Disposes resources used by the NameEntryOnboardingStepViewModel.
		/// </summary>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Disposes resources used by the NameEntryOnboardingStepViewModel.
		/// </summary>
		/// <param name="Disposing">True if called from Dispose; false if called from finalizer.</param>
		protected virtual void Dispose(bool Disposing)
		{
			if (this.disposed)
				return;
			this.disposed = true;

			if (Disposing)
			{
				this.cooldownCts?.Cancel();
				this.cooldownCts?.Dispose();
				this.cooldownCts = null;
			}
		}

		private Task XmppService_ConnectionStateChanged(object? _, XmppState __)
		{
			this.CreateAccountCommand.NotifyCanExecuteChanged();
			return Task.CompletedTask;
		}

		private void LocalizationManager_PropertyChanged(object? Sender, PropertyChangedEventArgs E)
		{
			this.OnPropertyChanged(nameof(this.Title));
			this.OnPropertyChanged(nameof(this.LocalizedContinueText));
			this.OnPropertyChanged(nameof(this.AlternativeDescription));
		}

		partial void OnUsernameChanged(string? value)
		{
			UsernameCheck Check = UsernameRules.Check(value);

			this.IsUsernameTaken = false;
			this.IsUsernameNotAllowed = Check == UsernameCheck.NotAllowed;
			this.UsernameIsValid = Check != UsernameCheck.NotAllowed;
			this.AlternativeName = Check == UsernameCheck.NotAllowed
				? UsernameRules.Suggest(value, Random.Shared.Next(0, suggestionNumberLimit))
				: string.Empty;

			this.CreateAccountCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Picks the offered username.
		/// </summary>
		/// <param name="Name">The username.</param>
		[RelayCommand]
		private void SelectName(string? Name)
		{
			if (string.IsNullOrEmpty(Name))
				return;

			this.Username = Name;
			this.AlternativeName = string.Empty;
		}

		/// <summary>
		/// Creates the account at the provider with the username and a random password, and goes on to set up the ID.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanCreateAccount))]
		private async Task CreateAccountAsync()
		{
			this.SetIsBusy(true);
			try
			{
				string? Account = this.Username;
				if (string.IsNullOrEmpty(Account))
					return;

				string Password = ServiceRef.CryptoService.CreateRandomPassword();

				if (string.IsNullOrWhiteSpace(ServiceRef.TagProfile.Domain))
				{
					await ServiceRef.UiService.DisplayAlert(ServiceRef.Localizer[nameof(AppResources.ErrorTitle)], ServiceRef.Localizer[nameof(AppResources.UnableToConnect)], ServiceRef.Localizer[nameof(AppResources.Ok)]);
					return;
				}

				(string HostName, int PortNumber, bool IsIpAddress) = await ServiceRef.NetworkService.LookupXmppHostnameAndPort(ServiceRef.TagProfile.Domain!);

				async Task OnConnected(XmppClient Client)
				{
					if (ServiceRef.TagProfile.NeedsUpdating())
						await ServiceRef.XmppService.DiscoverServices(Client);

					ServiceRef.TagProfile.SetAccount(Account, Client.PasswordHash, Client.PasswordHashMethod);

					if (this.CoordinatorViewModel is not null)
						await this.CoordinatorViewModel.GoToStepCommand.ExecuteAsync(OnboardingStep.CreateAccount);
				}

				int Attempt = 0;
				bool InternalServerErrorRetried = false;
				while (Attempt < 2)
				{
					Attempt++;
					try
					{
						(bool Succeeded, string? ErrorMessage, string[]? Alternatives) = await ServiceRef.XmppService.TryConnectAndCreateAccount(
							ServiceRef.TagProfile.Domain!,
							IsIpAddress,
							HostName,
							PortNumber,
							Account,
							Password,
							Constants.LanguageCodes.Default,
							ServiceRef.TagProfile.ApiKey ?? string.Empty,
							ServiceRef.TagProfile.ApiSecret ?? string.Empty,
							typeof(App).Assembly,
							OnConnected);

						if (Alternatives is not null && Alternatives.Length > 0)
						{
							// Someone has the username. The provider's own suggestions are free.
							this.UsernameIsValid = false;
							this.IsUsernameNotAllowed = false;
							this.IsUsernameTaken = true;
							this.AlternativeName = Alternatives[Random.Shared.Next(0, Alternatives.Length)];
						}
						else if (!Succeeded && !string.IsNullOrEmpty(ErrorMessage))
						{
							await ServiceRef.UiService.DisplayAlert(
								ServiceRef.Localizer[nameof(AppResources.ErrorTitle)], ErrorMessage,
								ServiceRef.Localizer[nameof(AppResources.Ok)]);
						}

						// Stop after an attempt that succeeded or a failure that has been handled.
						break;
					}
					catch (InternalServerErrorException Ex)
					{
						if (!InternalServerErrorRetried)
						{
							InternalServerErrorRetried = true;
							ServiceRef.LogService.LogWarning("Internal server error during account creation. Retrying once.");
							continue;
						}

						ServiceRef.LogService.LogException(Ex);
						await ServiceRef.UiService.DisplayAlert(
							ServiceRef.Localizer[nameof(AppResources.ErrorTitle)], Ex.Message,
							ServiceRef.Localizer[nameof(AppResources.Ok)]);
						break;
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
						await ServiceRef.UiService.DisplayAlert(
							ServiceRef.Localizer[nameof(AppResources.ErrorTitle)], Ex.Message,
							ServiceRef.Localizer[nameof(AppResources.Ok)]);
						break;
					}
				}
			}
			finally
			{
				await this.StartCooldownAsync();
				this.SetIsBusy(false);
			}
		}

		private async Task StartCooldownAsync(int Seconds = 3)
		{
			this.cooldownCts?.Cancel();
			this.cooldownCts?.Dispose();
			this.cooldownCts = new CancellationTokenSource();

			this.CooldownSecondsLeft = Seconds;
			this.CreateAccountCommand.NotifyCanExecuteChanged();

			try
			{
				while (this.CooldownSecondsLeft > 0)
				{
					await Task.Delay(1000, this.cooldownCts.Token);
					this.CooldownSecondsLeft--;
				}
			}
			catch (TaskCanceledException)
			{
				// The wait was cut short.
			}
			finally
			{
				if (this.CooldownSecondsLeft != 0)
					this.CooldownSecondsLeft = 0;

				this.CreateAccountCommand.NotifyCanExecuteChanged();
			}
		}
	}
}
