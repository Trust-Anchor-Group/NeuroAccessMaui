using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Popups.Transaction;
using Waher.Networking.XMPP;
using AccountEventModel = EDaler.AccountEvent;

namespace NeuroAccessMaui.UI.Pages.Wallet.TransactionHistory
{
	/// <summary>
	/// Presentation model for a transaction event in history (no notification support).
	/// </summary>
	/// <remarks>
	/// Creates a transaction event presentation model.
	/// </remarks>
	/// <param name="accountEvent">Underlying account event.</param>
	/// <param name="friendlyName">Friendly name for remote party.</param>
	/// <param name="currency">Currency code.</param>
	public partial class TransactionEventItem(AccountEventModel accountEvent, string friendlyName, string currency, string? transactionType)
	{
		private readonly AccountEventModel accountEvent = accountEvent;
		private readonly string friendlyName = friendlyName;
		private readonly string currency = currency;
		private readonly string? transactionType = transactionType;

		public decimal Balance => this.accountEvent.Balance;
		public decimal Reserved => this.accountEvent.Reserved;
		public decimal Change => this.accountEvent.Change;
		public DateTime Timestamp => this.accountEvent.Timestamp;
		public Guid TransactionId => this.accountEvent.TransactionId;
		public string Remote => this.accountEvent.Remote;
		public string FriendlyName => this.friendlyName;
		public string Message => this.accountEvent.Message;
		public bool HasMessage => !string.IsNullOrEmpty(this.accountEvent.Message);
		public string Currency => this.currency;
		public string? TransactionType => ServiceRef.Localizer[nameof(AppResources.Transfer)].Value;

		/// <summary>
		/// Gets the resource key of the colour that shows the type of transaction. Incoming (Change &gt;= 0) is green,
		/// outgoing has the text colour. A key rather than a colour, so the amount follows the theme when it changes.
		/// </summary>
		public string ChangeColorKey => this.Change >= 0 ? "TnPSuccessContentWL" : "ContentPrimaryWL";

		public string TimestampStr
		{
			get
			{
				DateTime Dt = this.Timestamp.ToLocalTime();
				DateTime Now = DateTime.Now;
				TimeSpan Span = Now - Dt;

				string TimeString;

				if (Span.TotalMinutes < 1)
					TimeString = ServiceRef.Localizer[nameof(AppResources.Now)].Value;
				else if (Span.TotalHours < 1)
					TimeString = ServiceRef.Localizer[nameof(AppResources.MinutesAgoFormat), false, (int)Span.TotalMinutes];
				else if (Span.TotalDays < 1)
					TimeString = ServiceRef.Localizer[nameof(AppResources.HoursAgoFormat), false, (int)Span.TotalHours];
				else
					TimeString = Dt.ToString("m", LocalizationManager.Current.CurrentCulture);
				return TimeString;
				}
			}

		public string ReservedSuffix => this.accountEvent.Reserved == 0 ? string.Empty : "+" + NeuroAccessMaui.UI.Converters.MoneyToString.ToString(this.accountEvent.Reserved);

		public bool IsReserved => this.accountEvent.Reserved != 0;

		/// <summary>
		/// Opens transaction details popup.
		/// </summary>
		[RelayCommand]
		public async Task OpenDetailsAsync()
		{
			TransactionPopup Popup = new(this);
			await ServiceRef.PopupService.PushAsync(Popup);
		}
	}
}
