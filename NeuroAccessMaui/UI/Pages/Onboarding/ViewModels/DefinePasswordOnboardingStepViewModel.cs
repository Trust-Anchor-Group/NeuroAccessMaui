using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.UI;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The onboarding step where the user chooses a PIN and repeats it. How strong a PIN with letters is, is shown, but only
	/// hard rules, such as the length, keep the user from saving it.
	/// </summary>
	public partial class DefinePasswordOnboardingStepViewModel : BaseOnboardingStepViewModel
	{
		private bool hasLeftRepeat;

		/// <summary>
		/// Creates the view model of the PIN step.
		/// </summary>
		public DefinePasswordOnboardingStepViewModel() : base(OnboardingStep.DefinePassword) { }

		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			LocalizationManager.Current.PropertyChanged += this.LocalizationManagerEventHandler;
		}

		public override async Task OnDisposeAsync()
		{
			LocalizationManager.Current.PropertyChanged -= this.LocalizationManagerEventHandler;
			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		public override string Title => this.CoordinatorViewModel?.Scenario == OnboardingScenario.ChangePin
			? ServiceRef.Localizer[nameof(AppResources.SignUpNewPinTitle)]
			: ServiceRef.Localizer[nameof(AppResources.SignUpPinTitle)];

		/// <summary>
		/// The hint under the PIN, which says how long it must be.
		/// </summary>
		public string PinHint => ServiceRef.Localizer[nameof(AppResources.ParameterLengthAtLeast), Constants.Security.MinPasswordLength];

		/// <summary>
		/// If how strong the PIN is, is shown: for a PIN with letters, once something is typed.
		/// </summary>
		public bool ShowsStrength => this.IsAlphanumericKeyboardPreferred && !string.IsNullOrEmpty(this.PasswordText1);

		/// <inheritdoc/>
		internal override Task OnActivatedAsync()
		{
			this.OnPropertyChanged(nameof(this.Title));
			return base.OnActivatedAsync();
		}

		private void LocalizationManagerEventHandler(object? sender, PropertyChangedEventArgs e)
		{
			this.OnPropertyChanged(nameof(this.Title));
			this.OnPropertyChanged(nameof(this.PinHint));
			this.OnPropertyChanged(nameof(this.PasswordVisibilityDescription));
			this.OnPropertyChanged(nameof(this.LocalizedValidationError));
			this.UpdateToggleKeyboardText();
			this.UpdateSecurityScore();
			this.UpdateCanContinue();
		}

		/// <summary>
		/// The PIN.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(PasswordsMatch), nameof(IsPassword1NotValid), nameof(IsPassword2NotValid))]
		[NotifyPropertyChangedFor(nameof(LocalizedValidationError), nameof(ShowsStrength))]
		private string? passwordText1;

		/// <summary>
		/// The PIN, repeated.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsPassword2NotValid), nameof(PasswordsMatch))]
		private string? passwordText2;

		/// <summary>
		/// If the PIN is hidden while it is typed.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(PasswordVisibilityPathData), nameof(PasswordVisibilityDescription))]
		private bool isPasswordHidden = true;

		[ObservableProperty]
		private double securityBar1Percentage;

		[ObservableProperty]
		private double securityBar2Percentage;

		[ObservableProperty]
		private double securityBar3Percentage;

		/// <summary>
		/// The colour of how strong the PIN is. <see cref="SecurityText"/> says it in words.
		/// </summary>
		[ObservableProperty]
		private Tint securityTint = Tint.Red;

		[ObservableProperty]
		private string securityText = ServiceRef.Localizer[nameof(AppResources.PasswordWeakSecurity)];

		/// <summary>
		/// The keyboard for the PIN: digits only, or letters too.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsAlphanumericKeyboardPreferred), nameof(ShowsStrength))]
		private Keyboard keyboardType = Keyboard.Numeric;

		public bool IsAlphanumericKeyboardPreferred => this.KeyboardType != Keyboard.Numeric;

		[ObservableProperty]
		private string toggleKeyboardTypeText = ServiceRef.Localizer[nameof(AppResources.SignUpPinUseLetters)];

		partial void OnPasswordText1Changed(string? value)
		{
			this.UpdateSecurityScore();
			this.UpdateCanContinue();
		}

		partial void OnPasswordText2Changed(string? value)
		{
			this.UpdateCanContinue();

			if (this.CanContinue)
				ServiceRef.PlatformSpecific.HideKeyboard();
		}

		private void UpdateSecurityScore()
		{
			double Score = ServiceRef.TagProfile.CalculatePasswordScore(this.PasswordText1);

			const double Low = Constants.Security.MediumSecurityScoreThreshold;
			const double Medium = Constants.Security.HighSecurityPasswordScoreThreshold;
			const double High = Constants.Security.MaxSecurityPasswordScoreThreshold;

			this.SecurityBar1Percentage = (Math.Min(Score, Low) / Low) * 100.0;
			this.SecurityBar2Percentage = Math.Max((Math.Min(Score - Low, Medium - Low) / (Medium - Low) * 100.0), 0);
			this.SecurityBar3Percentage = Math.Max((Math.Min(Score - Medium, High - Medium) / (High - Medium) * 100.0), 0);

			if (Score >= Medium)
			{
				this.SecurityTint = Tint.Teal;
				this.SecurityText = ServiceRef.Localizer[nameof(AppResources.PasswordStrongSecurity)];
			}
			else if (Score >= Low)
			{
				this.SecurityTint = Tint.Orange;
				this.SecurityText = ServiceRef.Localizer[nameof(AppResources.PasswordMediumSecurity)];
			}
			else
			{
				this.SecurityTint = Tint.Red;
				this.SecurityText = ServiceRef.Localizer[nameof(AppResources.PasswordWeakSecurity)];
			}
		}

		[RelayCommand]
		private void TogglePasswordVisibility()
		{
			this.IsPasswordHidden = !this.IsPasswordHidden;
		}

		[RelayCommand]
		private void ValidatePassword()
		{
			this.OnPropertyChanged(nameof(this.PasswordStrength));
			this.OnPropertyChanged(nameof(this.LocalizedValidationError));
			this.OnPropertyChanged(nameof(this.IsPassword1NotValid));
			this.OnPropertyChanged(nameof(this.IsPassword2NotValid));
			this.UpdateCanContinue();
		}

		public Geometry PasswordVisibilityPathData => this.IsPasswordHidden ? Geometries.VisibilityOnPath : Geometries.VisibilityOffPath;

		/// <summary>
		/// The spoken name of the button that shows or hides the PIN.
		/// </summary>
		public string PasswordVisibilityDescription => this.IsPasswordHidden
			? ServiceRef.Localizer[nameof(AppResources.SignUpPinShow)]
			: ServiceRef.Localizer[nameof(AppResources.SignUpPinHide)];

		public PasswordStrength PasswordStrength => ServiceRef.TagProfile.ValidatePasswordStrength(this.PasswordText1);

		/// <summary>
		/// If the repeated PIN is the same as the PIN.
		/// </summary>
		public bool PasswordsMatch => PinEntryRules.Matches(this.PasswordText1, this.PasswordText2);

		/// <summary>
		/// True if first password violates hard rules. Soft warnings do not mark invalid.
		/// </summary>
		public bool IsPassword1NotValid => !string.IsNullOrEmpty(this.PasswordText1) && !this.PasswordIsAcceptable();

		/// <summary>
		/// If the repeated PIN is shown as different from the PIN: once the repeat is as long as the PIN or the user has left
		/// the field, and the PIN itself is fine.
		/// </summary>
		public bool IsPassword2NotValid => !this.IsPassword1NotValid &&
			PinEntryRules.ShowsMismatch(this.PasswordText1, this.PasswordText2, this.hasLeftRepeat);

		/// <summary>
		/// Notes that the user has left the field for the repeated PIN, so a difference is shown even if it is shorter.
		/// </summary>
		[RelayCommand]
		private void LeaveRepeat()
		{
			this.hasLeftRepeat = true;
			this.OnPropertyChanged(nameof(this.IsPassword2NotValid));
		}

		public string LocalizedValidationError => GetLocalizedValidationError(this.PasswordStrength);

		public static string GetLocalizedValidationError(PasswordStrength Strength) => Strength switch
		{
			PasswordStrength.NotEnoughDigitsLettersSigns => ServiceRef.Localizer[nameof(AppResources.PasswordWithNotEnoughDigitsLettersSigns), Constants.Security.MinPasswordSymbolsFromDifferentClasses],
			PasswordStrength.NotEnoughDigitsOrSigns => ServiceRef.Localizer[nameof(AppResources.PasswordWithNotEnoughDigitsOrSigns), Constants.Security.MinPasswordSymbolsFromDifferentClasses],
			PasswordStrength.NotEnoughLettersOrDigits => ServiceRef.Localizer[nameof(AppResources.PasswordWithNotEnoughLettersOrDigits), Constants.Security.MinPasswordSymbolsFromDifferentClasses],
			PasswordStrength.NotEnoughLettersOrSigns => ServiceRef.Localizer[nameof(AppResources.PasswordWithNotEnoughLettersOrSigns), Constants.Security.MinPasswordSymbolsFromDifferentClasses],
			PasswordStrength.TooManyIdenticalSymbols => ServiceRef.Localizer[nameof(AppResources.PasswordWithTooManyIdenticalSymbols), Constants.Security.MaxPasswordIdenticalSymbols],
			PasswordStrength.TooManySequencedSymbols => ServiceRef.Localizer[nameof(AppResources.PasswordWithTooManySequencedSymbols), Constants.Security.MaxPasswordSequencedSymbols],
			PasswordStrength.TooManyRepeatingSymbols => ServiceRef.Localizer[nameof(AppResources.PasswordWithTooManyRepeatingSymbols), Constants.Security.MaxPasswordRepeatingRun],
			PasswordStrength.TooShort => ServiceRef.Localizer[nameof(AppResources.PasswordTooShort), Constants.Security.MinPasswordLength],
			PasswordStrength.ContainsAddress => ServiceRef.Localizer[nameof(AppResources.PasswordContainsAddress)],
			PasswordStrength.ContainsName => ServiceRef.Localizer[nameof(AppResources.PasswordContainsName)],
			PasswordStrength.ContainsPersonalNumber => ServiceRef.Localizer[nameof(AppResources.PasswordContainsPersonalNumber)],
			PasswordStrength.ContainsPhoneNumber => ServiceRef.Localizer[nameof(AppResources.PasswordContainsPhoneNumber)],
			PasswordStrength.ContainsEMail => ServiceRef.Localizer[nameof(AppResources.PasswordContainsEMail)],
			PasswordStrength.Strong => string.Empty,
			_ => string.Empty
		};

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
		private bool canContinue; // Backing for command can-execute

		private void UpdateCanContinue()
		{
			this.CanContinue = this.PasswordIsAcceptable() && this.PasswordsMatch;
		}

		[RelayCommand]
		private void ToggleNumericPassword()
		{
			this.hasLeftRepeat = false;
			this.PasswordText1 = string.Empty;
			this.PasswordText2 = string.Empty;
			this.KeyboardType = this.KeyboardType == Keyboard.Numeric ? Keyboard.Default : Keyboard.Numeric;
			this.UpdateToggleKeyboardText();
			this.UpdateCanContinue();
		}

		private void UpdateToggleKeyboardText()
		{
			if (this.KeyboardType == Keyboard.Default)
				this.ToggleKeyboardTypeText = ServiceRef.Localizer[nameof(AppResources.SignUpPinUseDigits)];
			else
				this.ToggleKeyboardTypeText = ServiceRef.Localizer[nameof(AppResources.SignUpPinUseLetters)];
		}

		/// <summary>
		/// Determines if password passes hard validation rules (acceptable). Soft warnings allowed.
		/// Hard blocking: TooShort, TooManyIdenticalSymbols, TooManySequencedSymbols, Contains* personal data.
		/// </summary>
		private bool PasswordIsAcceptable()
		{
			PasswordStrength Strength = this.PasswordStrength;

			if (string.IsNullOrEmpty(this.PasswordText1))
				return false; // Empty not acceptable

			switch (Strength)
			{
				case PasswordStrength.Strong:
				case PasswordStrength.NotEnoughDigitsLettersSigns:
				case PasswordStrength.NotEnoughDigitsOrSigns:
				case PasswordStrength.NotEnoughLettersOrDigits:
				case PasswordStrength.NotEnoughLettersOrSigns:
					return true; // Soft warnings
				case PasswordStrength.TooShort:
				case PasswordStrength.TooManyIdenticalSymbols:
				case PasswordStrength.TooManySequencedSymbols:
				case PasswordStrength.TooManyRepeatingSymbols:
				case PasswordStrength.ContainsAddress:
				case PasswordStrength.ContainsName:
				case PasswordStrength.ContainsPersonalNumber:
				case PasswordStrength.ContainsPhoneNumber:
				case PasswordStrength.ContainsEMail:
				default:
					return false; // Hard block
			}
		}

		private bool CanExecuteContinue() => this.CanContinue;

		[RelayCommand(CanExecute = nameof(CanExecuteContinue))]
		private async Task Continue()
		{
			if (!this.PasswordIsAcceptable() || !this.PasswordsMatch)
			{
				return; // Should not be invoked when CanExecute false, but guard anyway.
			}

			ServiceRef.PlatformSpecific.HideKeyboard();

			ServiceRef.TagProfile.LocalPassword = this.PasswordText1!;

			// A forgotten-PIN reset is completed only now that the new PIN is set, whatever its value: biometric unlock is turned on
			// and saved with the new PIN, the stored profile is read back, and only then is the lock cleared.
			await ServiceRef.AuthenticationService.CompletePinResetAsync();

			// The warning about a temporary code is shown before moving on, since sign-up may go straight to Home from here.
			if (ServiceRef.TagProfile.TestOtpTimestamp is not null)
			{
				await ServiceRef.AlertService.ShowNoticeAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertOnboardingTestCodeTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertOnboardingTestCodeBody)]);
			}

			if (this.CoordinatorViewModel is not null)
			{
				OnboardingStep? NextStep = this.CoordinatorViewModel.GetNextActiveStep(this.Step);
				if (NextStep.HasValue)
					await this.CoordinatorViewModel.GoToStepCommand.ExecuteAsync(NextStep.Value);
				else
					await this.CoordinatorViewModel.GoToStepCommand.ExecuteAsync(OnboardingStep.Finalize);
			}
		}
	}
}
