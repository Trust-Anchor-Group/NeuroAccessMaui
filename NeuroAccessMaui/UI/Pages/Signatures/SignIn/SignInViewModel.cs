using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Petitions;
using Waher.Content.Xml;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// View model for the page that asks before the app starts signing in to a website from a scanned code. Nothing is sent
	/// until the user agrees. Then the app tells the website's address which ID signs in, and the website asks for the
	/// signature itself, on the signature request page, where the user confirms with the PIN once.
	/// </summary>
	public partial class SignInViewModel : BaseViewModel
	{
		private const string signatureNamespace = "https://tagroot.io/schema/Signature";
		private static readonly TimeSpan connectTimeout = TimeSpan.FromSeconds(10);

		private readonly SignInRequest? request;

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
		/// What the website gets once the user signs: the ID, and the signature that proves it is the user's.
		/// </summary>
		public ObservableCollection<IdDetail> SharedDetails { get; } = [];

		/// <summary>
		/// Who the user signs in to, as the code gives it: the account when the code names one, else the domain.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		[NotifyPropertyChangedFor(nameof(AddressText))]
		[NotifyPropertyChangedFor(nameof(HasAddressText))]
		[NotifyPropertyChangedFor(nameof(SendingText))]
		private string shownAddress = string.Empty;

		/// <summary>
		/// If the code could not be read.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
		private bool isInvalid;

		/// <summary>
		/// If the user has no approved ID to sign in with.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
		private bool needsApprovedId;

		/// <summary>
		/// If the app is telling the website which ID signs in.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
		private bool isSending;

		/// <summary>
		/// What went wrong when the app told the website, or null.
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
		/// What the page says while the app contacts the website.
		/// </summary>
		public string SendingText => ServiceRef.Localizer[nameof(AppResources.SignInSending), this.ShownAddress];

		/// <summary>
		/// If sending failed.
		/// </summary>
		public bool HasError => !string.IsNullOrEmpty(this.ErrorText);

		/// <summary>
		/// If the website has been told which ID signs in. The page closes once it shows again.
		/// </summary>
		public bool IsSent { get; private set; }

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

			// The signature request opened on top of this page. Once it is answered, the sign-in is done here too.
			if (this.IsSent)
				MainThread.BeginInvokeOnMainThread(async () => await this.CloseAsync());
		}

		/// <summary>
		/// If the user can go on: the code could be read, the user has an approved ID, and nothing is being sent.
		/// </summary>
		public bool CanContinue => !this.IsInvalid && !this.NeedsApprovedId && !this.IsSending;

		/// <summary>
		/// Tells the website's address which ID signs in. The website then asks for the signature, which the user confirms
		/// with the PIN on the signature request page.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanContinue))]
		private async Task ContinueAsync()
		{
			SignInRequest? Request = this.request;
			string? LegalId = ServiceRef.TagProfile.LegalIdentity?.Id;

			if (Request is null || string.IsNullOrEmpty(LegalId))
				return;

			this.IsSending = true;
			this.ErrorText = null;

			try
			{
				if (!ServiceRef.XmppService.IsOnline && !await ServiceRef.XmppService.WaitForConnectedState(connectTimeout))
				{
					this.ErrorText = ServiceRef.Localizer[nameof(AppResources.AppNotConnected)];
					return;
				}

				StringBuilder Xml = new();
				Xml.Append("<ql xmlns='");
				Xml.Append(signatureNamespace);
				Xml.Append("' key='");
				Xml.Append(XML.Encode(Request.Key));
				Xml.Append("' legalId='");
				Xml.Append(XML.Encode(LegalId));
				Xml.Append("'/>");

				// The server may send the signature request before it answers, so the sign-in is remembered first.
				SignInSessions.Shared.Start(Request, DateTime.UtcNow);
				await ServiceRef.XmppService.IqSetAsync(Request.Address, Xml.ToString());

				this.IsSent = true;

				// The signature request may already show on top of this page; then this page closes when it shows again.
				if (ReferenceEquals(ServiceRef.NavigationService.CurrentPage?.BindingContext, this))
					await this.CloseAsync();
			}
			catch (Exception Ex)
			{
				SignInSessions.Shared.Forget(Request.Key);
				ServiceRef.LogService.LogException(Ex);
				this.ErrorText = ServiceRef.Localizer[nameof(AppResources.SignInFailed), this.ShownAddress];
			}
			finally
			{
				this.IsSending = false;
			}
		}

		/// <summary>
		/// Closes the page. Before the user agreed, nothing has been sent.
		/// </summary>
		[RelayCommand]
		private Task CloseAsync()
		{
			return ServiceRef.NavigationService.GoBackAsync();
		}
	}
}
