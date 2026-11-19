using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Wallet.PaymentReceipt
{
	/// <summary>
	/// Navigation arguments of the receipt of a payment the user made.
	/// </summary>
	public class PaymentReceiptNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates empty arguments, as required by the navigation service.
		/// </summary>
		public PaymentReceiptNavigationArgs()
		{
		}

		/// <summary>
		/// Creates arguments for the receipt of a payment.
		/// </summary>
		/// <param name="Transaction">The payment, as the server processed it.</param>
		/// <param name="Message">The message the user sent with the payment, if any.</param>
		public PaymentReceiptNavigationArgs(EDaler.Transaction Transaction, string? Message)
		{
			this.Transaction = Transaction;
			this.Message = Message;
		}

		/// <summary>
		/// The payment, as the server processed it.
		/// </summary>
		public EDaler.Transaction? Transaction { get; }

		/// <summary>
		/// The message the user sent with the payment, if any.
		/// </summary>
		public string? Message { get; }
	}
}
