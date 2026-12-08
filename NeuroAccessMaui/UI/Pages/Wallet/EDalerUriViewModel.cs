using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.MVVM;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Main.Calculator;
using NeuroAccessMaui.UI.Pages.Wallet.Model;
using NeuroAccessMaui.UI.Pages.Wallet.PaymentReceipt;
using Waher.Content;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Networking.XMPP.StanzaErrors;

namespace NeuroAccessMaui.UI.Pages.Wallet
{
	/// <summary>
	/// The view model to bind to for when displaying the contents of an eDaler URI.
	/// </summary>
	public partial class EDalerUriViewModel : QrXmppViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();

		/// <summary>
		/// The recipient's ID, as the recipient showed it in answer to the user's request, whose key encrypts the message. Kept
		/// while the payment goes to that ID.
		/// </summary>
		private LegalIdentity? recipientIdentity;

		/// <summary>
		/// The request for someone's ID that this page sent last and that waits for an answer: the request's number, as the app
		/// made it, and the number of the ID asked for. Only the answer to it counts.
		/// </summary>
		private Tuple<string, string>? sentIdPetition;

		private readonly EDalerUriNavigationArgs? navigationArguments;
		private readonly IShareQrCode? shareQrCode;
		private readonly TaskCompletionSource<string?>? uriToSend = null;
		private readonly TaskCompletionSource<string?>? messageToSend = null;
		private readonly int presetDecimals;

		public ObservableTask<bool> GetBalanceTask { get; } = new();

		/// <summary>
		/// The view model to bind to for when displaying the contents of an eDaler URI.
		/// </summary>
		/// <param name="ShareQrCode">Interface for pages with a share button.</param>
		/// <param name="Args">Navigation arguments</param>
		public EDalerUriViewModel(IShareQrCode? ShareQrCode, EDalerUriNavigationArgs? Args)
			: base()
		{
			this.navigationArguments = Args;
			this.shareQrCode = ShareQrCode;

			this.uriToSend = Args?.UriToSend;
			this.messageToSend = Args?.MessageToSend;
			this.FriendlyName = Args?.FriendlyName;

			if (Args?.Uri is not null)
			{
				this.Uri = Args.Uri.UriString;
				this.Id = Args.Uri.Id;
				this.Amount = Args.Uri.Amount;
				this.AmountExtra = Args.Uri.AmountExtra;
				this.Currency = Args.Uri.Currency;
				this.Created = Args.Uri.Created;
				this.Expires = Args.Uri.Expires;
				this.ExpiresStr = this.Expires.ToShortDateString();
				this.From = Args.Uri.From;
				this.FromType = Args.Uri.FromType;
				this.To = Args.Uri.To;
				this.ToType = Args.Uri.ToType;
				this.ToPreset = !string.IsNullOrEmpty(Args.Uri.To);
				this.Complete = Args.Uri.Complete;
			}
			else if (Args?.PendingPayment is not null)
			{
				// A payment code that can't be read as a code any more is shown from what the phone keeps about it. When it was
				// made is not kept.
				this.Uri = Args.PendingPayment.Uri;
				this.Id = Args.PendingPayment.Id;
				this.Amount = Args.PendingPayment.Amount;
				this.Currency = Args.PendingPayment.Currency;
				this.Expires = Args.PendingPayment.Expires;
				this.ExpiresStr = this.Expires.ToShortDateString();
				this.From = Args.PendingPayment.From;
				this.To = Args.PendingPayment.To;
				this.ToPreset = !string.IsNullOrEmpty(this.To);
				this.Complete = true;
			}

			this.NotPaid = true;

			// Amounts in a code are shown in the phone's language, and may have as many decimals as the code's amounts have.
			this.presetDecimals = AmountEntry.DecimalsFor(this.Amount ?? 0, this.AmountExtra ?? 0);
			this.AmountText = !this.Amount.HasValue || this.Amount.Value <= 0 ? string.Empty :
				AmountFormat.FormatForEntry(this.Amount.Value, LocalizationManager.Current.CurrentCulture);
			this.AmountOk = this.Amount.HasValue && this.Amount.Value > 0;
			this.AmountPreset = this.AmountOk;
			this.AmountAndCurrency = this.AmountText + " " + this.Currency;

			this.AmountExtraText = this.AmountExtra.HasValue ? AmountFormat.FormatForEntry(this.AmountExtra.Value, LocalizationManager.Current.CurrentCulture) :
				string.Empty;
			this.AmountExtraOk = !this.AmountExtra.HasValue || this.AmountExtra.Value >= 0;
			this.AmountExtraPreset = this.AmountExtra.HasValue;
			this.AmountExtraAndCurrency = this.AmountExtraText + " " + this.Currency;

			StringBuilder Url = new();

			Url.Append("https://");
			Url.Append(this.From);
			Url.Append("/Images/eDalerFront200.png");

			this.EDalerFrontGlyph = Url.ToString();

			Url.Clear();
			Url.Append("https://");
			Url.Append(ServiceRef.TagProfile.Domain);
			Url.Append("/Images/eDalerBack200.png");
			this.EDalerBackGlyph = Url.ToString();
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			// Subscribe to petitioned identity responses (only once)
			ServiceRef.XmppService.PetitionedIdentityResponseReceived += this.XmppService_PetitionedIdentityResponseReceived;

			if (this.navigationArguments is not null)
			{
				if (this.navigationArguments.Uri?.EncryptedMessage is not null)
				{
					if (this.navigationArguments.Uri.EncryptionPublicKey is null)
						this.Message = Encoding.UTF8.GetString(this.navigationArguments.Uri.EncryptedMessage);
					else
					{
						//TODO: Fix LocalIsRecipient argument
						bool LocalIsRecipient = this.navigationArguments.Uri.ToType == EntityType.LegalId &&
							this.navigationArguments.Uri.To == ServiceRef.TagProfile?.LegalIdentity?.Id;

						this.Message = await ServiceRef.XmppService.TryDecryptMessage(this.navigationArguments.Uri.EncryptedMessage,
						this.navigationArguments.Uri.EncryptionPublicKey, this.navigationArguments.Uri.Id, this.navigationArguments.Uri.From, LocalIsRecipient);
					}
					this.HasMessage = !string.IsNullOrEmpty(this.Message);
				}

				this.MessagePreset = !string.IsNullOrEmpty(this.Message);
				this.CanEncryptMessage = false;//this.navigationArguments.Uri?.ToType == EntityType.LegalId;
				this.EncryptMessage = this.CanEncryptMessage;
			}

			await this.LoadPartyNamesAsync();

			this.GetBalanceTask.Load(this.LoadBalanceAsync);
		}

