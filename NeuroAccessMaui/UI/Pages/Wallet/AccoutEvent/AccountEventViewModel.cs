using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Wallet.Model;
using NeuroAccessMaui.UI.Pages.Wallet.MyWallet.ObjectModels;

namespace NeuroAccessMaui.UI.Pages.Wallet.AccountEvent
{
	/// <summary>
	/// View model of the page of one payment that came in or went out: the amount, the other party, when, the message, the
	/// balance after it, and the transaction number.
	/// </summary>
	public partial class AccountEventViewModel : XmppViewModel
	{
		/// <summary>
		/// How many characters of the transaction number are shown at each end.
		/// </summary>
		private const int shortIdEnds = 4;

		private readonly AccountEventItem? accountEvent;
		private ContactInfo? contact;

		/// <summary>
		/// Creates the view model of the payment page.
		/// </summary>
		/// <param name="Args">The payment.</param>
		public AccountEventViewModel(AccountEventNavigationArgs? Args)
			: base()
		{
			this.accountEvent = Args?.Event;
			this.State = WalletEntryDisplay.ForAccountEvent(this.accountEvent?.Change ?? 0);
			this.MessageIsUri = this.HasMessage && Uri.TryCreate(this.Message, UriKind.Absolute, out _);
		}

		#region Properties

		/// <summary>
		/// If the user can open a chat with the other party, who is one of the user's contacts.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(OpenChatText))]
		private bool canOpenChat;

		/// <summary>
		/// If the payment's message is a link.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(OpenMessageLinkCommand))]
		private bool messageIsUri;

		/// <summary>
		/// If money came in or went out.
		/// </summary>
		public WalletEntryState State { get; }

		/// <summary>
		/// The tint of the icon tile.
		/// </summary>
		public Tint Tint => WalletEntryDisplay.TintOf(this.State);

		/// <summary>
		/// The icon of the icon tile: an arrow in or out.
		/// </summary>
		public Geometry Icon => this.State == WalletEntryState.Received ? KitIcons.RequestMoney : KitIcons.SendMoney;

		/// <summary>
		/// The change of the balance with its sign and currency, such as "-45.00 TST".
		/// </summary>
		public string AmountText
		{
			get
			{
				string Amount = WalletEntryDisplay.SignedAmountOf(this.State, this.accountEvent?.Change ?? 0, LocalizationManager.Current.CurrentCulture);
				string? Currency = this.accountEvent?.Currency;

				return string.IsNullOrEmpty(Currency) ? Amount : Amount + " " + Currency;
			}
		}

		/// <summary>
		/// "From" for money that came in, and "To" for money that went out.
		/// </summary>
		public string PartyLabel => this.State == WalletEntryState.Received
			? ServiceRef.Localizer[nameof(AppResources.From)].Value
			: ServiceRef.Localizer[nameof(AppResources.To)].Value;

		/// <summary>
		/// The name of the other party.
		/// </summary>
		public string PartyName => this.accountEvent?.FriendlyName ?? string.Empty;

		/// <summary>
		/// When the payment was made, with the time of day.
		/// </summary>
		public string WhenText => this.accountEvent is null ? string.Empty : WalletDateText.WithTime(
			WalletDateText.ToLocal(this.accountEvent.Timestamp), DateTime.Now, LocalizationManager.Current.CurrentCulture,
			ServiceRef.Localizer[nameof(AppResources.Today)].Value, ServiceRef.Localizer[nameof(AppResources.Yesterday)].Value);

		/// <summary>
		/// The message sent with the payment, if any.
		/// </summary>
		public string? Message => this.accountEvent?.Message;

		/// <summary>
		/// If a message was sent with the payment.
		/// </summary>
		public bool HasMessage => this.accountEvent?.HasMessage ?? false;

		/// <summary>
		/// The balance after the payment, with its currency.
		/// </summary>
		public string BalanceAfterText => AmountFormat.FormatWithCurrency(this.accountEvent?.Balance ?? 0, this.accountEvent?.Currency,
			LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// If money was reserved after the payment.
		/// </summary>
		public bool HasReserved => (this.accountEvent?.Reserved ?? 0) > 0;

		/// <summary>
		/// The amount reserved after the payment, with its currency.
		/// </summary>
		public string ReservedText => AmountFormat.FormatWithCurrency(this.accountEvent?.Reserved ?? 0, this.accountEvent?.Currency,
			LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// The transaction number.
		/// </summary>
		public string TransactionId => this.accountEvent?.TransactionId.ToString() ?? string.Empty;

		/// <summary>
		/// The transaction number, shortened to its ends.
		/// </summary>
		public string ShortTransactionId
		{
			get
			{
				string Id = this.TransactionId.Replace("-", string.Empty, StringComparison.Ordinal);

				if (Id.Length <= 2 * shortIdEnds)
					return Id;

				return Id[..shortIdEnds] + "…" + Id[^shortIdEnds..];
			}
		}

		/// <summary>
		/// The text of the row that opens a chat with the other party.
		/// </summary>
		public string OpenChatText => ServiceRef.Localizer[nameof(AppResources.WalletOpenChat), this.PartyName].Value;

		#endregion

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			try
			{
				string? Remote = this.accountEvent?.Remote;
				if (string.IsNullOrEmpty(Remote))
					return;

				ContactInfo? Contact = await ContactInfo.FindByBareJid(Remote);

				if (Contact is not null && !string.IsNullOrEmpty(Contact.BareJid?.Value))
				{
					this.contact = Contact;
					this.CanOpenChat = true;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#region Commands

		/// <summary>
		/// Opens the link in the payment's message.
		/// </summary>
		[RelayCommand(CanExecute = nameof(MessageIsUri))]
		private async Task OpenMessageLinkAsync()
		{
			if (!string.IsNullOrEmpty(this.Message))
				await App.OpenUrlAsync(this.Message);
		}

		/// <summary>
		/// Copies the whole transaction number.
		/// </summary>
		[RelayCommand]
		private async Task CopyTransactionIdAsync()
		{
			try
			{
				await Clipboard.SetTextAsync(this.TransactionId);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactCopied)].Value);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens the chat with the other party.
		/// </summary>
		[RelayCommand]
		private async Task OpenChatAsync()
		{
			try
			{
				ContactInfo? Contact = this.contact;
				string? Address = Contact?.BareJid?.Value;

				if (Contact is null || string.IsNullOrEmpty(Address))
					return;

				await ServiceRef.NavigationService.GoToAsync(nameof(ChatPage), new ChatNavigationArgs(Contact), BackMethod.Pop, Address);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletChatNotOpenedTitle)]);
			}
		}

		#endregion
	}
}
