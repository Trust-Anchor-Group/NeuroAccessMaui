using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Security.ForgotPin
{
	/// <summary>
	/// View model for the page that helps a user who forgot the app PIN. A strong fingerprint or face check, at that moment,
	/// turns biometric unlock on if it is off and lets the user set a new PIN. Without a strong fingerprint or face on the
	/// phone, the page explains how to add one.
	/// </summary>
	public partial class ForgotPinViewModel : BaseViewModel
	{
		private readonly IAuthenticationService authenticationService;

		/// <summary>
		/// Creates the view model for the page for a forgotten PIN.
		/// </summary>
		/// <param name="AuthenticationService">The service that verifies the user and resets the PIN.</param>
		public ForgotPinViewModel(IAuthenticationService AuthenticationService)
		{
			this.authenticationService = AuthenticationService;
			this.Offer = AuthenticationService.GetPinResetOffer();
		}

		/// <summary>
		/// What the page offers, from the phone's biometrics and the user's choice of unlock method.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CanUseBiometrics))]
		[NotifyPropertyChangedFor(nameof(NeedsBiometricsFirst))]
		[NotifyPropertyChangedFor(nameof(BiometricsTitle))]
		[NotifyPropertyChangedFor(nameof(BiometricsBody))]
		[NotifyPropertyChangedFor(nameof(BiometricsAction))]
		private PinResetOffer offer;

		/// <summary>
		/// If the last strong fingerprint or face check did not succeed, so the PIN has not changed.
		/// </summary>
		[ObservableProperty]
		private bool hasVerifyFailed;

		/// <summary>
		/// If the phone has a strong fingerprint or face that can confirm who the user is.
		/// </summary>
		public bool CanUseBiometrics => this.Offer != PinResetOffer.AddBiometricsFirst;

		/// <summary>
		/// If the user must add a fingerprint or face in the phone's settings first.
		/// </summary>
		public bool NeedsBiometricsFirst => this.Offer == PinResetOffer.AddBiometricsFirst;

		/// <summary>
		/// The title of the card that sets a new PIN with the fingerprint or face. It names Face ID on phones that unlock with
		/// the face.
		/// </summary>
		public string BiometricsTitle
		{
			get
			{
				bool UsesFace = this.authenticationService.UsesFaceBiometrics;

				if (this.Offer == PinResetOffer.ResetWithBiometrics)
				{
					return UsesFace
						? ServiceRef.Localizer[nameof(AppResources.ForgotPinUseFaceIdTitle)]
						: ServiceRef.Localizer[nameof(AppResources.ForgotPinUseTitle)];
				}

				return UsesFace
					? ServiceRef.Localizer[nameof(AppResources.ForgotPinTurnOnFaceIdTitle)]
					: ServiceRef.Localizer[nameof(AppResources.ForgotPinTurnOnTitle)];
			}
		}

		/// <summary>
		/// The text of the card that sets a new PIN with the fingerprint or face.
		/// </summary>
		public string BiometricsBody => this.Offer == PinResetOffer.ResetWithBiometrics
			? ServiceRef.Localizer[nameof(AppResources.ForgotPinUseBody)]
			: ServiceRef.Localizer[nameof(AppResources.ForgotPinTurnOnBody)];

		/// <summary>
		/// The label of the button that starts the fingerprint or face check. It names Face ID on phones that unlock with the
		/// face.
		/// </summary>
		public string BiometricsAction
		{
			get
			{
				if (this.Offer == PinResetOffer.ResetWithBiometrics)
					return ServiceRef.Localizer[nameof(AppResources.ForgotPinUseButton)];

				return this.authenticationService.UsesFaceBiometrics
					? ServiceRef.Localizer[nameof(AppResources.ForgotPinTurnOnFaceIdButton)]
					: ServiceRef.Localizer[nameof(AppResources.ForgotPinTurnOnButton)];
			}
		}

		/// <inheritdoc/>
		/// <remarks>
		/// The page listens for the app coming back only while it is shown.
		/// </remarks>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			App.AppActivated -= this.App_AppActivated;
			App.AppActivated += this.App_AppActivated;

			this.Offer = this.authenticationService.GetPinResetOffer();
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			App.AppActivated -= this.App_AppActivated;
			await base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			App.AppActivated -= this.App_AppActivated;
			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Checks the offer again when the user comes back to the app, for example after adding a fingerprint in the phone's
		/// settings. Runs on the main thread.
		/// </summary>
		/// <param name="Sender">The app.</param>
		/// <param name="Args">Not used.</param>
		private void App_AppActivated(object? Sender, EventArgs Args)
		{
			this.Offer = this.authenticationService.GetPinResetOffer();
		}

		/// <summary>
		/// Asks for a strong fingerprint or face check. When it succeeds, the user is taken to set a new PIN, and biometric
		/// unlock is turned on once the new PIN is saved. Otherwise the page says the PIN has not changed.
		/// </summary>
		[RelayCommand]
		private async Task ResetPinAsync()
		{
			try
			{
				this.HasVerifyFailed = false;

				if (!await this.authenticationService.ResetForgottenPinAsync())
				{
					this.HasVerifyFailed = true;
					this.Offer = this.authenticationService.GetPinResetOffer();

					// The banner's text does not change when it appears, so it is read out here.
					ScreenReader.Announce(ServiceRef.Localizer[nameof(AppResources.ForgotPinNotVerified)]);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}
	}
}
