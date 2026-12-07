using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The onboarding step that confirms the user's email address with a code sent by email.
	/// </summary>
	public partial class ValidateEmailOnboardingStepViewModel : CodeStepViewModel
	{
		private static readonly Regex emailRegex = new("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

		/// <summary>
		/// Creates the view model of the email address step.
		/// </summary>
		public ValidateEmailOnboardingStepViewModel()
			: base(OnboardingStep.ValidateEmail)
		{
		}

		/// <summary>
		/// If the address looks like an email address.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SendCodeCommand))]
		[NotifyPropertyChangedFor(nameof(LocalizedValidationError), nameof(ShowValidationError))]
		private bool emailIsValid = true;

		/// <summary>
		/// The email address.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SendCodeCommand))]
		[NotifyPropertyChangedFor(nameof(LocalizedValidationError), nameof(ShowValidationError))]
		private string emailText = string.Empty;

		/// <inheritdoc/>
		public override string Title => ServiceRef.Localizer[nameof(AppResources.SignUpEmailTitle)];

		/// <summary>
		/// The text of the button that sends the code, with the time left while a code to the same address has to wait.
		/// </summary>
		public string LocalizedSendCodeText
		{
			get
			{
				if (this.IsSendHeldBack)
					return ServiceRef.Localizer[nameof(AppResources.SignUpSendCodeIn), CodeEntryRules.FormatWait(this.CountDownSeconds)];

				return ServiceRef.Localizer[nameof(AppResources.SignUpSendCode)];
			}
		}

		/// <summary>
		/// What is wrong with the address, or an empty string.
		/// </summary>
		public string LocalizedValidationError => this.ShowValidationError
			? ServiceRef.Localizer[nameof(AppResources.EmailValidationFormat)]
			: string.Empty;

		/// <summary>
		/// If what is wrong with the address is shown.
		/// </summary>
		public bool ShowValidationError => !this.EmailIsValid && this.EmailText.Length > 0;

		/// <summary>
		/// If the code can be sent: the address is valid, the wait between codes is over or the address is not the one the
		/// last code went to, and the code service doesn't refuse codes for this network.
		/// </summary>
		public bool CanSendCode => this.EmailIsValid && !this.IsBusy && this.EmailText.Length > 0 && !this.IsSendHeldBack &&
			!this.IsCodesRefused;

		/// <inheritdoc/>
		public override string ChangeDestinationText => ServiceRef.Localizer[nameof(AppResources.SignUpChangeEmail)];

		/// <inheritdoc/>
		protected override string CurrentDestination => this.EmailText.Trim();

		/// <inheritdoc/>
		protected override string SentToDisplay => this.SentTo;

		/// <inheritdoc/>
		protected override string CodeSentTemplate => ServiceRef.Localizer[nameof(AppResources.SignUpCodeSentEmail)];

		/// <inheritdoc/>
		protected override string SendFailedText => ServiceRef.Localizer[nameof(AppResources.AlertOnboardingEmailCodeNotSentBody)];

		/// <inheritdoc/>
		protected override int CodeWaitSeconds => 30;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (!string.IsNullOrEmpty(ServiceRef.TagProfile.EMail))
				this.EmailText = ServiceRef.TagProfile.EMail;
		}

		/// <inheritdoc/>
		protected override void OnCountDownChanged()
		{
			this.OnPropertyChanged(nameof(this.LocalizedSendCodeText));
			this.SendCodeCommand.NotifyCanExecuteChanged();
		}

		/// <inheritdoc/>
		protected override void OnBusyChanged()
		{
			this.SendCodeCommand.NotifyCanExecuteChanged();
		}

		/// <inheritdoc/>
		protected override void OnLanguageChanged()
		{
			this.OnPropertyChanged(nameof(this.Title));
			this.OnPropertyChanged(nameof(this.LocalizedSendCodeText));
			this.OnPropertyChanged(nameof(this.LocalizedValidationError));
		}

		/// <inheritdoc/>
		protected override async Task<bool> RequestCodeAsync(bool Resend)
		{
			Dictionary<string, object> Request = CreateSendRequest(Resend);
			Request["EMail"] = this.SentTo;

			Dictionary<string, object>? Response = await PostToServiceAsync("SendVerificationMessage.ws", Request);
			return Response is not null && Response.TryGetValue("Status", out object? Status) && Status is bool Sent && Sent;
		}

		/// <inheritdoc/>
		protected override Task<CodeCheckResult> CheckCodeAsync(string Code)
		{
			Dictionary<string, object> Request = new()
			{
				{ "EMail", this.SentTo },
				{ "Code", CodeToNumber(Code) }
			};

			return PostCheckAsync(Request, false);
		}

		/// <inheritdoc/>
		protected override async Task OnCodeAcceptedAsync(CodeCheckResult Result)
		{
			ServiceRef.TagProfile.EMail = this.SentTo;

			// The code is kept as pending, so an application for an ID sent soon after needs no new one. It counts as a
			// confirmation only once an application was sent with it.
			await KycContactStore.SavePendingEMailAsync(this.SentTo, DateTime.UtcNow);

			OnboardingViewModel? Coordinator = this.CoordinatorViewModel;
			if (Coordinator is null)
				return;

			if (Coordinator.HasPendingTransfer)
			{
				AccountMoveOutcome Outcome = await Coordinator.TryFinalizeTransferAsync(true);
				ServiceRef.LogService.LogInformational("Transfer connection attempted after email verification.",
					new KeyValuePair<string, object?>("Outcome", Outcome.ToString()));
				if (Outcome is AccountMoveOutcome.Moved or AccountMoveOutcome.MovedCleanupFailed)
				{
					await Coordinator.GoToStepCommand.ExecuteAsync(OnboardingStep.DefinePassword);
					return;
				}
			}

			await Coordinator.GoToStepCommand.ExecuteAsync(OnboardingStep.NameEntry);
		}

		partial void OnEmailTextChanged(string value)
		{
			this.EmailIsValid = string.IsNullOrWhiteSpace(value) || emailRegex.IsMatch(value);
			this.OnDestinationChanged();
		}

		/// <summary>
		/// Sends a code to the address, and shows the code entry.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSendCode))]
		private async Task SendCodeAsync()
		{
			if (!this.EmailIsValid)
				return;

			this.IsBusy = true;
			try
			{
				if (!ServiceRef.NetworkService.IsOnline)
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertNoConnectionTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertOnboardingNoCodeOfflineBody)]);
					return;
				}

				string Address = this.EmailText.Trim();
				Dictionary<string, object> Request = CreateSendRequest(this.ShouldResendTo());
				Request["EMail"] = Address;

				Dictionary<string, object>? Response = await PostToServiceAsync("SendVerificationMessage.ws", Request);

				if (Response is not null && Response.TryGetValue("Status", out object? Obj) && Obj is bool SendStatus && SendStatus)
				{
					this.SentTo = Address;
					this.ShowCodeEntry();
				}
				else
				{
					await this.ShowSendFailedAsync(null);
				}
			}
			catch (Exception Ex)
			{
				await this.ShowSendFailedAsync(Ex);
			}
			finally
			{
				this.IsBusy = false;
			}
		}
	}
}
