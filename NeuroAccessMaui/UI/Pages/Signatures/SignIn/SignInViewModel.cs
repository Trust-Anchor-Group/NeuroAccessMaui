using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.UI.Pages.Petitions;
using Waher.Content.Xml;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// View model for the page that signs in to a website from a scanned code, in one step. It shows who asks and what they get,
	/// and the user confirms once, with the PIN or a strong fingerprint or face check. Nothing is sent before that. Then the app
	/// tells the website's address which ID signs in, and the website's signature request that follows is signed without a
	/// second screen when it is bound to this sign-in; see <see cref="SignInBinding"/> and <see cref="SignInCompletion"/>.
	/// </summary>
	public partial class SignInViewModel : BaseViewModel
	{
		private const string signatureNamespace = "https://tagroot.io/schema/Signature";
		private static readonly TimeSpan connectTimeout = TimeSpan.FromSeconds(10);

		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly SignInRequest? request;
		private readonly SignInAttempt attempt = new(SignInSessions.Shared);

		/// <summary>
		/// Creates the view model for a scanned sign-in code.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public SignInViewModel(SignInNavigationArgs? Args)
		{
			if (SignInRequest.TryParse(Args?.Request, out SignInRequest? Parsed))
				this.request = Parsed;

			this.ShownAddress = this.request?.ShownAddress ?? string.Empty;
			this.IsInvalid = this.request is null;
		}

		/// <summary>
		/// What the website gets once the user signs in: the ID, and the signature that proves it is the user's.
		/// </summary>
		public ObservableCollection<IdDetail> SharedDetails { get; } = [];

		/// <summary>
		/// Who the user signs in to, as the code gives it: the account when the code names one, else the domain.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		[NotifyPropertyChangedFor(nameof(AddressText))]
		[NotifyPropertyChangedFor(nameof(HasAddressText))]
		[NotifyPropertyChangedFor(nameof(SigningInText))]
		[NotifyPropertyChangedFor(nameof(NoAnswerText))]
		private string shownAddress = string.Empty;

		/// <summary>
		/// If the code could not be read.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SignInCommand))]
		private bool isInvalid;

		/// <summary>
		/// If the user has no approved ID to sign in with.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SignInCommand))]
		private bool needsApprovedId;

		/// <summary>
		/// If the app is signing in, from the confirmation until the website's signature request is answered.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SignInCommand))]
		private bool isSigningIn;

		/// <summary>
		/// If the sign-in is done. The page closes once it shows again.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SignInCommand))]
		private bool isSignedIn;

		/// <summary>
		/// If the website did not ask for the signature in time after the user confirmed.
		/// </summary>
		[ObservableProperty]
		private bool isNoAnswer;

		/// <summary>
		/// What went wrong when signing in, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasError))]
		private string? errorText;

		/// <summary>
		/// If the list of what the website gets has anything in it.
		/// </summary>
		[ObservableProperty]
		private bool hasSharedDetails;

		/// <summary>
		/// The page's heading: "Sign in to example.com?", or the account the code names.
		/// </summary>
		public string Heading => this.IsInvalid
			? ServiceRef.Localizer[nameof(AppResources.ScanKindSignIn)]
			: ServiceRef.Localizer[nameof(AppResources.SignInHeading), this.ShownAddress];

		/// <summary>
		/// The full address that asks, when it says more than the heading, or null.
		/// </summary>
		public string? AddressText => this.request is not null && !string.Equals(this.request.Address, this.ShownAddress, StringComparison.OrdinalIgnoreCase)
			? this.request.Address
			: null;

		/// <summary>
		/// If the full address shows under the heading.
		/// </summary>
		public bool HasAddressText => this.AddressText is not null;

		/// <summary>
		/// What the page says while the app signs in.
		/// </summary>
		public string SigningInText => ServiceRef.Localizer[nameof(AppResources.SignInSigningIn), this.ShownAddress];

		/// <summary>
		/// What the page says when the website did not ask for the signature in time.
		/// </summary>
		public string NoAnswerText => ServiceRef.Localizer[nameof(AppResources.SignInNoAnswer), this.ShownAddress];

		/// <summary>
		/// If signing in failed.
		/// </summary>
		public bool HasError => !string.IsNullOrEmpty(this.ErrorText);

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			this.NeedsApprovedId = Identity is null || Identity.State != IdentityState.Approved;

			this.SharedDetails.Clear();
			foreach (IdDetail Detail in IdDetail.SharedBy(Identity))
				this.SharedDetails.Add(Detail);

			this.SharedDetails.Add(new IdDetail(ServiceRef.Localizer[nameof(AppResources.SignInProofOfId)],
				ServiceRef.Localizer[nameof(AppResources.SignInSignedByYou)], this.SharedDetails.Count > 0));

			this.HasSharedDetails = this.SharedDetails.Count > 0;
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			// The sign-in finished while another page was on top. It is done, so this page closes.
			if (this.IsSignedIn)
				MainThread.BeginInvokeOnMainThread(async () => await this.CloseAsync());
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.attempt.Cancel();

			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Leaves the page with the phone's back button. This cancels the sign-in before the page goes, as Cancel does.
		/// </summary>
		public override async Task GoBack()
		{
			this.attempt.Cancel();

			await base.GoBack();
		}

		/// <summary>
		/// If the user can sign in: the code could be read, the user has an approved ID, and no sign-in is under way or done.
		/// </summary>
		public bool CanSignIn => !this.IsInvalid && !this.NeedsApprovedId && !this.IsSigningIn && !this.IsSignedIn;

		/// <summary>
		/// Signs in. The user confirms once, with the PIN or a strong fingerprint or face check. Then the app tells the website's
		/// address which ID signs in, and waits while the website's signature request is signed. The page closes once it is.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSignIn))]
		private async Task SignInAsync()
		{
			SignInRequest? Request = this.request;
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			string? LegalId = Identity?.Id;

			if (Request is null || Identity is null || Identity.State != IdentityState.Approved || string.IsNullOrEmpty(LegalId))
				return;

			// A page that is closing or gone asks for no PIN.
			if (this.attempt.IsCancelled)
				return;

			this.ErrorText = null;
			this.IsNoAnswer = false;

			string Details = ServiceRef.Localizer[nameof(AppResources.SignInDetails), this.ShownAddress];
			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.TagSignature, true, Details))
				return;

			// The user may have left the page while the PIN was asked for. Then nothing is confirmed or sent.
			if (this.attempt.IsCancelled)
				return;

			this.IsSigningIn = true;
			ConfirmedSignIn? SignIn = null;

			try
			{
				if (!ServiceRef.XmppService.IsOnline && !await ServiceRef.XmppService.WaitForConnectedState(connectTimeout))
				{
					this.ErrorText = ServiceRef.Localizer[nameof(AppResources.AppNotConnected)];
					return;
				}

				// The user may have cancelled while the app waited for the connection.
				if (this.attempt.IsCancelled)
					return;

				// The server sends its signature request while it handles the message, so the confirmation is remembered first.
				// Confirm gives null when the user has cancelled.
				SignIn = this.attempt.Confirm(Request, LegalId, DateTime.UtcNow);
				if (SignIn is null)
					return;

				if (this.attempt.IsCancelled)
				{
					SignInSessions.Shared.Forget(SignIn);
					return;
				}

				bool Reached = true;

				try
				{
					await ServiceRef.XmppService.IqSetAsync(Request.Address, BuildMessage(Request, LegalId));
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					Reached = false;

					// Unless the website's signature request has already taken the sign-in, it is never signed.
					SignInSessions.Shared.Forget(SignIn);
				}

				if (await this.WaitForAnswerAsync(SignIn, Reached))
				{
					this.IsSignedIn = true;

					if (!this.attempt.IsCancelled && ReferenceEquals(ServiceRef.NavigationService.CurrentPage?.BindingContext, this))
						await this.CloseAsync();
				}
			}
			catch (Exception Ex)
			{
				if (SignIn is not null)
					SignInSessions.Shared.Forget(SignIn);

				ServiceRef.LogService.LogException(Ex);

				if (!this.attempt.IsCancelled)
					this.ErrorText = ServiceRef.Localizer[nameof(AppResources.SignInFailed), this.ShownAddress];
			}
			finally
			{
				this.IsSigningIn = false;
			}
		}

		/// <summary>
		/// Closes the page. This cancels the sign-in: nothing more is confirmed or sent, and a confirmed sign-in that the website
		/// has not asked to sign yet is dropped, so it is never signed.
		/// </summary>
		[RelayCommand]
		private Task CloseAsync()
		{
			this.attempt.Cancel();

			return ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Waits until the website's signature request has been signed, or the time for it has run out, and shows what went
		/// wrong if it was not signed.
		/// </summary>
		/// <param name="SignIn">The confirmed sign-in.</param>
		/// <param name="Reached">If the website's address got the message that says which ID signs in.</param>
		/// <returns>If the signature was sent.</returns>
		private async Task<bool> WaitForAnswerAsync(ConfirmedSignIn SignIn, bool Reached)
		{
			TimeSpan Remaining = SignIn.Expires - DateTime.UtcNow;
			if (Remaining > TimeSpan.Zero)
				await Task.WhenAny(SignIn.Answered, Task.Delay(Remaining));

			// No signature request took the sign-in in time. Unless one takes it in this very moment, it is never signed.
			if (!SignIn.Answered.IsCompleted)
				SignInSessions.Shared.Forget(SignIn);

			bool Signed = await SignIn.Answered;

			if (!Signed && !this.attempt.IsCancelled)
			{
				if (SignIn.IsTaken || !Reached)
					this.ErrorText = ServiceRef.Localizer[nameof(AppResources.SignInFailed), this.ShownAddress];
				else
					this.IsNoAnswer = true;
			}

			return Signed;
		}

		/// <summary>
		/// Builds the message that tells the website's address which ID signs in: the key from the code and the ID number.
		/// </summary>
		/// <param name="Request">The scanned sign-in code.</param>
		/// <param name="LegalId">The user's ID.</param>
		/// <returns>The message, as XML.</returns>
		private static string BuildMessage(SignInRequest Request, string LegalId)
		{
			StringBuilder Xml = new();

			Xml.Append("<ql xmlns='");
			Xml.Append(signatureNamespace);
			Xml.Append("' key='");
			Xml.Append(XML.Encode(Request.Key));
			Xml.Append("' legalId='");
			Xml.Append(XML.Encode(LegalId));
			Xml.Append("'/>");

			return Xml.ToString();
		}
	}
}
