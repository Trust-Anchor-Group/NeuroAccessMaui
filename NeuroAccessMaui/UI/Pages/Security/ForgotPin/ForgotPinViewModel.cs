using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Security.ForgotPin
{
	/// <summary>
	/// View model for the page that helps a user who forgot the app PIN. A strong fingerprint or face check, at that moment,
	/// turns biometric unlock on if it is off and lets the user set a new PIN. With biometric unlock on, the fingerprints and
	/// faces on the phone must be the ones the PIN last bound; otherwise the page says why they cannot be used. Without a
	/// strong fingerprint or face on the phone, it explains how to add one.
	/// </summary>
	public partial class ForgotPinViewModel : BaseViewModel
	{
		private readonly IAuthenticationService authenticationService;

		/// <summary>
		/// Creates the view model for the page for a forgotten PIN. What the page offers is read when it appears.
		/// </summary>
		/// <param name="AuthenticationService">The service that verifies the user and resets the PIN.</param>
		public ForgotPinViewModel(IAuthenticationService AuthenticationService)
		{
			this.authenticationService = AuthenticationService;
		}

		/// <summary>
		/// What the page offers, from the phone's biometrics, their binding and the user's choice of unlock method, or null until
		/// it has been read.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CanUseBiometrics))]
		[NotifyPropertyChangedFor(nameof(NeedsBiometricsFirst))]
		[NotifyPropertyChangedFor(nameof(HasBiometricsChanged))]
		[NotifyPropertyChangedFor(nameof(NeedsPinFirst))]
		[NotifyPropertyChangedFor(nameof(BiometricsTitle))]
		[NotifyPropertyChangedFor(nameof(BiometricsBody))]
		[NotifyPropertyChangedFor(nameof(BiometricsAction))]
		[NotifyPropertyChangedFor(nameof(BiometricsIcon))]
		private PinResetOffer? offer;

		/// <summary>
		/// If the last strong fingerprint or face check did not succeed, so the PIN has not changed.
		/// </summary>
		[ObservableProperty]
		private bool hasVerifyFailed;

		/// <summary>
		/// If the phone has a strong fingerprint or face that can confirm who the user is and set a new PIN.
		/// </summary>
		public bool CanUseBiometrics => this.Offer is PinResetOffer.ResetWithBiometrics or PinResetOffer.TurnOnBiometricsAndReset;

		/// <summary>
		/// If the user must add a fingerprint or face in the phone's settings first.
		/// </summary>
		public bool NeedsBiometricsFirst => this.Offer == PinResetOffer.AddBiometricsFirst;

		/// <summary>
		/// If the fingerprints or faces on the phone have changed since the PIN last bound them, so they cannot set a new PIN.
		/// </summary>
		public bool HasBiometricsChanged => this.Offer == PinResetOffer.BiometricsChanged;

		/// <summary>
		/// If the fingerprints and faces on the phone can set a new PIN only after the app has been unlocked with the PIN once.
		/// </summary>
		public bool NeedsPinFirst => this.Offer == PinResetOffer.UnlockWithPinFirst;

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
		/// The picture on the card that sets a new PIN: a face on phones that unlock with the face, such as with Face ID, and a
		/// fingerprint otherwise.
		/// </summary>
		/// <remarks>
		/// Each read gives a new geometry, as <see cref="KitIcons"/> does, so no page keeps another alive through it.
		/// </remarks>
		public Geometry BiometricsIcon => this.authenticationService.UsesFaceBiometrics ? KitIcons.Face : KitIcons.Fingerprint;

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

			await this.RefreshOfferAsync();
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
			_ = this.RefreshOfferAsync();
		}

		/// <summary>
		/// Reads what the page offers now. It never throws: an error is logged and the offer is left as it was.
		/// </summary>
		/// <returns>A task that completes when the offer is read.</returns>
		private async Task RefreshOfferAsync()
		{
			try
			{
				PinResetOffer Current = await this.authenticationService.GetPinResetOfferAsync();
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.Offer = Current;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Asks for a strong fingerprint or face check. When it succeeds, the user is taken to set a new PIN, and biometric
		/// unlock is turned on once the new PIN is saved. Otherwise the page says the PIN has not changed, and what it offers
		/// now.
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
					await this.RefreshOfferAsync();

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