		/// <summary>
		/// Looks up the names of the sender and the recipient, to show them instead of their addresses.
		/// </summary>
		private async Task LoadPartyNamesAsync()
		{
			try
			{
				if (!string.IsNullOrEmpty(this.From))
					this.SenderName = await ContactInfo.GetFriendlyName(this.From);

				if (string.IsNullOrEmpty(this.FriendlyName) && !string.IsNullOrEmpty(this.To))
					this.FriendlyName = await ContactInfo.GetFriendlyName(this.To);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.uriToSend?.TrySetResult(null);
			this.messageToSend?.TrySetResult(null);

			ServiceRef.XmppService.PetitionedIdentityResponseReceived -= this.XmppService_PetitionedIdentityResponseReceived;

			await base.OnDisposeAsync();
		}

		private async Task XmppService_PetitionedIdentityResponseReceived(object? Sender, LegalIdentityPetitionResponseEventArgs e)
		{
			try
			{
				// Only the answer to the request this page sent counts, any other is ignored. An answer ends the request.
				Tuple<string, string>? Sent = this.sentIdPetition;
				if (Sent is null || !IdRequestRules.IsAnswerTo(e.PetitionId, Sent.Item1))
					return;

				Interlocked.CompareExchange(ref this.sentIdPetition, null, Sent);

				// This page handles the answer to its own request, also a no, which nothing else shows.
				if (!e.Response)
				{
					MainThread.BeginInvokeOnMainThread(async () => await ServiceRef.AlertService.ShowNoticeAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertWalletIdRequestDeclinedTitle)],
						ServiceRef.Localizer[nameof(AppResources.IdentityRequestDeclinedText)]));
					return;
				}

				// The ID in the answer counts when it is the one asked for and it validates.
				LegalIdentity? Answered = e.RequestedIdentity;
				if (Answered is null || !IdRequestRules.AcceptsAnsweredId(e.Response, Answered.Id, Sent.Item2, true))
					return;

				bool SignaturesValid = await ReceivedIdCheck.IsValidAsync(Answered);
				if (!IdRequestRules.AcceptsIdResponse(e.Response, e.PetitionId, Sent.Item1, Answered.Id, Sent.Item2, SignaturesValid))
					return;

				LegalIdentity Shown = Answered;
				string Jid = Shown.GetJid();

