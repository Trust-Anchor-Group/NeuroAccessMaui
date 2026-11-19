using EDaler.Uris;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Pages.Wallet.MyWallet.ObjectModels;

namespace NeuroAccessMaui.UI.Pages.Wallet
{
	/// <summary>
	/// Holds navigation parameters specific to eDaler URIs.
	/// </summary>
	public class EDalerUriNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates a new instance of the <see cref="EDalerUriNavigationArgs"/> class.
		/// </summary>
		public EDalerUriNavigationArgs()
		{
		}

		/// <summary>
		/// Creates arguments for a payment code the user made that can't be read as a code any more, because it has expired.
		/// The page is shown from what the phone keeps about the payment.
		/// </summary>
		/// <param name="PendingPayment">The payment code waiting to be picked up.</param>
		public EDalerUriNavigationArgs(PendingPaymentItem PendingPayment)
		{
			this.PendingPayment = PendingPayment;
			this.FriendlyName = PendingPayment.FriendlyName;
		}

		/// <summary>
		/// Creates a new instance of the <see cref="EDalerUriNavigationArgs"/> class.
		/// </summary>
		/// <param name="Uri">Parsed edaler URI.</param>
		public EDalerUriNavigationArgs(EDalerUri Uri)
			: this(Uri, string.Empty)
		{
		}

		/// <summary>
		/// Creates a new instance of the <see cref="EDalerUriNavigationArgs"/> class.
		/// </summary>
		/// <param name="Uri">Parsed edaler URI.</param>
		/// <param name="FriendlyName">Optional Friendly Name associated with URI</param>
		public EDalerUriNavigationArgs(EDalerUri Uri, string FriendlyName)
			: this(Uri, FriendlyName, null)
		{
		}

		/// <summary>
		/// Creates a new instance of the <see cref="EDalerUriNavigationArgs"/> class.
		/// </summary>
		/// <param name="Uri">Parsed edaler URI.</param>
		/// <param name="FriendlyName">Optional Friendly Name associated with URI</param>
		/// <param name="UriToSend">Task Completion Source in case the URI being built is to be returned to the parent page.</param>
		public EDalerUriNavigationArgs(EDalerUri Uri, string FriendlyName, TaskCompletionSource<string?>? UriToSend)
		{
			this.Uri = Uri;
			this.FriendlyName = FriendlyName;
			this.UriToSend = UriToSend;
		}

		/// <summary>
		/// Creates a new instance of the <see cref="EDalerUriNavigationArgs"/> class.
		/// </summary>
		/// <param name="Uri">Parsed edaler URI.</param>
		/// <param name="FriendlyName">Optional Friendly Name associated with URI</param>
		/// <param name="UriToSend">Task Completion Source in case the URI being built is to be returned to the parent page.</param>
		public EDalerUriNavigationArgs(EDalerUri Uri, string FriendlyName, TaskCompletionSource<string?>? UriToSend, TaskCompletionSource<string?>? MessageToSend)
		{
			this.Uri = Uri;
			this.FriendlyName = FriendlyName;
			this.UriToSend = UriToSend;
			this.MessageToSend = MessageToSend;
		}

		/// <summary>
		/// The edaler URI
		/// </summary>
		public EDalerUri? Uri { get; }

		/// <summary>
		/// Optional Friendly Name associated with URI
		/// </summary>
		public string? FriendlyName { get; }

		/// <summary>
		/// Task Completion Source in case the URI being built is to be returned to the parent page.
		/// </summary>
		public TaskCompletionSource<string?>? UriToSend { get; }

		/// <summary>
		/// Task Completion Source in case a message being sent is to be returned to the parent page.
		/// </summary>
		public TaskCompletionSource<string?>? MessageToSend { get; }

		/// <summary>
		/// A payment code the user made, shown from what the phone keeps about it, when <see cref="Uri"/> is null.
		/// </summary>
		public PendingPaymentItem? PendingPayment { get; }
	}
}
