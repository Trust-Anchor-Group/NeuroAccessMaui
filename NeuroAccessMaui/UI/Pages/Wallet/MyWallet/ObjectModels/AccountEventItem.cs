using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Notification;

namespace NeuroAccessMaui.UI.Pages.Wallet.MyWallet.ObjectModels
{
	/// <summary>
	/// Encapsulates an <see cref="EDaler.AccountEvent"/>: a change of the wallet's balance, with the name of the other party.
	/// </summary>
	/// <param name="AccountEvent">Account event.</param>
	/// <param name="Currency">Currency of the wallet, or null if it is not known.</param>
	/// <param name="FriendlyName">Friendly name of remote entity.</param>
	/// <param name="NotificationEvents">Notification events about the account event.</param>
	public class AccountEventItem(EDaler.AccountEvent AccountEvent, string? Currency, string FriendlyName, NotificationEvent[] NotificationEvents) : IUniqueItem
	{
		private readonly EDaler.AccountEvent accountEvent = AccountEvent;
		private readonly string? currency = Currency;
		private readonly string friendlyName = FriendlyName;
		private bool? @new;
		private NotificationEvent[] notificationEvents = NotificationEvents;

		/// <summary>
		/// Balance after event.
		/// </summary>
		public decimal Balance => this.accountEvent.Balance;

		/// <summary>
		/// Reserved after event.
		/// </summary>
		public decimal Reserved => this.accountEvent.Reserved;

		/// <summary>
		/// Balance change
		/// </summary>
		public decimal Change => this.accountEvent.Change;

		/// <summary>
		/// Timestamp of event
		/// </summary>
		public DateTime Timestamp => this.accountEvent.Timestamp;

		/// <summary>
		/// Transaction ID corresponding to event.
		/// </summary>
		public Guid TransactionId => this.accountEvent.TransactionId;

		/// <inheritdoc/>
		public string UniqueName => this.TransactionId.ToString();

		/// <summary>
		/// Remote endpoint in transaction.
		/// </summary>
		public string Remote => this.accountEvent.Remote;

		/// <summary>
		/// Friendly name of remote entity.
		/// </summary>
		public string FriendlyName => this.friendlyName;

		/// <summary>
		/// Any message associated with event.
		/// </summary>
		public string Message => this.accountEvent.Message;

		/// <summary>
		/// If the event has a message.
		/// </summary>
		public bool HasMessage => !string.IsNullOrEmpty(this.accountEvent.Message);

		/// <summary>
		/// Currency used for event.
		/// </summary>
		public string? Currency => this.currency;

		/// <summary>
		/// Associated notification events
		/// </summary>
		public NotificationEvent[] NotificationEvents => this.notificationEvents;

		/// <summary>
		/// If the event item is new or not. Reading it the first time marks the event's notifications as seen.
		/// </summary>
		public bool New
		{
			get
			{
				if (!this.@new.HasValue)
				{
					this.@new = this.notificationEvents.Length > 0;
					if (this.@new.Value)
					{
						NotificationEvent[] ToDelete = this.notificationEvents;

						this.notificationEvents = [];

						_ = Task.Run(() => ServiceRef.NotificationService.DeleteEvents(ToDelete));
					}
				}

				return this.@new.Value;
			}
		}
	}
}
