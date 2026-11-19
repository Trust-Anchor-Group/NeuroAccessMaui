using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UI.Pages.Security.ForgotPin;
using Waher.Content;
using Waher.Script.Constants;

namespace NeuroAccessMaui.UI.Popups.Password
{
	/// <summary>
	/// View model for the sheet that asks for the app PIN, to unlock or to confirm a signature. It checks the PIN through
	/// <see cref="IAuthenticationService"/>, shows what more wrong PINs lead to, can offer the fingerprint or face instead, and
	/// links to the page for a forgotten PIN.
	/// </summary>
	public partial class CheckPasswordViewModel : ReturningPopupViewModel<string>
	{
		private static readonly PathGeometryConverter iconConverter = new();
		private static readonly Geometry showPinIcon = ParseIcon("M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z M12 9a3 3 0 1 1 0 6a3 3 0 1 1 0-6z");
		private static readonly Geometry hidePinIcon = ParseIcon("M3 3l18 18 M10.6 5.1A10.4 10.4 0 0 1 12 5c6.5 0 10 7 10 7a17.6 17.6 0 0 1-3.2 4.2 M6.6 6.6C3.9 8.4 2 12 2 12s3.5 7 10 7a9.6 9.6 0 0 0 5.4-1.6 M9.9 9.9a3 3 0 0 0 4.2 4.2");
		private static readonly Geometry unlockIcon = ParseIcon("M7 11h10a2 2 0 0 1 2 2v6a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2v-6a2 2 0 0 1 2-2z M8 11V7a4 4 0 0 1 8 0v4");
		private static readonly Geometry signIcon = ParseIcon("M4 20h4L19 9l-4-4L4 16v4z");

		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly AuthenticationPromptKind promptKind;

		/// <summary>
		/// Creates the view model for the PIN sheet.
		/// </summary>
		/// <param name="Purpose">Why the user is asked. It decides the texts.</param>
		/// <param name="OffersBiometrics">If the sheet offers the fingerprint or face instead. Never set it when the caller needs
		/// the PIN itself.</param>
		public CheckPasswordViewModel(AuthenticationPurpose Purpose, bool OffersBiometrics = false)
		{
			this.PurposeInfo = Purpose;
			this.OffersBiometrics = OffersBiometrics;
			this.promptKind = UnlockPolicy.GetPromptKind(Purpose);
			this.IsPasswordHidden = true;
		}

