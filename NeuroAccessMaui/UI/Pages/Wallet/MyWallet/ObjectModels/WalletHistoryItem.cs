using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UI.Pages.Wallet.MyWallet.ObjectModels
{
	/// <summary>
	/// A row of the wallet's history: a payment the user made that waits to be picked up, or a payment that came in or went
	/// out.
	/// </summary>
	public partial class WalletHistoryItem : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Creates a row. Use <see cref="FromPending"/> or <see cref="FromEvent"/>.
		/// </summary>
		/// <param name="Key">A stable key of the row.</param>
		/// <param name="State">What the row is.</param>
		/// <param name="Title">The name of the other party.</param>
		/// <param name="Subtitle">The line below the name.</param>
		/// <param name="AmountText">The amount with its sign.</param>
		/// <param name="Pending">The payment waiting to be picked up, if the row is one.</param>
		/// <param name="Event">The payment that came in or went out, if the row is one.</param>
		private WalletHistoryItem(string Key, WalletEntryState State, string Title, string Subtitle, string AmountText,
			PendingPaymentItem? Pending, AccountEventItem? Event)
		{
			this.Key = Key;
			this.State = State;
			this.Title = Title;
			this.Subtitle = Subtitle;
			this.AmountText = AmountText;
			this.Pending = Pending;
			this.Event = Event;
		}

		/// <summary>
		/// Where the row sits in the history card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition;

		/// <summary>
		/// A stable key of the row: the payment's or the transaction's ID.
		/// </summary>
		public string Key { get; }

		/// <summary>
		/// What the row is.
		/// </summary>
		public WalletEntryState State { get; }

		/// <summary>
		/// The name of the other party.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// The line below the name: the state of a waiting payment, or when a payment was made.
		/// </summary>
		public string Subtitle { get; }

		/// <summary>
		/// The amount with its sign, such as "+250.00" or "-45.00".
		/// </summary>
		public string AmountText { get; }

		/// <summary>
		/// The payment waiting to be picked up, if the row is one.
		/// </summary>
		public PendingPaymentItem? Pending { get; }

		/// <summary>
		/// The payment that came in or went out, if the row is one.
		/// </summary>
		public AccountEventItem? Event { get; }

		/// <summary>
		/// The tint of the icon tile.
		/// </summary>
		public Tint Tint => WalletEntryDisplay.TintOf(this.State);

		/// <summary>
		/// If the row is money that came in. Its amount is then teal, besides its plus sign.
		/// </summary>
		public bool IsIncoming => WalletEntryDisplay.IsIncoming(this.State);

		/// <summary>
		/// The icon of the icon tile.
		/// </summary>
		public Geometry Icon => this.State switch
		{
			WalletEntryState.Waiting or WalletEntryState.Expired => KitIcons.Clock,
			WalletEntryState.Received => KitIcons.RequestMoney,
			WalletEntryState.Sent => KitIcons.SendMoney,
			_ => KitIcons.CreditsSymbol
		};

		/// <summary>
		/// Makes a row for a payment the user made that waits to be picked up.
		/// </summary>
		/// <param name="Payment">The payment.</param>
		/// <param name="Now">The current local time.</param>
		/// <returns>The row.</returns>
		public static WalletHistoryItem FromPending(PendingPaymentItem Payment, DateTime Now)
		{
			WalletEntryState State = WalletEntryDisplay.ForPendingPayment(Payment.Expires, Now);
			string Subtitle = State == WalletEntryState.Expired
				? ServiceRef.Localizer[nameof(AppResources.Expired)].Value
				: ServiceRef.Localizer[nameof(AppResources.WalletPaymentWaiting)].Value;

			return new WalletHistoryItem("p" + Payment.Id.ToString(), State, Payment.FriendlyName, Subtitle,
				WalletEntryDisplay.SignedAmountOf(State, Payment.Amount, LocalizationManager.Current.CurrentCulture), Payment, null);
		}

		/// <summary>
		/// Makes a row for a payment that came in or went out.
		/// </summary>
		/// <param name="Event">The payment.</param>
		/// <param name="Now">The current local time.</param>
		/// <returns>The row.</returns>
		public static WalletHistoryItem FromEvent(AccountEventItem Event, DateTime Now)
		{
			WalletEntryState State = WalletEntryDisplay.ForAccountEvent(Event.Change);
			string When = WalletDateText.Short(WalletDateText.ToLocal(Event.Timestamp), Now, LocalizationManager.Current.CurrentCulture,
				ServiceRef.Localizer[nameof(AppResources.Yesterday)].Value);

			return new WalletHistoryItem("e" + Event.TransactionId.ToString(), State, Event.FriendlyName, When,
				WalletEntryDisplay.SignedAmountOf(State, Event.Change, LocalizationManager.Current.CurrentCulture), null, Event);
		}
	}
}
