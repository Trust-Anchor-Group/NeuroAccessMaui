using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UI.Pages.Wallet.PaymentReceipt
{
	/// <summary>
	/// View model of the receipt shown after the user paid someone: who was paid, how much, the message and when.
	/// </summary>
	public partial class PaymentReceiptViewModel : BaseViewModel
	{
		private readonly EDaler.Transaction? transaction;

		/// <summary>
		/// Creates the view model of the receipt.
		/// </summary>
		/// <param name="Args">The payment, and the message sent with it.</param>
		public PaymentReceiptViewModel(PaymentReceiptNavigationArgs? Args)
			: base()
		{
			this.transaction = Args?.Transaction;
			this.Message = Args?.Message;
			this.RecipientName = this.transaction?.To?.Value ?? string.Empty;
		}

		/// <summary>
		/// The name of the one who was paid, or their address until the name is known.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SummaryText))]
		private string recipientName = string.Empty;

		/// <summary>
		/// The message sent with the payment, if any.
		/// </summary>
		public string? Message { get; }

		/// <summary>
		/// If a message was sent with the payment.
		/// </summary>
		public bool HasMessage => !string.IsNullOrEmpty(this.Message);

		/// <summary>
		/// The amount with its currency.
		/// </summary>
		public string AmountText => AmountFormat.FormatWithCurrency(this.transaction?.Amount ?? 0, this.transaction?.Currency?.Value,
			LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// The amount and who was paid, in one line.
		/// </summary>
		public string SummaryText => ServiceRef.Localizer[nameof(AppResources.WalletPaidSummary), this.AmountText, this.RecipientName].Value;

		/// <summary>
		/// When the payment was made.
		/// </summary>
		public string TimeText
		{
			get
			{
				if (this.transaction is null)
					return string.Empty;

				DateTime When = this.transaction.Processed == DateTime.MinValue ? this.transaction.Created : this.transaction.Processed;

				return WalletDateText.WithTime(WalletDateText.ToLocal(When), DateTime.Now, LocalizationManager.Current.CurrentCulture,
					ServiceRef.Localizer[nameof(AppResources.Today)].Value, ServiceRef.Localizer[nameof(AppResources.Yesterday)].Value);
			}
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			try
			{
				string? To = this.transaction?.To?.Value;

				if (!string.IsNullOrEmpty(To))
					this.RecipientName = await ContactInfo.GetFriendlyName(To);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Closes the receipt.
		/// </summary>
		[RelayCommand]
		private Task DoneAsync()
		{
			return this.GoBack();
		}
	}
}