		/// <summary>
		/// Password text entry
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(EnterPasswordCommand))]
		private string passwordText = string.Empty;

		/// <summary>
		/// If password is hidden
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(PasswordVisibilityPathData))]
		[NotifyPropertyChangedFor(nameof(PasswordVisibilityDescription))]
		private bool isPasswordHidden;

		/// <summary>
		/// The message shown below the PIN after a wrong PIN, or null when there is none.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasError))]
		private string? errorText;

		/// <summary>
		/// If a message is shown below the PIN.
		/// </summary>
		public bool HasError => !string.IsNullOrEmpty(this.ErrorText);

		/// <summary>
		/// The path data for the password visibility icon
		/// </summary>
		public Geometry PasswordVisibilityPathData => this.IsPasswordHidden ? showPinIcon : hidePinIcon;

		/// <summary>
		/// The spoken name of the button that shows or hides the PIN.
		/// </summary>
		public string PasswordVisibilityDescription => this.IsPasswordHidden
			? ServiceRef.Localizer[nameof(AppResources.UnlockShowPin)]
			: ServiceRef.Localizer[nameof(AppResources.UnlockHidePin)];

		/// <summary>
		/// If password can be entered
		/// </summary>
		public bool CanEnterPassword => !string.IsNullOrEmpty(this.PasswordText);

		/// <summary>
		/// The purpose of the authentication request.
		/// </summary>
		public AuthenticationPurpose PurposeInfo { get; }

		/// <summary>
		/// If the sheet offers the fingerprint or face instead of the PIN.
		/// </summary>
		public bool OffersBiometrics { get; }

		/// <summary>
		/// The label of the button that uses the fingerprint or face instead: it names Face ID on phones that unlock with the
		/// face.
		/// </summary>
		public string BiometricsActionText => this.authenticationService.UsesFaceBiometrics
			? ServiceRef.Localizer[nameof(AppResources.UnlockUseFaceId)]
			: ServiceRef.Localizer[nameof(AppResources.UnlockUseBiometrics)];

		/// <summary>
		/// If the sheet links to the page for a forgotten PIN.
		/// </summary>
		public bool OffersForgotPin => this.authenticationService.OffersForgotPin;

		/// <summary>
		/// The icon in the tile next to the title: a lock, or a pen when signing.
		/// </summary>
		public Geometry TitleIcon => this.promptKind == AuthenticationPromptKind.Sign ? signIcon : unlockIcon;

		/// <summary>
		/// The sheet's title.
		/// </summary>
		public string Title => this.promptKind == AuthenticationPromptKind.Sign
			? ServiceRef.Localizer[nameof(AppResources.UnlockSignTitle)]
			: ServiceRef.Localizer[nameof(AppResources.UnlockPinTitle)];

		/// <summary>
		/// The text below the title, or null when there is none.
		/// </summary>
		public string? Body => this.promptKind == AuthenticationPromptKind.Sign
			? ServiceRef.Localizer[nameof(AppResources.UnlockSignPinBody)].Value
			: null;

		/// <summary>
		/// If there is a text below the title.
		/// </summary>
		public bool HasBody => this.Body is not null;

		/// <summary>
		/// The label of the main button: Sign when signing, otherwise Unlock.
		/// </summary>
		public string EnterText => this.promptKind == AuthenticationPromptKind.Sign
			? ServiceRef.Localizer[nameof(AppResources.Sign)]
			: ServiceRef.Localizer[nameof(AppResources.UnlockButton)];

		/// <summary>
		/// Checks the PIN. A correct PIN closes the sheet. A wrong one is cleared, and the sheet says what more wrong PINs lead
		/// to; when it locked the app, the sheet closes and the user is told when they can try again. An error is logged and
		/// shown, and the sheet stays open without a result. The PIN is never logged or shown in a message.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanEnterPassword))]
		private async Task EnterPasswordAsync()
		{
			if (string.IsNullOrEmpty(this.PasswordText))
				return;

			string Password = this.PasswordText;

			// Cleared first, so the message is read out again even when it has the same words as the last one.
			this.ErrorText = null;

			try
			{
				if (await this.authenticationService.CheckPasswordAndUnblockUserAsync(Password))
				{
					this.PasswordText = string.Empty;
					this.TrySetResult(Password);
					await ServiceRef.PopupService.PopAsync();
					return;
				}

				this.PasswordText = string.Empty;

				PinAttemptOutlook Outlook = await this.authenticationService.GetPinAttemptOutlookAsync();
				if (Outlook.IsLocked)
				{
					// The authentication service tells the user when they can try again, once the sheet has closed.
					await ServiceRef.PopupService.PopAsync();
					return;
				}

				this.ErrorText = GetWrongPinText(Outlook);
			}
			catch (Exception Ex)
			{
				this.PasswordText = string.Empty;
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Gets the message shown after a wrong PIN: how many more the app accepts now, and when the lock that follows ends or
		/// that it is for good.
		/// </summary>
		/// <param name="Outlook">What more wrong PINs lead to.</param>
		/// <returns>The message.</returns>
		private static string GetWrongPinText(PinAttemptOutlook Outlook)
		{
			if (Outlook.TriesLeft <= 0)
				return ServiceRef.Localizer[nameof(AppResources.UnlockWrongPin)];

			bool IsLastTry = Outlook.TriesLeft == 1;

			if (Outlook.LockEnd is null)
			{
				return IsLastTry
					? ServiceRef.Localizer[nameof(AppResources.UnlockWrongPinLastTryForGood)]
					: ServiceRef.Localizer[nameof(AppResources.UnlockWrongPinTriesForGood), Outlook.TriesLeft];
			}

			string LockEnd = FormatLockEnd(Outlook.LockEnd.Value);

			return IsLastTry
				? ServiceRef.Localizer[nameof(AppResources.UnlockWrongPinLastTryUntil), LockEnd]
				: ServiceRef.Localizer[nameof(AppResources.UnlockWrongPinTriesUntil), Outlook.TriesLeft, LockEnd];
		}

		/// <summary>
		/// Formats when a lock ends: the time of day when it ends today, otherwise the date and time.
		/// </summary>
		/// <param name="LockEndUtc">When the lock ends, in UTC.</param>
		/// <returns>The formatted local time.</returns>
		private static string FormatLockEnd(DateTime LockEndUtc)
		{
			DateTime Local = LockEndUtc.ToLocalTime();
			string Format = Local.Date == DateTime.Today ? "t" : "g";

			return Local.ToString(Format, CultureInfo.CurrentCulture);
		}

		/// <summary>
		/// Asks for the fingerprint or face instead of the PIN, and closes the sheet when the check succeeds.
		/// </summary>
		[RelayCommand]
		private async Task UseBiometricsAsync()
		{
			// The caller needs the PIN itself when biometrics is not offered, so a biometric check must never close the sheet.
			if (!this.OffersBiometrics)
				return;

			try
			{
				if (await this.authenticationService.AuthenticateWithBiometricsAsync(this.PurposeInfo))
				{
					this.ErrorText = null;
					this.TrySetResult(string.Empty);
					await ServiceRef.PopupService.PopAsync();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Closes the sheet, which cancels what the user was doing, and opens the page for a forgotten PIN.
		/// </summary>
		[RelayCommand]
		private async Task ForgotPinAsync()
		{
			try
			{
				await ServiceRef.PopupService.PopAsync();
				await ServiceRef.NavigationService.GoToAsync(nameof(ForgotPinPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Cancels PIN entry: the caller gets no PIN, what was typed is cleared, and the sheet closes.
		/// </summary>
		[RelayCommand]
		private async Task CancelAsync()
		{
			try
			{
				this.PasswordText = string.Empty;
				this.TrySetResult(null);
				await ServiceRef.PopupService.PopAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows or hides the PIN.
		/// </summary>
		[RelayCommand]
		private void TogglePasswordVisibility()
		{
			this.IsPasswordHidden = !this.IsPasswordHidden;
		}

		/// <inheritdoc/>
		/// <remarks>
		/// A sheet that disappears without a result refuses, so the prompt that waits for it never waits for good.
		/// </remarks>
		public override Task OnDisappearingAsync()
		{
			this.TrySetResult(null);
			return base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		/// <remarks>
		/// A sheet that is removed without a result refuses, so the prompt that waits for it never waits for good.
		/// </remarks>
		public override Task OnDisposeAsync()
		{
			this.TrySetResult(null);
			return base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		protected override Task OnPopAsync()
		{
			try
			{
				this.TrySetResult(null);
			}
			catch (Exception)
			{
				// ignored
			}

			return base.OnPopAsync();
		}

		/// <summary>
		/// Parses an icon drawn on a 24 by 24 grid.
		/// </summary>
		/// <param name="Data">The path data, in SVG path syntax.</param>
		/// <returns>The geometry.</returns>
		private static Geometry ParseIcon(string Data)
		{
			return (Geometry)iconConverter.ConvertFromInvariantString(Data)!;
		}
	}

	// TODO: remove or implement this
	/* Recover password
	 	try
	   {
	   	string AcceptLanguage = App.SelectedLanguage.TwoLetterISOLanguageName;

	   	if (AcceptLanguage != "en")
	   		AcceptLanguage += ";q=1,en;q=0.9";

	   	byte[] nonceData = new byte[32];

	   	using (RandomNumberGenerator Rnd = RandomNumberGenerator.Create())
	   	{
	   		Rnd.GetBytes(nonceData);
	   	}
	   	string nonce = Guid.NewGuid().ToString("n");
	   	string host = ServiceRef.TagProfile.Domain;
	   	string s = $"{ServiceRef.TagProfile.Account}:{host}:{nonce}";
	   	string NewNetworkPassword = ServiceRef.CryptoService.CreateRandomPassword();
	   	if (!await ServiceRef.XmppService.ChangePassword(NewNetworkPassword))
	   		throw new Exception("password failed");
	   	ServiceRef.TagProfile.SetAccount(ServiceRef.TagProfile.Account!, NewNetworkPassword, string.Empty);

	   	byte[] keyBytes = Encoding.UTF8.GetBytes(NewNetworkPassword);
	   	byte[] dataBytes = Encoding.UTF8.GetBytes(s);

	   	string signature;
	   	using (System.Security.Cryptography.HMACSHA256 hmac = new System.Security.Cryptography.HMACSHA256(keyBytes))
	   	{
	   		byte[] signatureBytes = hmac.ComputeHash(dataBytes);
	   		signature = Convert.ToBase64String(signatureBytes);
	   	}

	   	ContentResponse result2 = await InternetContent.PostAsync(
	   		new Uri("https://" + host + "/Agent/Account/Login"),
				new Dictionary<string, object>()
	   		{
	   			{ "userName", ServiceRef.TagProfile.Account },
	   			{ "nonce", nonce.ToString() },
	   			{ "signature", signature },
	   			{ "seconds", 3600 }
	   		},
	   		new KeyValuePair<string, string>("Accept", "application/json"),
	   		new KeyValuePair<string, string>("Accept-Language", AcceptLanguage),
	   		new KeyValuePair<string, string>("Accept-Encoding", "0")
	   		);
			result2.AssertOk();
	   	string jwt = string.Empty;
	   	if (result2.Decoded is Dictionary<string, object> Response)
	   	{
	   		if (Response.TryGetValue("jwt", out object? Obj) && Obj is string JWT)
	   			jwt = JWT;
	   	}
	   	Console.WriteLine("JWT: " + jwt);
	   	ContentResponse result = await InternetContent.PostAsync(new Uri("https://" + host + "/Agent/Account/Recover"),
				new Dictionary<string, object>
	   		{
	   			{ "country", ""},
	   			{ "eMail", ServiceRef.TagProfile.EMail },
	   			{ "personalNr", ""},
	   			{ "phoneNr", ""},
	   			{ "userName", ServiceRef.TagProfile.Account }
	   		},
	   			new KeyValuePair<string, string>("Accept", "application/json"),
	   			new KeyValuePair<string, string>("Accept-Language", AcceptLanguage),
	   			new KeyValuePair<string, string>("Accept-Encoding", "0"),
	   			new KeyValuePair<string, string>("Authorization", "Bearer " + jwt)
	   	);

			result.AssertOk();
	   }
	   catch (Exception ex)
	   {
	   	Console.WriteLine(ex.Message);
	   }
	 */
}
