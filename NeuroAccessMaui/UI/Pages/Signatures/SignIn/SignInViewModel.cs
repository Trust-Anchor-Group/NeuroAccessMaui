using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.QR;
using Waher.Content.Xml;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// View model for the page that waits for a website's sign-in request after its code was scanned. Scanning starts the
	/// sign-in at once: the app tells the website's address which ID signs in, with no question and no PIN, since that only
	/// gives the website the user's address. The website then sends a signature request, which opens as the signature request
	/// page in this page's place, so Back does not return here. That page is the one place where the user decides, and signing
	/// there asks for the PIN or a strong fingerprint or face check. See <see cref="SignInSessions"/> and
	/// <see cref="SignInHandOver"/>.
	/// </summary>
	public partial class SignInViewModel : BaseViewModel
	{
		private const string signatureNamespace = "https://tagroot.io/schema/Signature";
		private static readonly TimeSpan connectTimeout = TimeSpan.FromSeconds(10);

		/// <summary>
		/// How long the page waits for the website's signature request before it says it has not come. The server sends it
		/// before it answers the app's message, so it normally comes within seconds, and the server keeps a sign-in code for
		/// five minutes.
		/// </summary>
		private static readonly TimeSpan arrivalTimeout = TimeSpan.FromSeconds(30);

		private readonly SignInRequest? request;
		private StartedSignIn? signIn;
		private bool isClosed;
		private bool isHandedOver;
		private bool hasShownSinceHandOver;
		private bool isLeaving;
		private int attemptNumber;

		/// <summary>
		/// Creates the view model for a scanned sign-in code.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public SignInViewModel(SignInNavigationArgs? Args)
		{
			if (SignInRequest.TryParse(Args?.Request, out SignInRequest? Parsed))
				this.request = Parsed;

			this.Domain = this.request?.Domain ?? string.Empty;
			this.IsInvalid = this.request is null;
		}

		/// <summary>
		/// The domain the scanned code names, which the page waits for.
		/// </summary>
		public string Domain { get; }

		/// <summary>
		/// If the code could not be read.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		private bool isInvalid;

		/// <summary>
		/// If the user has no approved ID to sign in with, so nothing is sent.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		private bool needsApprovedId;

		/// <summary>
		/// If the page is waiting: for the connection, for the website's address to take the message, or for the website's
		/// signature request.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CloseText))]
		private bool isWaiting;

		/// <summary>
		/// If the website's signature request has not come in time. The page still opens it if it comes while the page is
		/// open.
		/// </summary>
		[ObservableProperty]
		private bool isNotArrived;

		/// <summary>
		/// What went wrong when telling the website's address which ID signs in, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasError))]
		[NotifyPropertyChangedFor(nameof(Heading))]
		private string? errorText;

		/// <summary>
		/// The page's heading: "Waiting for example.com..." while there is something to wait for, else "Sign in to a website".
		/// </summary>
		public string Heading => this.IsInvalid || this.NeedsApprovedId || this.HasError
			? ServiceRef.Localizer[nameof(AppResources.ScanKindSignIn)]
			: ServiceRef.Localizer[nameof(AppResources.SignInWaitingFor), this.Domain];

		/// <summary>
		/// What the page says when the website's signature request has not come in time.
		/// </summary>
		public string NotArrivedText => ServiceRef.Localizer[nameof(AppResources.SignInNotArrived), this.Domain];

		/// <summary>
		/// If telling the website's address which ID signs in failed, so the page offers to try again.
		/// </summary>
		public bool HasError => !string.IsNullOrEmpty(this.ErrorText);

		/// <summary>
		/// The text of the button that closes the page: "Cancel" while the page waits, else "Close".
		/// </summary>
		public string CloseText => this.IsWaiting
			? ServiceRef.Localizer[nameof(AppResources.Cancel)]
			: ServiceRef.Localizer[nameof(AppResources.Close)];

		/// <summary>
		/// If the page has nothing more to do: it was closed, or a signature request took its place.
		/// </summary>
		private bool IsDone => this.isClosed || this.isHandedOver;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			this.NeedsApprovedId = !this.IsInvalid && (Identity is null || Identity.State != IdentityState.Approved);

			// Scanning the code was the user's go-ahead, so the sign-in starts at once.
			if (!this.IsInvalid && !this.NeedsApprovedId)
				_ = this.SendAsync();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			if (this.isHandedOver)
				this.hasShownSinceHandOver = true;

			// The page shows again with nothing to wait for, for example when Back from a page opened over the request that took
			// its place also closed that request. It closes, so the user is never left on it.
			if (SignInWaitRules.ClosesWhenShown(this.IsDone, this.signIn))
			{
				this.attemptNumber++;
				this.IsWaiting = false;
				MainThread.BeginInvokeOnMainThread(async () => await this.LeaveAsync());
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			if (!this.isClosed)
				this.Cancel();

			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Leaves the page with the phone's back button. This cancels the sign-in, as Cancel does.
		/// </summary>
		public override Task GoBack()
		{
			return this.CloseAsync();
		}

		/// <summary>
		/// Lets a signature request that is about to open take this page's place, so that Back from it does not return here.
		/// Called on the main thread while this page is on top.
		/// </summary>
		/// <remarks>
		/// The website's own request, see <see cref="SignInSessions.Route"/>, takes the page's place. So does any other request
		/// that comes while the page waits, which then opens as any other request does: the user is never left on this page
		/// after a request has opened. The website's request still opens if it comes later. Before the app has told the website
		/// which ID signs in, another request opens over the page instead, and the page goes on with the sign-in. A page that
		/// says the code can't be read, or that an approved ID is needed, waits for nothing and stays.
		/// </remarks>
		/// <param name="Matched">The sign-in the request belongs to, or null when it belongs to none.</param>
		/// <returns>If the request takes this page's place.</returns>
		public bool YieldTo(StartedSignIn? Matched)
		{
			StartedSignIn? Own = this.signIn;

			if (Own is null || !SignInWaitRules.YieldsTo(this.IsDone, this.IsInvalid || this.NeedsApprovedId, Own, Matched))
				return false;

			if (Matched is null)
				SignInSessions.Shared.Release(Own, DateTime.UtcNow);

			this.isHandedOver = true;
			this.hasShownSinceHandOver = false;
			this.attemptNumber++;
			this.IsWaiting = false;

			return true;
		}

		/// <summary>
		/// Tells the website's address again which ID signs in, after that failed.
		/// </summary>
		[RelayCommand]
		private Task TryAgainAsync()
		{
			return this.SendAsync();
		}

		/// <summary>
		/// Closes the page and opens the scanner, so the user can scan the website's code again after reloading it there.
		/// </summary>
		[RelayCommand]
		private async Task ScanAgainAsync()
		{
			if (this.IsDone)
				return;

			this.Cancel();

			try
			{
				await this.LeaveAsync();
				await QrCode.ScanQrCodeAndHandleResult();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Closes the page. A signature request from the website that comes later does not pop up; it waits under Needs you.
		/// </summary>
		[RelayCommand]
		private async Task CloseAsync()
		{
			if (SignInWaitRules.IgnoresClose(this.isHandedOver, this.hasShownSinceHandOver))
				return;

			if (!this.IsDone)
				this.Cancel();

			await this.LeaveAsync();
		}

		/// <summary>
		/// Goes back from this page, once, and only while it is the page on top, so it never closes another page.
		/// </summary>
		private async Task LeaveAsync()
		{
			if (this.isLeaving || !ReferenceEquals(ServiceRef.NavigationService.CurrentPage?.BindingContext, this))
				return;

			this.isLeaving = true;
			await ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Stops waiting, and records that the user closed the page before the website's signature request came, unless a
		/// request has taken the page's place.
		/// </summary>
		private void Cancel()
		{
			this.isClosed = true;
			this.attemptNumber++;
			this.IsWaiting = false;

			if (this.signIn is not null && !this.isHandedOver)
				SignInSessions.Shared.Cancel(this.signIn, DateTime.UtcNow);
		}

		/// <summary>
		/// Tells the website's address which ID signs in, and waits for its signature request.
		/// </summary>
		private async Task SendAsync()
		{
			SignInRequest? Request = this.request;
			string? LegalId = ServiceRef.TagProfile.LegalIdentity?.Id;

			if (Request is null || string.IsNullOrEmpty(LegalId) || this.IsDone || this.IsWaiting)
				return;

			int Attempt = ++this.attemptNumber;

			this.ErrorText = null;
			this.IsNotArrived = false;
			this.IsWaiting = true;

			try
			{
				if (!ServiceRef.XmppService.IsOnline && !await ServiceRef.XmppService.WaitForConnectedState(connectTimeout))
				{
					if (Attempt == this.attemptNumber && !this.IsDone)
						this.ShowError(ServiceRef.Localizer[nameof(AppResources.AppNotConnected)].Value);

					return;
				}

				if (Attempt != this.attemptNumber || this.IsDone)
					return;

				// The server sends its signature request before it answers this message, so the sign-in is remembered first.
				this.signIn = SignInSessions.Shared.Start(Request, DateTime.UtcNow);

				await ServiceRef.XmppService.IqSetAsync(Request.Address, BuildMessage(Request, LegalId));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				// The request may still come. While this page is open, it then takes the page's place.
				if (Attempt == this.attemptNumber && !this.IsDone)
					this.ShowError(ServiceRef.Localizer[nameof(AppResources.SignInFailed), this.Domain].Value);

				return;
			}

			await Task.Delay(arrivalTimeout);

			MainThread.BeginInvokeOnMainThread(() =>
			{
				if (Attempt != this.attemptNumber || this.IsDone || !this.IsWaiting)
					return;

				this.IsWaiting = false;
				this.IsNotArrived = true;
			});
		}

		/// <summary>
		/// Stops waiting and shows what went wrong.
		/// </summary>
		/// <param name="Text">What went wrong.</param>
		private void ShowError(string Text)
		{
			this.IsWaiting = false;
			this.ErrorText = Text;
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
