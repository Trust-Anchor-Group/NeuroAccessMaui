using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Xmpp;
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
	/// when the account is created. After too many failed attempts from this network, the provider refuses for a while, or
	/// until support lifts a block; the step then says so in its own words, and holds back Continue until the pause is over
	/// or the phone changes network.
	/// </remarks>
	public partial class NameEntryOnboardingStepViewModel : BaseOnboardingStepViewModel, IDisposable
	{
		private const int suggestionNumberLimit = 10000;
		private CancellationTokenSource? cooldownCts;
		private CancellationTokenSource? refusalWait;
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
		/// What the provider said no to, when it paused or blocked signing up from this network, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsSignUpPaused), nameof(IsSignUpBlocked), nameof(SignUpRefusalText))]
		[NotifyCanExecuteChangedFor(nameof(CreateAccountCommand))]
		private ServerRefusal? signUpRefusal;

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
		/// If the provider paused signing up from this network for a while.
		/// </summary>
		public bool IsSignUpPaused => this.SignUpRefusal?.Kind == ServerRefusalKind.Paused;

		/// <summary>
		/// If the provider blocked signing up from this network until support lifts the block.
		/// </summary>
		public bool IsSignUpBlocked => this.SignUpRefusal?.Kind == ServerRefusalKind.Blocked;

		/// <summary>
		/// What the step says while the provider refuses, such as "Too many failed attempts from this network. You can sign up
		/// again tomorrow.", or an empty string.
		/// </summary>
		public string SignUpRefusalText => this.SignUpRefusal is null ? string.Empty : ServerRefusalTexts.SignUpText(this.SignUpRefusal);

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
			!this.IsInCooldown &&
			this.SignUpRefusal is null;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			ServiceRef.XmppService.ConnectionStateChanged += this.XmppService_ConnectionStateChanged;
			ServiceRef.NetworkService.ConnectivityChanged += this.NetworkService_ConnectivityChanged;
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
			ServiceRef.NetworkService.ConnectivityChanged -= this.NetworkService_ConnectivityChanged;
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
				this.StopRefusalWait();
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
			this.OnPropertyChanged(nameof(this.SignUpRefusalText));
		}

		private void NetworkService_ConnectivityChanged(object? Sender, ConnectivityChangedEventArgs E)
		{
			// A new network may have a new address, which the provider hasn't paused or blocked.
			MainThread.BeginInvokeOnMainThread(() =>
			{
				if (this.SignUpRefusal is null)
					return;

				this.StopRefusalWait();
				this.SignUpRefusal = null;
			});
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

						ServerRefusal? Refusal = ServiceRef.XmppService.LatestSignUpRefusal;

						if (!Succeeded && Refusal is not null)
						{
							// The provider paused or blocked this network. The step says so; no message pops up.
							this.ShowSignUpRefusal(Refusal);
						}
						else if (Alternatives is not null && Alternatives.Length > 0)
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

		/// <summary>
		/// Opens a mail to support, with the details of the refusal.
		/// </summary>
		/// <returns>A task that completes when the mail app has opened.</returns>
		[RelayCommand]
		private Task EmailSupportAsync()
		{
			return this.SignUpRefusal is null ? Task.CompletedTask : ServerRefusalTexts.EmailSupportAsync(this.SignUpRefusal);
		}

		/// <summary>
		/// Copies the details of the refusal for support.
		/// </summary>
		/// <returns>A task that completes when the details are copied.</returns>
		[RelayCommand]
		private Task CopyDetailsAsync()
		{
			return this.SignUpRefusal is null ? Task.CompletedTask : ServerRefusalTexts.CopyDetailsAsync(this.SignUpRefusal);
		}

		/// <summary>
		/// Shows that the provider refuses to create accounts from this network, until the pause is over, a while has passed,
		/// or the phone changes network. Attempts during a pause or a block don't count as failed, so trying again then is
		/// safe.
		/// </summary>
		/// <param name="Refusal">What the provider said no to.</param>
		private void ShowSignUpRefusal(ServerRefusal Refusal)
		{
			this.StopRefusalWait();
			this.SignUpRefusal = Refusal;

			DateTime Next = Refusal.NextAttemptUtc ?? DateTime.UtcNow + ServerRefusal.BlockedRetryInterval;
			TimeSpan Wait = Next - DateTime.UtcNow;
			if (Wait < TimeSpan.Zero)
				Wait = TimeSpan.Zero;

			CancellationTokenSource Cancel = new();
			this.refusalWait = Cancel;
			_ = this.EndRefusalAfterAsync(Wait, Cancel.Token);
		}

		/// <summary>
		/// Lets the user try again after a wait, unless the wait is cut short.
		/// </summary>
		/// <param name="Wait">How long to wait.</param>
		/// <param name="Cancel">Cuts the wait short.</param>
		/// <returns>A task that completes when the wait is over.</returns>
		private async Task EndRefusalAfterAsync(TimeSpan Wait, CancellationToken Cancel)
		{
			try
			{
				await Task.Delay(Wait, Cancel);
				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (!Cancel.IsCancellationRequested)
						this.SignUpRefusal = null;
				});
			}
			catch (TaskCanceledException)
			{
				// The step closed, the phone changed network, or a new refusal came.
			}
		}

		/// <summary>
		/// Stops waiting for the end of a refusal.
		/// </summary>
		private void StopRefusalWait()
		{
			this.refusalWait?.Cancel();
			this.refusalWait?.Dispose();
			this.refusalWait = null;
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
