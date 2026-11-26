using System.ComponentModel;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups.Info;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The onboarding step that offers to unlock the app with the fingerprint or face, with the PIN as the backup. Its words
	/// and picture follow the kind of check the phone has: a fingerprint, Face ID, a face unlock, or one it can't tell.
	/// </summary>
	public partial class BiometricsOnboardingStepViewModel : BaseOnboardingStepViewModel
	{
		private readonly BiometricMethod biometricMethod = ServiceRef.PlatformSpecific.GetBiometricMethod();

		/// <summary>
		/// Creates the view model of the fingerprint or face step.
		/// </summary>
		public BiometricsOnboardingStepViewModel() : base(OnboardingStep.Biometrics) { }

		/// <inheritdoc/>
		public override string Title => this.biometricMethod switch
		{
			BiometricMethod.FaceId => ServiceRef.Localizer[nameof(AppResources.SignUpBioTitleFaceId)],
			BiometricMethod.Face => ServiceRef.Localizer[nameof(AppResources.SignUpBioTitleFace)],
			BiometricMethod.Fingerprint or BiometricMethod.TouchId => ServiceRef.Localizer[nameof(AppResources.SignUpBioTitleFingerprint)],
			_ => ServiceRef.Localizer[nameof(AppResources.SignUpBioTitleAny)]
		};

		/// <summary>
		/// The line under the title: that it is quicker, and that the PIN still works.
		/// </summary>
		public string BodyText => ServiceRef.Localizer[nameof(AppResources.SignUpBioBody)];

		/// <summary>
		/// The text of the button that turns it on, named by the kind of check.
		/// </summary>
		public string TurnOnText => this.biometricMethod switch
		{
			BiometricMethod.FaceId => ServiceRef.Localizer[nameof(AppResources.ForgotPinTurnOnFaceIdButton)],
			BiometricMethod.Face => ServiceRef.Localizer[nameof(AppResources.SignUpBioTurnOnFace)],
			BiometricMethod.Fingerprint or BiometricMethod.TouchId => ServiceRef.Localizer[nameof(AppResources.ForgotPinTurnOnButton)],
			_ => ServiceRef.Localizer[nameof(AppResources.SignUpBioTurnOn)]
		};

		/// <summary>
		/// The picture of how the phone unlocks: a face for Face ID and face unlock, otherwise a fingerprint. Each read gives a
		/// new geometry, as <see cref="KitIcons"/> does.
		/// </summary>
		public Geometry MethodIcon => this.biometricMethod is BiometricMethod.Face or BiometricMethod.FaceId
			? KitIcons.Face
			: KitIcons.Fingerprint;

		/// <summary>
		/// The text of the link that explains the check, such as "What is Face ID?".
		/// </summary>
		public string WhatIsX => ServiceRef.Localizer[nameof(AppResources.WhatIsX), this.MethodName];

		/// <summary>
		/// The name of the kind of check, as it goes in a sentence, so the link matches the title.
		/// </summary>
		private string MethodName => this.biometricMethod switch
		{
			BiometricMethod.TouchId => ServiceRef.Localizer[nameof(AppResources.TouchId)],
			BiometricMethod.FaceId => ServiceRef.Localizer[nameof(AppResources.FaceId)],
			BiometricMethod.Fingerprint => ServiceRef.Localizer[nameof(AppResources.SignUpBioFingerprintName)],
			BiometricMethod.Face => ServiceRef.Localizer[nameof(AppResources.SignUpBioFaceName)],
			_ => ServiceRef.Localizer[nameof(AppResources.BiometricAuthentication)].ToString().ToLower(CultureInfo.CurrentUICulture)
		};

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			LocalizationManager.Current.PropertyChanged += this.LocalizationManager_PropertyChanged;
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			LocalizationManager.Current.PropertyChanged -= this.LocalizationManager_PropertyChanged;
			await base.OnDisposeAsync();
		}

		private void LocalizationManager_PropertyChanged(object? Sender, PropertyChangedEventArgs E)
		{
			this.OnPropertyChanged(nameof(this.Title));
			this.OnPropertyChanged(nameof(this.BodyText));
			this.OnPropertyChanged(nameof(this.TurnOnText));
			this.OnPropertyChanged(nameof(this.WhatIsX));
		}

		/// <summary>
		/// Explains the check the phone has.
		/// </summary>
		[RelayCommand]
		private async Task ShowBiometricsInfo()
		{
			string Message = this.biometricMethod switch
			{
				BiometricMethod.FaceId => ServiceRef.Localizer[nameof(AppResources.FaceIdInfo)],
				BiometricMethod.TouchId => ServiceRef.Localizer[nameof(AppResources.TouchIdInfo)],
				_ => ServiceRef.Localizer[nameof(AppResources.BiometricAuthenticationInfo)]
			};

			ShowInfoPopup Popup = new(this.WhatIsX, Message);
			await ServiceRef.PopupService.PushAsync(Popup);
		}

		/// <summary>
		/// Goes on without turning it on.
		/// </summary>
		[RelayCommand]
		private async Task Later()
		{
			// The unlock method is left as it is. The step is only shown while biometric unlock is off, and after a reset of a
			// forgotten PIN it has just been turned on, which Later must not undo.
			OnboardingViewModel? Coordinator = this.CoordinatorViewModel;
			if (Coordinator is not null)
			{
				Coordinator.MarkStepCompleted(OnboardingStep.Biometrics);
				await Coordinator.GoToStepCommand.ExecuteAsync(OnboardingStep.Finalize);
			}
		}

		/// <summary>
		/// Turns it on, once the user has shown that they can use it, and goes on.
		/// </summary>
		[RelayCommand]
		private async Task Enable()
		{
			ServiceRef.TagProfile.AuthenticationMethod = AuthenticationMethod.Fingerprint;

			// Only keep biometrics on once the user has shown they can use them, so they are not locked out later.
			if (!await ServiceRef.AuthenticationService.AuthenticateUserAsync(AuthenticationPurpose.ChangeAuthenticationMethod, true))
			{
				ServiceRef.TagProfile.AuthenticationMethod = AuthenticationMethod.Password;

				ShowInfoPopup InfoPopup = new(
					ServiceRef.Localizer[nameof(AppResources.OnboardingBiometricsFailedTitle)],
					ServiceRef.Localizer[nameof(AppResources.OnboardingBiometricsFailedDescription)]);
				await ServiceRef.PopupService.PushAsync(InfoPopup);
				return;
			}

			OnboardingViewModel? Coordinator = this.CoordinatorViewModel;
			if (Coordinator is not null)
			{
				Coordinator.MarkStepCompleted(OnboardingStep.Biometrics);
				await Coordinator.GoToStepCommand.ExecuteAsync(OnboardingStep.Finalize);
			}
		}
	}
}