				// Keep the identity, and capture the address unless the message is to be encrypted: then the payment keeps going
				// to the ID, whose key encrypts it. The page may have moved on to another recipient meanwhile.
				MainThread.BeginInvokeOnMainThread(async () =>
				{
					if (this.ToType != EntityType.LegalId || !string.Equals(this.To, Shown.Id, StringComparison.OrdinalIgnoreCase))
						return;

					this.recipientIdentity = Shown;

					if (this.EncryptMessage || string.IsNullOrEmpty(Jid))
						return;

					this.To = Jid;
					this.ToType = EntityType.NetworkJid;

					// Enrich contact info if possible
					ContactInfo? InfoByJid = await ContactInfo.FindByBareJid(Jid);
					if (InfoByJid is not null)
					{
						this.ToContact = new ContactInfoModel(InfoByJid);
						this.ContactSelected = true;
					}
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#region Properties

		/// <summary>
		/// edaler URI to process
		/// </summary>
		[ObservableProperty]
		private string? uri;

		/// <summary>
		/// Amount of eDaler to process
		/// </summary>
		[ObservableProperty]
		private decimal? amount;

		/// <summary>
		/// If <see cref="Amount"/> is OK.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(PayOnlineCommand))]
		[NotifyCanExecuteChangedFor(nameof(GenerateQrCodeCommand))]
		[NotifyCanExecuteChangedFor(nameof(SendPaymentCommand))]
		private bool amountOk;

		/// <summary>
		/// Updates what depends on a changed property. Amounts are read strictly in the phone's language as the user types
		/// them, with what is wrong with them.
		/// </summary>
		/// <param name="Args">Which property changed.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			switch (Args.PropertyName)
			{
				case nameof(this.IsConnected):
					this.OnPropertyChanged(nameof(this.CodeState));
					this.OnPropertyChanged(nameof(this.IsCodeExpired));
					this.OnPropertyChanged(nameof(this.IsCodeOffline));
					this.OnPropertyChanged(nameof(this.CanAccept));
					this.OnPropertyChanged(nameof(this.CanSubmit));
					this.OnPropertyChanged(nameof(this.ShowsSendAgainOffline));
					this.AcceptCommand.NotifyCanExecuteChanged();
					this.PayOnlineCommand.NotifyCanExecuteChanged();
					this.SubmitCommand.NotifyCanExecuteChanged();
					break;

				case nameof(this.HasQrCode):
					this.PayOnlineCommand.NotifyCanExecuteChanged();
					this.GenerateQrCodeCommand.NotifyCanExecuteChanged();
					this.ShareCommand.NotifyCanExecuteChanged();
					break;

				case nameof(this.AmountText):
					AmountCheck Check = AmountEntry.Check(this.AmountText, LocalizationManager.Current.CurrentCulture, null, this.MaxDecimals);

					if (Check.IsValid)
					{
						this.Amount = Check.Amount;
						this.AmountOk = true;
					}
					else
						this.AmountOk = false;

					this.AmountProblemText = WalletTexts.AmountProblem(Check.Status, this.MaxDecimals, LocalizationManager.Current.CurrentCulture);
					this.AmountAndCurrency = this.AmountText + " " + this.Currency;
					break;

				case nameof(this.AmountExtraText):
					// The extra amount may be left out, or be zero.
					AmountCheck ExtraCheck = AmountEntry.Check(this.AmountExtraText, LocalizationManager.Current.CurrentCulture, null, this.MaxDecimals);
					bool ExtraIsZero = ExtraCheck.Status == AmountStatus.NotPositive && ExtraCheck.Amount == 0;

					if (ExtraCheck.Status == AmountStatus.Empty)
					{
						this.AmountExtra = null;
						this.AmountExtraOk = true;
					}
					else if (ExtraCheck.IsValid || ExtraIsZero)
					{
						this.AmountExtra = ExtraCheck.Amount;
						this.AmountExtraOk = true;
					}
					else
						this.AmountExtraOk = false;

					this.AmountExtraProblemText = ExtraIsZero ? null :
						WalletTexts.AmountProblem(ExtraCheck.Status, this.MaxDecimals, LocalizationManager.Current.CurrentCulture);

					this.AmountExtraAndCurrency = this.AmountExtraText + " " + this.Currency;
					break;
			}
		}

		/// <summary>
		/// The last known update time of the balance.
		/// </summary>
		[ObservableProperty]
		private DateTime? balanceUpdated = ServiceRef.TagProfile.LastEDalerBalanceUpdate;


		/// <summary>
		/// Exposes the current balance as a decimal.
		/// </summary>
		public decimal BalanceDecimal =>
			this.FetchedBalance?.Amount ?? ServiceRef.TagProfile.LastEDalerBalanceDecimal;

		public string BalanceString =>
			this.BalanceDecimal + " " + this.Currency;

		public decimal ReservedDecimal =>
			this.FetchedBalance?.Reserved ?? -1;

		public string ReservedString
		{
			get
			{
				if (this.ReservedDecimal == -1)
					return ServiceRef.Localizer[nameof(AppResources.UnknownPleaseRefresh)];
				else
					return this.ReservedDecimal + " " + this.Currency;
			}
		}

		public bool HasReserved => (this.ReservedDecimal > 0 || this.ReservedDecimal == -1) && this.GetBalanceTask.IsSucceeded;

		/// <summary>
		/// Last fetched balance. Changing this notifies <see cref="BalanceDecimal"/>.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(BalanceDecimal))]
		[NotifyPropertyChangedFor(nameof(BalanceString))]
		[NotifyPropertyChangedFor(nameof(ReservedDecimal))]
		[NotifyPropertyChangedFor(nameof(ReservedString))]
		[NotifyPropertyChangedFor(nameof(HasReserved))]
		Balance? fetchedBalance;

		/// <summary>
		/// <see cref="Amount"/> as text.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(PayOnlineCommand))]
		[NotifyCanExecuteChangedFor(nameof(GenerateQrCodeCommand))]
		[NotifyCanExecuteChangedFor(nameof(SendPaymentCommand))]
		private string? amountText;

		/// <summary>
		/// <see cref="AmountText"/> and <see cref="Currency"/>.
		/// </summary>
		[ObservableProperty]
		private string? amountAndCurrency;

		/// <summary>
		/// If <see cref="Amount"/> is preset.
		/// </summary>
		[ObservableProperty]
		private bool amountPreset;

		/// <summary>
		/// AmountExtra of eDaler to process
		/// </summary>
		[ObservableProperty]
		private decimal? amountExtra;

		/// <summary>
		/// If <see cref="AmountExtra"/> is OK.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(PayOnlineCommand))]
		[NotifyCanExecuteChangedFor(nameof(GenerateQrCodeCommand))]
		[NotifyCanExecuteChangedFor(nameof(SendPaymentCommand))]
		private bool amountExtraOk;

		/// <summary>
		/// <see cref="AmountExtra"/> as text.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(PayOnlineCommand))]
		[NotifyCanExecuteChangedFor(nameof(GenerateQrCodeCommand))]
		[NotifyCanExecuteChangedFor(nameof(SendPaymentCommand))]
		private string? amountExtraText;

		/// <summary>
		/// What is wrong with the amount the user typed, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasAmountProblem))]
		private string? amountProblemText;

		/// <summary>
		/// What is wrong with the extra amount the user typed, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasAmountExtraProblem))]
		private string? amountExtraProblemText;

		/// <summary>
		/// If something is wrong with the amount the user typed.
		/// </summary>
		public bool HasAmountProblem => this.AmountProblemText is not null;

		/// <summary>
		/// If something is wrong with the extra amount the user typed.
		/// </summary>
		public bool HasAmountExtraProblem => this.AmountExtraProblemText is not null;

		/// <summary>
		/// The number of decimals an amount may have: as many as the code's amounts and the balance have, and at least two.
		/// </summary>
		public int MaxDecimals => Math.Max(this.presetDecimals, AmountEntry.DecimalsFor(this.FetchedBalance?.Amount ?? 0));

		/// <summary>
		/// <see cref="AmountExtraText"/> and <see cref="Currency"/>.
		/// </summary>
		[ObservableProperty]
		private string? amountExtraAndCurrency;

		/// <summary>
		/// If <see cref="AmountExtra"/> is preset.
		/// </summary>
		[ObservableProperty]
		private bool amountExtraPreset;

		/// <summary>
		/// Currency of eDaler to process
		/// </summary>
		[ObservableProperty]
		private string? currency;

		/// <summary>
		/// When code was created.
		/// </summary>
		[ObservableProperty]
		private DateTime created;

		/// <summary>
		/// When code expires
		/// </summary>
		[ObservableProperty]
		private DateTime expires;

		/// <summary>
		/// When code expires
		/// </summary>
		[ObservableProperty]
		private string? expiresStr;

		/// <summary>
		/// Globally unique identifier of code
		/// </summary>
		[ObservableProperty]
		private Guid id;

		/// <summary>
		/// From who eDaler is to be transferred
		/// </summary>
		[ObservableProperty]
		private string? from;

		/// <summary>
		/// Type of identity specified in <see cref="From"/>
		/// </summary>
		[ObservableProperty]
		private EntityType fromType;

		/// <summary>
		/// To whom eDaler is to be transferred
		/// </summary>
		[ObservableProperty]
		private string? to;

		/// <summary>
		/// Used for UI rendering of selected contact, use property this.to for transfer
		/// </summary>
		[ObservableProperty]
		private ContactInfoModel? toContact;

		/// <summary>
		/// If a contact has been selected
		/// </summary>
		[ObservableProperty]
		private bool contactSelected = false;

		/// <summary>
		/// If <see cref="To"/> is preset
		/// </summary>
		[ObservableProperty]
		private bool toPreset;

		/// <summary>
		/// Type of identity specified in <see cref="To"/>
		/// </summary>
		[ObservableProperty]
		private EntityType toType;

		/// <summary>
		/// Optional FriendlyName associated with URI
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(RecipientTitle))]
		[NotifyPropertyChangedFor(nameof(PendingInfoText))]
		private string? friendlyName;

		/// <summary>
		/// If the URI is complete or not.
		/// </summary>
		[ObservableProperty]
		private bool complete;

		/// <summary>
		/// Message to recipient
		/// </summary>
		[ObservableProperty]
		private string? message;

		/// <summary>
		/// If <see cref="Message"/> should be encrypted in payment.
		/// </summary>
		[ObservableProperty]
		private bool encryptMessage;

		/// <summary>
		/// If <see cref="Message"/> should be encrypted in payment.
		/// </summary>
		[ObservableProperty]
		private bool canEncryptMessage;

		/// <summary>
		/// If a message is defined
		/// </summary>
		[ObservableProperty]
		private bool hasMessage;

		/// <summary>
		/// If <see cref="Message"/> is preset.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ExpiresShowsDivider))]
		private bool messagePreset;

		/// <summary>
		/// If the URI is complete or not.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(PayOnlineCommand))]
		[NotifyCanExecuteChangedFor(nameof(GenerateQrCodeCommand))]
		[NotifyCanExecuteChangedFor(nameof(SendPaymentCommand))]
		private bool notPaid;

		/// <summary>
		/// eDaler glyph URL
		/// </summary>
		[ObservableProperty]
		private string? eDalerFrontGlyph;

		/// <summary>
		/// eDaler glyph URL
		/// </summary>
		[ObservableProperty]
		private string? eDalerBackGlyph;

		/// <summary>
		/// The name of the person or service that made the code, or null until it is looked up.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SenderTitle))]
		private string? senderName;

		#endregion

		#region Display

		/// <summary>
		/// The amount with its currency, such as "120.00 TST".
		/// </summary>
		public string AmountWithCurrencyText => AmountFormat.FormatWithCurrency(this.Amount ?? 0, this.Currency, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// The amount as money coming in, with a plus sign and its currency, such as "+250.00 TST".
		/// </summary>
		public string IncomingAmountText
		{
			get
			{
				string Amount = AmountFormat.FormatSigned(this.Amount ?? 0, LocalizationManager.Current.CurrentCulture);
				return string.IsNullOrEmpty(this.Currency) ? Amount : Amount + " " + this.Currency;
			}
		}

		/// <summary>
		/// The name of the sender, or the sender's address until the name is known.
		/// </summary>
		public string SenderTitle => !string.IsNullOrEmpty(this.SenderName) ? this.SenderName : this.From ?? string.Empty;

		/// <summary>
		/// The name of the recipient, or the recipient's address when the name isn't known.
		/// </summary>
		public string RecipientTitle => !string.IsNullOrEmpty(this.FriendlyName) ? this.FriendlyName : this.To ?? string.Empty;

		/// <summary>
		/// A stable key of the sender, which picks the tint of the sender's avatar.
		/// </summary>
		public string SenderKey => this.From ?? string.Empty;

		/// <summary>
		/// If it is known when the code was made. It isn't for a code shown from what the phone keeps about it.
		/// </summary>
		public bool HasCreated => this.Created != DateTime.MinValue;

		/// <summary>
		/// If the expiry date's row has a line above it: when a row is shown above it.
		/// </summary>
		public bool ExpiresShowsDivider => this.MessagePreset || this.HasCreated;

		/// <summary>
		/// When the code was made, with the time of day.
		/// </summary>
		public string CreatedText => this.HasCreated ? WalletDateText.WithTime(WalletDateText.ToLocal(this.Created), DateTime.Now,
			LocalizationManager.Current.CurrentCulture, ServiceRef.Localizer[nameof(AppResources.Today)].Value,
			ServiceRef.Localizer[nameof(AppResources.Yesterday)].Value) : string.Empty;

		/// <summary>
		/// The date the code expires.
		/// </summary>
		public string ExpiresText => WalletDateText.Date(this.Expires, DateTime.Now, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// The state of a payment code the user made, which waits to be picked up.
		/// </summary>
		public WalletEntryState PendingState => WalletEntryDisplay.ForPendingPayment(this.Expires, DateTime.Now);

		/// <summary>
		/// If the user's payment code still waits to be picked up.
		/// </summary>
		public bool IsPendingWaiting => this.PendingState == WalletEntryState.Waiting;

		/// <summary>
		/// If the user's payment code expired before it was picked up.
		/// </summary>
		public bool IsPendingExpired => this.PendingState == WalletEntryState.Expired;

		/// <summary>
		/// The state of a payment code the user made, as words for its status chip.
		/// </summary>
		public string PendingStateText => this.IsPendingExpired
			? ServiceRef.Localizer[nameof(AppResources.Expired)].Value
			: ServiceRef.Localizer[nameof(AppResources.WalletPaymentWaiting)].Value;

		/// <summary>
		/// The tint of the status chip of a payment code the user made.
		/// </summary>
		public Tint PendingStateTint => WalletEntryDisplay.TintOf(this.PendingState);

		/// <summary>
		/// What happens to the money of a payment code the user made while it waits to be picked up.
		/// </summary>
		public string PendingInfoText => ServiceRef.Localizer[nameof(AppResources.WalletPendingInfo), this.RecipientTitle].Value;

		/// <summary>
		/// If the user's payment code waits to be picked up, but can't be sent again, since the phone is offline.
		/// </summary>
		public bool ShowsSendAgainOffline => this.IsPendingWaiting && !this.IsConnected;

		/// <summary>
		/// If a payment code someone gave the user can be accepted now.
		/// </summary>
		public PaymentCodeState CodeState => WalletEntryDisplay.ForPaymentCode(this.Expires, DateTime.Now, this.IsConnected);

		/// <summary>
		/// If the payment code has expired.
		/// </summary>
		public bool IsCodeExpired => this.CodeState == PaymentCodeState.Expired;

		/// <summary>
		/// If the payment code can't be accepted, since the phone is offline.
		/// </summary>
		public bool IsCodeOffline => this.CodeState == PaymentCodeState.Offline;

		/// <summary>
		/// If the payment code can be accepted now.
		/// </summary>
		public bool CanAccept => this.CodeState == PaymentCodeState.Ready;

		/// <summary>
		/// If the user's payment code can be sent again: it waits to be picked up, and the phone is connected.
		/// </summary>
		public bool CanSubmit => this.IsPendingWaiting && this.IsConnected;

		#endregion

		/// <summary>
		/// Command to bind to for detecting when a from label has been clicked on.
		/// </summary>
		[RelayCommand]
		private async Task FromClick()
		{
			try
			{
				string? Value = this.From;
				if (Value is null)
					return;

				if ((Value.StartsWith("http://", StringComparison.CurrentCultureIgnoreCase) ||
					Value.StartsWith("https://", StringComparison.CurrentCultureIgnoreCase)) &&
					System.Uri.TryCreate(Value, UriKind.Absolute, out Uri? Uri) && await Launcher.TryOpenAsync(Uri))
				{
					return;
				}

				if (System.Uri.TryCreate("https://" + Value, UriKind.Absolute, out Uri) && await Launcher.TryOpenAsync(Uri))
					return;

				await Clipboard.SetTextAsync(Value);
				await ServiceRef.ToastService.ShowDoneAsync(ServiceRef.Localizer[nameof(AppResources.AlertCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletSenderNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// The command to bind to for accepting the URI. It needs a connection, and a code that hasn't expired.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanAccept))]
		private async Task Accept()
		{
			try
			{
				if (this.Uri is null)
					return;

				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.AcceptEDalerUri, true,
					this.ConfirmText(nameof(AppResources.WalletConfirmAccept), this.SenderTitle)))
				{
					return;
				}

				await ServiceRef.XmppService.SendEDalerUri(this.Uri);

				await this.GoBack();
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.WalletPaymentAccepted)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ShowFailedAsync(Ex, PaymentContext.Code, ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentNotAcceptedTitle)]);
			}
		}

		/// <summary>
		/// The command to bind to for declining the URI. Nothing is sent, so it works offline.
		/// </summary>
		[RelayCommand]
		private async Task Decline()
		{
			await this.GoBack();
		}

		/// <summary>
		/// The command to bind to for paying online
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanPayOnline))]
		private async Task PayOnline()
		{
			try
			{
				if (!this.NotPaid)
				{
					await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletAlreadySentTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertWalletAlreadySentBody)]);
					return;
				}

				// An encrypted message needs the recipient's ID. When the app can't read it, it must be asked for, which the
				// payment's PIN doesn't cover: the page stops, and offers to ask on its own sheet, before anything is paid. A
				// message that is to be encrypted is never sent in clear.
				bool RecipientIsId = this.ToType == EntityType.LegalId;
				LegalIdentity? Recipient = this.EncryptMessage && RecipientIsId ? await this.RecipientKeyAsync() : null;

				switch (IdRequestRules.PaymentStepFor(this.EncryptMessage, RecipientIsId, Recipient is not null))
				{
					case PaymentIdStep.AskForRecipientId:
						await this.AskForRecipientIdAsync();
						return;

					case PaymentIdStep.CantEncrypt:
						await this.ShowCantEncryptAsync();
						return;
				}

				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.PayOnline, true,
					this.ConfirmText(nameof(AppResources.WalletConfirmSend), this.RecipientTitle)))
				{
					return;
				}

				string Uri;

				if (Recipient is not null)
				{
					Uri = await ServiceRef.XmppService.CreateFullEDalerPaymentUri(Recipient, this.Amount ?? 0, this.AmountExtra,
						this.Currency ?? string.Empty, 3, this.Message ?? string.Empty);
				}
				else if (this.EncryptMessage)
				{
					// Never reached by the rule above; kept so a message that is to be encrypted can't leave in clear.
					await this.ShowCantEncryptAsync();
					return;
				}
				else
				{
					Uri = await ServiceRef.XmppService.CreateFullEDalerPaymentUri(this.To!, this.Amount ?? 0, this.AmountExtra == 0 ? null : this.AmountExtra,
						this.Currency!, 3, this.Message ?? string.Empty);
				}

				// TODO: Validate To is a Bare JID or proper Legal Identity
				// TODO: Offline options: Expiry days

				this.NotPaid = false;

				Transaction Transaction = await ServiceRef.XmppService.SendEDalerUri(Uri);

				await this.GoBack();
				await ServiceRef.NavigationService.GoToAsync(nameof(PaymentReceiptPage), new PaymentReceiptNavigationArgs(Transaction, this.Message),
					BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				this.NotPaid = true;
				ServiceRef.LogService.LogException(Ex);
				await ShowFailedAsync(Ex, PaymentContext.Send, ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentNotSentTitle)]);
			}
		}

		/// <summary>
		/// Gets the ID of the payment's recipient, whose key encrypts the message: the one the recipient showed in answer to
		/// the user's request, or else read now.
		/// </summary>
		/// <returns>The ID, or null when it isn't open to the user and must be asked for.</returns>
		private async Task<LegalIdentity?> RecipientKeyAsync()
		{
			LegalIdentity? Shown = this.recipientIdentity;
			if (Shown is not null && string.Equals(Shown.Id, this.To, StringComparison.OrdinalIgnoreCase))
				return Shown;

			return await this.TryGetRecipientIdentityAsync();
		}

		/// <summary>
		/// Says that the message can't be encrypted, as the payment doesn't go to an ID, so nothing is paid. The page keeps
		/// the amount and the message.
		/// </summary>
		private async Task ShowCantEncryptAsync()
		{
			this.NotPaid = true;

			await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletCantEncryptTitle)],
				ServiceRef.Localizer[nameof(AppResources.WalletCantEncrypt)]);
		}

		/// <summary>
		/// Reads the ID of the payment's recipient, whose key encrypts the message.
		/// </summary>
		/// <returns>The ID, or null when it isn't open to the user and must be asked for.</returns>
		private async Task<LegalIdentity?> TryGetRecipientIdentityAsync()
		{
			try
			{
				return await ServiceRef.XmppService.GetLegalIdentity(this.To);
			}
			catch (ForbiddenException)
			{
				// Someone else's ID is open to the user only once they have said yes. Normal, so not logged.
				return null;
			}
		}

		/// <summary>
		/// Offers to ask the payment's recipient for their ID, which the app needs to encrypt the message. A sheet says that
		/// the request carries the user's whole ID and lists what the recipient gets; Continue asks the user to confirm who
		/// they are, with a line that names the recipient, and only then sends the request. Cancel sends nothing. Nothing is
		/// paid either way, and the page keeps the amount and the message, so the user can pay again once the recipient has
		/// answered, or send the message unencrypted.
		/// </summary>
		private async Task AskForRecipientIdAsync()
		{
			this.NotPaid = true;

			string? Name = string.IsNullOrEmpty(this.FriendlyName) ? null : this.FriendlyName;
			bool Agreed = await OwnIdActions.ConfirmIdRequestAsync(this.authenticationService, true, Name, 1, this.To);
			PaymentIdOutcome Outcome = IdRequestRules.AfterPaymentIdAsk(Agreed);

			if (!Outcome.SendsIdRequest)
				return;

			string LegalId = this.To;
			string PetitionId = this.KeepIdPetition(LegalId);

			bool Succeeded = await ServiceRef.NetworkService.TryRequest(() => ServiceRef.XmppService.PetitionIdentity(
				LegalId, PetitionId, ServiceRef.Localizer[nameof(AppResources.EncryptedPayment)]));

			if (Succeeded)
			{
				await ServiceRef.AlertService.ShowNoticeAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletIdRequestSentTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertWalletIdRequestSentBody)]);
			}
		}

		/// <summary>
		/// Makes the number of a new request for someone's ID, and keeps it with the number of the ID asked for, before the
		/// request is sent, so its answer is known when it comes. It replaces any earlier request from this page.
		/// </summary>
		/// <param name="LegalId">The number of the ID asked for.</param>
		/// <returns>The request's number.</returns>
		private string KeepIdPetition(string LegalId)
		{
			string PetitionId = Guid.NewGuid().ToString();
			this.sentIdPetition = new Tuple<string, string>(PetitionId, LegalId);

			return PetitionId;
		}

		/// <summary>
		/// The command to bind to for generating a QR code
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanGenerateQrCode))]
		private async Task GenerateQrCode()
		{
			if (!this.NotPaid)
			{
				await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletAlreadySentTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertWalletAlreadySentBody)]);
				return;
			}

			if (IdRequestRules.PaymentStepFor(this.EncryptMessage, this.ToType == EntityType.LegalId, true) == PaymentIdStep.CantEncrypt)
			{
				await this.ShowCantEncryptAsync();
				return;
			}

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.PayOffline, true,
				this.ConfirmText(nameof(AppResources.WalletConfirmCode), this.RecipientTitle)))
			{
				return;
			}

			try
			{
				string Uri;
				if (this.EncryptMessage && this.ToType == EntityType.LegalId)
				{
					LegalIdentity LegalIdentity = await ServiceRef.XmppService.GetLegalIdentity(this.To);
					Uri = await ServiceRef.XmppService.CreateFullEDalerPaymentUri(LegalIdentity, this.Amount ?? 0, this.AmountExtra,
						this.Currency ?? string.Empty, 3, this.Message ?? string.Empty);
				}
				else
				{
					Uri = await ServiceRef.XmppService.CreateFullEDalerPaymentUri(this.To!, this.Amount ?? 0, this.AmountExtra,
						this.Currency ?? string.Empty, 3, this.Message ?? string.Empty);
				}

				// TODO: Validate To is a Bare JID or proper Legal Identity
				// TODO: Offline options: Expiry days

				if (this.IsAppearing)
					await this.ShowQrCodeAsync(Uri);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCodeNotMadeTitle)]);
			}
		}

		/// <summary>
		/// Draws a payment code as a QR code on the page, and scrolls to it. A code that can't be drawn, such as one too long
		/// for a QR code, is reported, and the app goes on.
		/// </summary>
		/// <param name="Code">The payment code.</param>
		private async Task ShowQrCodeAsync(string Code)
		{
			try
			{
				await MainThread.InvokeOnMainThreadAsync(async () =>
				{
					this.GenerateQrCode(Code);

					if (this.shareQrCode is not null)
						await this.shareQrCode.ShowQrCode();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCodeNotShownTitle)]);
			}
		}

		private bool CanPayOnline => this.AmountOk && this.AmountExtraOk && !this.HasQrCode && this.IsConnected && this.NotPaid; // TODO: Add To field OK
		private bool CanGenerateQrCode => this.AmountOk && this.AmountExtraOk && !this.HasQrCode && this.NotPaid; // TODO: Add To field OK
		private bool CanShare => this.HasQrCode;

		/// <summary>
		/// The command to bind to for sharing the QR code
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanShare))]
		private async Task Share()
		{
			if (this.QrCodeBin is null)
				return;

			try
			{
				string? Message = this.Message ?? this.AmountAndCurrency;

				ServiceRef.PlatformSpecific.ShareImage(this.QrCodeBin,
					string.Format(LocalizationManager.Current.CurrentCulture, Message ?? string.Empty, this.Amount, this.Currency),
					ServiceRef.Localizer[nameof(AppResources.Share)], "RequestPayment.png");
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCodeNotSharedTitle)]);
			}
		}

		/// <summary>
		/// The command to bind to for resubmitting a payment.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSubmit))]
		private async Task Submit()
		{
			if (this.Uri is null)
				return;

			try
			{
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.SubmitEDalerUri, false,
					this.ConfirmText(nameof(AppResources.WalletConfirmSend), this.RecipientTitle)))
				{
					return;
				}

				Transaction Transaction = await ServiceRef.XmppService.SendEDalerUri(this.Uri);

				await this.GoBack();
				await ServiceRef.NavigationService.GoToAsync(nameof(PaymentReceiptPage), new PaymentReceiptNavigationArgs(Transaction, this.Message),
					BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ShowFailedAsync(Ex, PaymentContext.Code, ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentNotSentTitle)]);
			}
		}

		/// <summary>
		/// The command to bind to for displaying eDaler URI as a QR Code
		/// </summary>
		[RelayCommand]
		private async Task ShowCode()
		{
			if (this.Uri is null)
				return;

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.ShowUriAsQr, true))
				return;

			if (this.IsAppearing)
				await this.ShowQrCodeAsync(this.Uri);
		}

		private bool CanSendPayment()
		{
			return this.uriToSend is not null && this.AmountOk && this.AmountExtraOk && this.NotPaid;
		}

		/// <summary>
		/// The command to bind to send the payment via the parent page.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSendPayment))]
		private async Task SendPayment()
		{
			if (!this.NotPaid)
			{
				await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletAlreadySentTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertWalletAlreadySentBody)]);
				return;
			}

			if (IdRequestRules.PaymentStepFor(this.EncryptMessage, this.ToType == EntityType.LegalId, true) == PaymentIdStep.CantEncrypt)
			{
				await this.ShowCantEncryptAsync();
				return;
			}

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.SendPayment, true,
				this.ConfirmText(nameof(AppResources.WalletConfirmSend), this.RecipientTitle)))
			{
				return;
			}

			try
			{
				string Uri;

				if (this.EncryptMessage && this.ToType == EntityType.LegalId)
				{
					LegalIdentity LegalIdentity = await ServiceRef.XmppService.GetLegalIdentity(this.To);
					Uri = await ServiceRef.XmppService.CreateFullEDalerPaymentUri(LegalIdentity, this.Amount ?? 0, this.AmountExtra,
						this.Currency!, 3, this.Message ?? string.Empty);
				}
				else if(this.ToType == EntityType.LegalId)
				{
					//TODO: Verify that JID is available
					LegalIdentity LegalIdentity = await ServiceRef.XmppService.GetLegalIdentity(this.To!);
					Uri = await ServiceRef.XmppService.CreateFullEDalerPaymentUri(LegalIdentity.GetJid(), this.Amount ?? 0, this.AmountExtra,
						this.Currency!, 3, this.Message ?? string.Empty);
				}
				else
				{
					Uri = await ServiceRef.XmppService.CreateFullEDalerPaymentUri(this.To!, this.Amount ?? 0, this.AmountExtra,
						this.Currency!, 3, this.Message ?? string.Empty);
				}

				// TODO: Validate To is a Bare JID or proper Legal Identity
				// TODO: Offline options: Expiry days

				this.uriToSend?.TrySetResult(Uri);
				this.messageToSend?.TrySetResult(this.Message);
				await this.GoBack();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentNotSentTitle)]);
			}
		}

		/// <summary>
		/// Opens the calculator for calculating the value of a numerical property.
		/// </summary>
		/// <param name="Parameter">Property to calculate</param>
		[RelayCommand]
		public async Task OpenCalculator(object Parameter)
		{
			try
			{
				switch (Parameter?.ToString())
				{
					case "AmountText":
						CalculatorNavigationArgs AmountArgs = new(this, nameof(this.AmountText));

						await ServiceRef.NavigationService.GoToAsync(nameof(CalculatorPage), AmountArgs, BackMethod.Pop);
						break;

					case "AmountExtraText":
						CalculatorNavigationArgs ExtraArgs = new(this, nameof(this.AmountExtraText));

						await ServiceRef.NavigationService.GoToAsync(nameof(CalculatorPage), ExtraArgs, BackMethod.Pop);
						break;
				}
			}
			catch (Exception Ex)
			{
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCalculatorNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Gives the calculator an amount field's amount in the form it reads, and other properties as they are.
		/// </summary>
		/// <param name="PropertyName">Name of property.</param>
		/// <returns>Property value.</returns>
		public override object? GetValue(string PropertyName)
		{
			return PropertyName switch
			{
				nameof(this.AmountText) => AmountEntry.ForCalculator(this.AmountText, LocalizationManager.Current.CurrentCulture),
				nameof(this.AmountExtraText) => AmountEntry.ForCalculator(this.AmountExtraText, LocalizationManager.Current.CurrentCulture),
				_ => base.GetValue(PropertyName)
			};
		}

		/// <summary>
		/// Puts the calculator's result in an amount field, written in the phone's language, and sets other properties as
		/// they are.
		/// </summary>
		/// <param name="PropertyName">Name of property.</param>
		/// <param name="Value">The value.</param>
		public override void SetValue(string PropertyName, object? Value)
		{
			switch (PropertyName)
			{
				case nameof(this.AmountText):
				case nameof(this.AmountExtraText):
					base.SetValue(PropertyName, AmountEntry.FromCalculator(Value?.ToString(), LocalizationManager.Current.CurrentCulture));
					break;

				default:
					base.SetValue(PropertyName, Value);
					break;
			}
		}

		/// <summary>
		/// The line shown on the PIN or fingerprint prompt: how much money, in the currency, and the other party.
		/// </summary>
		/// <param name="Key">The text's key, with the amount as {0} and the other party as {1}.</param>
		/// <param name="Party">The other party.</param>
		/// <returns>The line, or only the amount when the other party isn't known.</returns>
		private string ConfirmText(string Key, string Party)
		{
			decimal Total = (this.Amount ?? 0) + (this.AmountExtra ?? 0);
			string Money = AmountFormat.FormatWithCurrency(Total, this.Currency, LocalizationManager.Current.CurrentCulture);

			return string.IsNullOrEmpty(Party) ? Money : ServiceRef.Localizer[Key, Money, Party].Value;
		}

		/// <summary>
		/// Tells the user why a payment failed: in plain words when the reason is known, else in the server's own words. Both
		/// mean the server turned the payment down. Without a reason, or when no answer came in time or the answer couldn't be
		/// read, the app can't tell if the payment went through, so the user is asked to check their payments before trying
		/// again.
		/// </summary>
		/// <param name="Ex">The exception.</param>
		/// <param name="Context">What the user was doing, which decides the reasons that fit.</param>
		/// <param name="Title">The title when the server turned the payment down, which says what happened to it.</param>
		private static async Task ShowFailedAsync(Exception Ex, PaymentContext Context, string Title)
		{
			string? Reason = WalletTexts.Problem(WalletTexts.ProblemOf(Ex, Context)) ?? WalletTexts.ServerTextOf(Ex);
			string SupportDetails = AlertRules.SupportText(Ex);

			if (Reason is null || WalletTexts.OutcomeUnknown(Ex))
			{
				await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentUnclearTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentUnclearBody)], SupportDetails: SupportDetails);
			}
			else
				await ServiceRef.AlertService.ShowErrorAsync(Title, Reason, SupportDetails: SupportDetails);
		}

		#region ILinkableView

		/// <summary>
		/// Title of the current view
		/// </summary>
		public override Task<string> Title => Task.FromResult<string>(ServiceRef.Localizer[nameof(AppResources.Payment)]);

		#endregion

		[RelayCommand]
		private async Task SelectRecipient()
		{
			try
			{
				TaskCompletionSource<ContactInfoModel?> Selected = new();
				ContactListNavigationArgs ContactListArgs = new(ServiceRef.Localizer[nameof(AppResources.ContactPickSendCreditsTitle)], Selected)
				{
					Subtitle = ServiceRef.Localizer[nameof(AppResources.ContactPickSendCreditsSubtitle)],
					CanScanQrCode = true
				};

				await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), ContactListArgs, BackMethod.Pop);

				ContactInfoModel? Contact = await Selected.Task;
				if (Contact is null)
					return;

				this.ToContact = Contact;
				this.ContactSelected = true;

				if (!string.IsNullOrEmpty(Contact.LegalId))
				{
					this.To = Contact.LegalId;
					this.ToType = EntityType.LegalId;
				}
				else if (!string.IsNullOrEmpty(Contact.BareJid))
				{
					this.To = Contact.BareJid;
					this.ToType = EntityType.NetworkJid; // Using Network to represent a bare JID
				}
				else
				{
					await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletCantPayContactTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertWalletContactNoAddressBody)]);
					return;
				}

				this.ToPreset = false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletRecipientNotPickedTitle)]);
			}
		}

		[RelayCommand]
		private Task ClearRecipient()
		{
			this.To = string.Empty;
			this.ToContact = null;
			this.ContactSelected = false;

			return Task.CompletedTask;
		}

		/// <summary>
		/// Loads the current balance from the backend and updates observable properties.
		/// </summary>
		/// <param name="Ctx">Task context</param>
		private async Task LoadBalanceAsync(TaskContext<bool> Ctx)
		{
			ServiceRef.LogService.LogDebug("Refreshing Edaler...");

			if (!await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect))
				return;

			Balance CurrentBalance = await ServiceRef.XmppService.GetEDalerBalance();

			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.FetchedBalance = CurrentBalance;
				this.BalanceUpdated = DateTime.UtcNow;
				ServiceRef.TagProfile.LastEDalerBalanceDecimal = this.BalanceDecimal;
				ServiceRef.TagProfile.LastEDalerBalanceUpdate = DateTime.UtcNow;
			});

			ServiceRef.LogService.LogDebug("Refreshing Edaler Completed");
		}

		[RelayCommand]
		private async Task ScanQr()
		{
			try
			{
				// The scanner only accepts iotid links, so the identifier always comes from a validated identity link. Only the
				// identifier is needed to fill in the recipient, so the identity is not looked up and scanning works offline.
				IdentityReference? Scan = await Services.UI.QR.QrCode.GetQrService().ScanIdentityAsync(nameof(AppResources.ScanQRCode),
					LookUpIdentity: false);
				if (Scan is null)
					return;

				string NeuroId = Scan.Identifier;

				// Asking for the identity, to get the address the payment is sent to, is signed with the user's keys and carries
				// the user's whole ID. A sheet says so and lists what they get, the user then confirms with a fresh PIN or a
				// strong biometric check, and the recipient changes only once they have, so a cancelled sheet or prompt leaves
				// the recipient they had. The answer comes as an event.
				ContactInfo? Known = await ContactInfo.FindByLegalId(NeuroId);
				bool Confirmed = await OwnIdActions.ConfirmIdRequestAsync(this.authenticationService, false, Known?.FriendlyName, 1, NeuroId);
				RecipientChoice Current = new(this.To, this.ToType == EntityType.LegalId, false);
				RecipientChoice Choice = ScannedRecipient.AfterPrompt(Current, NeuroId, Confirmed);

				if (!Choice.AsksForIdentity)
					return;

				this.To = Choice.To;
				this.ToType = EntityType.LegalId;
				this.ToPreset = false;
				this.ToContact = null;
				this.ContactSelected = false;

				try
				{
					string PetitionId = this.KeepIdPetition(NeuroId);

					await ServiceRef.NetworkService.TryRequest(() =>
						ServiceRef.XmppService.PetitionIdentity(NeuroId, PetitionId, ServiceRef.Localizer[nameof(AppResources.Payment)])
					);
				}
				catch (Exception Ex2)
				{
					ServiceRef.LogService.LogException(Ex2);
					await ServiceRef.AlertService.ShowExceptionAsync(Ex2, ServiceRef.Localizer[nameof(AppResources.AlertWalletIdRequestNotSentTitle)]);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletScanFailedTitle)]);
			}
		}

	}
}
