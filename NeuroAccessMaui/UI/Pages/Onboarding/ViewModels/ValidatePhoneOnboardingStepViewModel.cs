using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.UI.Popups;
using Waher.Content;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The onboarding step that confirms the user's phone number with a code sent by text message. When no provider has been
	/// chosen yet, the verification service chooses one from the number, so this is where the provider becomes known for
	/// most users.
	/// </summary>
	public partial class ValidatePhoneOnboardingStepViewModel : CodeStepViewModel
	{
		private string sentCountry = string.Empty;
		private string sentDialCode = string.Empty;

		/// <summary>
		/// The number as the field last showed it from the profile, or null. It tells a number from the profile apart from one
		/// the user typed.
		/// </summary>
		private string? numberFromProfile;

		/// <summary>
		/// Creates the view model of the phone number step.
		/// </summary>
		public ValidatePhoneOnboardingStepViewModel()
			: base(OnboardingStep.ValidatePhone)
		{
		}

		/// <summary>
		/// The country whose dialling code is put in front of the number.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CountryDescription))]
		[NotifyCanExecuteChangedFor(nameof(SendCodeCommand))]
		private ISO_3166_Country selectedCountry = ISO_3166_1.DefaultCountry;

		/// <summary>
		/// If the number is only digits, and long enough.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SendCodeCommand))]
		[NotifyPropertyChangedFor(nameof(ShowValidationError))]
		private bool numberIsValid = true;

		/// <summary>
		/// If the number is only digits.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(LocalizedValidationError), nameof(ShowValidationError))]
		private bool typeIsValid = true;

		/// <summary>
		/// If the number is long enough.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(LocalizedValidationError), nameof(ShowValidationError))]
		private bool lengthIsValid = true;

		/// <summary>
		/// The number without the country's dialling code. It is checked as it is typed.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SendCodeCommand))]
		[NotifyPropertyChangedFor(nameof(LocalizedValidationError), nameof(ShowValidationError))]
		private string phoneNumber = string.Empty;

		/// <summary>
		/// If the number can't be changed: when the identity is confirmed again, and when a sign-up resumes with an account, the
		/// number already on file is confirmed. With no number on file the user types one.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SelectPhoneCodeCommand))]
		[NotifyPropertyChangedFor(nameof(CanSelectPhoneCode), nameof(CanChangeDestination))]
		private bool isPhoneReadOnly;

		/// <inheritdoc/>
		public override string Title => ServiceRef.Localizer[nameof(AppResources.SignUpPhoneTitle)];

		/// <summary>
		/// The text of the button that sends the code, with the time left while a code to the same number has to wait.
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
		/// What is wrong with the number, or an empty string.
		/// </summary>
		public string LocalizedValidationError
		{
			get
			{
				if (!this.TypeIsValid)
					return ServiceRef.Localizer[nameof(AppResources.PhoneValidationDigits)];
				if (!this.LengthIsValid)
					return ServiceRef.Localizer[nameof(AppResources.PhoneValidationLength)];
				return string.Empty;
			}
		}

		/// <summary>
		/// If what is wrong with the number is shown.
		/// </summary>
		public bool ShowValidationError => !this.NumberIsValid && this.PhoneNumber.Length > 0;

		/// <summary>
		/// If the code can be sent: the number is valid, the wait between codes is over or the number is not the one the last
		/// code went to, and the code service doesn't refuse codes for this network.
		/// </summary>
		public bool CanSendCode => this.NumberIsValid && this.PhoneNumber.Length > 0 && !this.IsSendHeldBack && !this.IsBusy &&
			!this.IsCodesRefused;

		/// <summary>
		/// The line that names the provider the user signs up with, when an invite code or a code from an old phone has
		/// chosen one, or an empty string.
		/// </summary>
		public string ProviderText => OnboardingRules.NamesProvider(this.CoordinatorViewModel?.Scenario, ServiceRef.TagProfile.Domain)
			? ServiceRef.Localizer[nameof(AppResources.SignUpSigningUpWith), ServiceRef.TagProfile.Domain ?? string.Empty]
			: string.Empty;

		/// <summary>
		/// If the line that names the provider is shown.
		/// </summary>
		public bool HasProvider => this.ProviderText.Length > 0;

		/// <summary>
		/// If another country can be chosen.
		/// </summary>
		public bool CanSelectPhoneCode => !this.IsPhoneReadOnly;

		/// <summary>
		/// The spoken name of the button that chooses the country, which says the dialling code in use.
		/// </summary>
		public string CountryDescription => ServiceRef.Localizer[nameof(AppResources.SignUpCountryCode), this.SelectedCountry.DialCode];

		/// <inheritdoc/>
		public override string ChangeDestinationText => ServiceRef.Localizer[nameof(AppResources.SignUpChangeNumber)];

		/// <inheritdoc/>
		public override bool CanChangeDestination => !this.IsPhoneReadOnly;

		/// <inheritdoc/>
		protected override string CurrentDestination => this.GetFullPhoneNumber();

		/// <inheritdoc/>
		protected override string SentToDisplay => SignUpText.GroupPhoneNumber(this.SentTo, this.sentDialCode);

		/// <inheritdoc/>
		protected override string CodeSentTemplate => ServiceRef.Localizer[nameof(AppResources.SignUpCodeSentPhone)];

		/// <inheritdoc/>
		protected override string SendFailedText => ServiceRef.Localizer[nameof(AppResources.AlertOnboardingPhoneCodeNotSentBody)];

		/// <inheritdoc/>
#if DEBUG
		protected override int CodeWaitSeconds => 10;
#else
		protected override int CodeWaitSeconds => 300;
#endif

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			string? ExistingNumber = ServiceRef.TagProfile.PhoneNumber;
			if (!string.IsNullOrEmpty(ExistingNumber))
			{
				this.ApplyStoredPhoneNumber(ExistingNumber);
				return;
			}

			try
			{
				ContentResponse Result = await InternetContent.PostAsync(
					new Uri("https://" + Constants.Domains.IdDomain + "/ID/CountryCode.ws"),
					string.Empty,
					null,
					App.ValidateCertificateCallback,
					new KeyValuePair<string, string>("Accept", "application/json"));
				Result.AssertOk();

				if ((Result.Decoded is Dictionary<string, object> Response) &&
					Response.TryGetValue("CountryCode", out object? CcObj) &&
					CcObj is string CountryCodeStr &&
					ISO_3166_1.TryGetCountryByCode(CountryCodeStr, out ISO_3166_Country? Country))
				{
					this.SelectedCountry = Country;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		internal override Task OnActivatedAsync()
		{
			// The number on file is confirmed, not changed, when the identity is confirmed again or a sign-up resumes with an
			// account. With no number on file, as after an account was moved from an old phone, the user types one.
			OnboardingViewModel? Coordinator = this.CoordinatorViewModel;
			if (Coordinator is not null)
			{
				bool HasAccount = !string.IsNullOrEmpty(ServiceRef.TagProfile.Account);
				this.IsPhoneReadOnly = OnboardingRules.KeepsStoredPhoneNumber(Coordinator.Scenario, HasAccount,
					ServiceRef.TagProfile.PhoneNumber);
			}

			// A number shown from the profile that the profile has since forgotten, as when a moved account replaced the sign-up
			// that confirmed it, is not offered again. A number the user typed stays.
			if (string.IsNullOrEmpty(ServiceRef.TagProfile.PhoneNumber) && this.numberFromProfile is not null &&
				string.Equals(this.PhoneNumber, this.numberFromProfile, StringComparison.Ordinal))
			{
				this.numberFromProfile = null;
				this.PhoneNumber = string.Empty;
			}

			if (string.IsNullOrEmpty(this.PhoneNumber) && !string.IsNullOrEmpty(ServiceRef.TagProfile.PhoneNumber))
				this.ApplyStoredPhoneNumber(ServiceRef.TagProfile.PhoneNumber);

			this.OnPropertyChanged(nameof(this.ProviderText));
			this.OnPropertyChanged(nameof(this.HasProvider));

			return base.OnActivatedAsync();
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
			this.OnPropertyChanged(nameof(this.CountryDescription));
			this.OnPropertyChanged(nameof(this.ProviderText));
		}

		/// <inheritdoc/>
		protected override async Task<bool> RequestCodeAsync(bool Resend)
		{
			Dictionary<string, object> Request = CreateSendRequest(Resend);
			Request["Nr"] = this.SentTo;

			Dictionary<string, object>? Response = await PostToServiceAsync("SendVerificationMessage.ws", Request);
			return Response is not null && Response.TryGetValue("Status", out object? Status) && Status is bool Sent && Sent;
		}

		/// <inheritdoc/>
		protected override Task<CodeCheckResult> CheckCodeAsync(string Code)
		{
			Dictionary<string, object> Request = new()
			{
				{ "Nr", this.SentTo },
				{ "Code", CodeToNumber(Code) },
				{ "Test", IsTestPurpose() }
			};

			return PostCheckAsync(Request, true);
		}

		/// <inheritdoc/>
		protected override async Task OnCodeAcceptedAsync(CodeCheckResult Result)
		{
			PurposeUse Purpose = ServiceRef.TagProfile.Purpose;

			ServiceRef.TagProfile.SetPhone(this.sentCountry, this.SentTo);
			ServiceRef.TagProfile.SetPurpose(IsTestPurpose(), Purpose);
			ServiceRef.TagProfile.TestOtpTimestamp = Result.IsTemporary ? DateTime.Now : null;

			// The code is kept as pending, so an application for an ID sent soon after needs no new one. It counts as a
			// confirmation only once an application was sent with it.
			await KycContactStore.SavePendingPhoneAsync(this.SentTo, DateTime.UtcNow);

			// Without an invitation, the verification service chooses the provider from the number.
			if (string.IsNullOrEmpty(ServiceRef.TagProfile.Domain))
			{
				bool DefaultConnectivity;
				try
				{
					(string HostName, int PortNumber, bool _) = await ServiceRef.NetworkService.LookupXmppHostnameAndPort(Result.Domain);
					DefaultConnectivity = HostName == Result.Domain && PortNumber == Waher.Networking.XMPP.XmppCredentials.DefaultPort;
				}
				catch (Exception)
				{
					DefaultConnectivity = false;
				}

				ServiceRef.TagProfile.SetDomain(Result.Domain, DefaultConnectivity, Result.Key, Result.Secret);
			}

			if (this.CoordinatorViewModel is not null)
			{
				OnboardingStep? NextStep = this.CoordinatorViewModel.GetNextActiveStep(this.Step);
				await this.CoordinatorViewModel.GoToStepCommand.ExecuteAsync(NextStep ?? OnboardingStep.Finalize);
			}
		}

		partial void OnPhoneNumberChanged(string value)
		{
			if (this.IsPhoneReadOnly)
			{
				// The number on file is kept when it can't be changed.
				if (!string.IsNullOrEmpty(ServiceRef.TagProfile.PhoneNumber))
					this.ApplyStoredPhoneNumber(ServiceRef.TagProfile.PhoneNumber);
				return;
			}

			bool TypeValid = value.All(char.IsDigit);
			bool LengthValid = value.Length >= 4;
			this.TypeIsValid = TypeValid;
			this.LengthIsValid = LengthValid;
			this.NumberIsValid = TypeValid && LengthValid;
			this.OnDestinationChanged();
		}

		partial void OnSelectedCountryChanged(ISO_3166_Country value)
		{
			this.OnDestinationChanged();
		}

		/// <summary>
		/// Lets the user choose another country.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSelectPhoneCode))]
		private async Task SelectPhoneCodeAsync()
		{
			SelectPhoneCodePopup Popup = new();
			await ServiceRef.PopupService.PushAsync(Popup);
			ISO_3166_Country? Result = await Popup.Result;
			if (Result is not null)
				this.SelectedCountry = Result;
		}

		/// <summary>
		/// Sends a code to the number, and shows the code entry.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSendCode))]
		private async Task SendCodeAsync()
		{
			if (!this.NumberIsValid)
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

				string FullPhoneNumber = this.GetFullPhoneNumber();
				Dictionary<string, object> Request = CreateSendRequest(this.ShouldResendTo());
				Request["Nr"] = FullPhoneNumber;

				Dictionary<string, object>? Response = await PostToServiceAsync("SendVerificationMessage.ws", Request);

				if (Response is not null &&
					Response.TryGetValue("Status", out object? Obj) && Obj is bool SendStatus && SendStatus &&
					Response.TryGetValue("IsTemporary", out Obj) && Obj is bool SendIsTemporary)
				{
					// A number confirmed with a real code can't be swapped for a test number.
					if (!string.IsNullOrEmpty(ServiceRef.TagProfile.PhoneNumber) && ServiceRef.TagProfile.TestOtpTimestamp is null && SendIsTemporary)
					{
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertOnboardingTestNumberTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertOnboardingTestNumberBody)]);
					}
					else
					{
						this.SentTo = FullPhoneNumber;
						this.sentCountry = this.SelectedCountry.Alpha2;
						this.sentDialCode = this.SelectedCountry.DialCode;
						this.ShowCodeEntry();
					}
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

		/// <summary>
		/// Gets the number in international form. A leading zero is dropped for Swedish numbers.
		/// </summary>
		/// <returns>The number, with a plus and the country's dialling code.</returns>
		private string GetFullPhoneNumber()
		{
			string Number = this.SelectedCountry.DialCode == "46" ? this.PhoneNumber.TrimStart('0') : this.PhoneNumber;
			return "+" + this.SelectedCountry.DialCode + Number;
		}

		/// <summary>
		/// Gets if the profile is for teaching or trying things out, so the service marks the number as a test.
		/// </summary>
		/// <returns>If the purpose is a test.</returns>
		private static bool IsTestPurpose()
		{
			return CodeRequests.IsTestPurpose();
		}

		private void ApplyStoredPhoneNumber(string StoredNumber)
		{
			string Trimmed = StoredNumber.Trim();
			ISO_3166_Country? ResolvedCountry = null;

			if (ISO_3166_1.TryGetCountryByCode(ServiceRef.TagProfile.SelectedCountry, out ISO_3166_Country? CountryFromProfile))
				ResolvedCountry = CountryFromProfile;
			else if (ISO_3166_1.TryGetCountryByPhone(Trimmed, out ISO_3166_Country? CountryFromNumber))
				ResolvedCountry = CountryFromNumber;

			if (ResolvedCountry is null)
			{
				this.PhoneNumber = Trimmed.TrimStart('+');
				this.numberFromProfile = this.PhoneNumber;
				return;
			}

			this.SelectedCountry = ResolvedCountry;
			string Digits = Trimmed;
			if (Digits.StartsWith("+", StringComparison.Ordinal))
				Digits = Digits[1..];

			if (Digits.StartsWith(ResolvedCountry.DialCode, StringComparison.Ordinal))
				Digits = Digits[ResolvedCountry.DialCode.Length..];

			this.PhoneNumber = Digits;
			this.numberFromProfile = this.PhoneNumber;
		}
	}
}
