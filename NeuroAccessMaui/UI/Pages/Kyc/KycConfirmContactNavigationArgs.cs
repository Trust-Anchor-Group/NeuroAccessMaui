using System.Threading.Tasks;
using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Navigation arguments for the page that confirms the phone number and the email address of an application for an ID
	/// with a code each, right before the application is sent (<see cref="KycConfirmContactPage"/>).
	/// </summary>
	public sealed class KycConfirmContactNavigationArgs : NavigationArgs
	{
		private readonly TaskCompletionSource<bool> confirmed = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>
		/// Creates empty arguments, as the navigation service requires. With them nothing is confirmed.
		/// </summary>
		public KycConfirmContactNavigationArgs()
			: this(string.Empty, string.Empty)
		{
		}

		/// <summary>
		/// Creates the arguments for the phone number and email address an application sends.
		/// </summary>
		/// <param name="Phone">The phone number the application sends, in international form, or an empty string when it
		/// sends none.</param>
		/// <param name="EMail">The email address the application sends, or an empty string when it sends none.</param>
		public KycConfirmContactNavigationArgs(string Phone, string EMail)
		{
			this.Phone = Phone?.Trim() ?? string.Empty;
			this.EMail = EMail?.Trim() ?? string.Empty;
		}

		/// <summary>
		/// The phone number the application sends, which the first code goes to, or an empty string.
		/// </summary>
		public string Phone { get; }

		/// <summary>
		/// The email address the application sends, which the second code goes to, or an empty string.
		/// </summary>
		public string EMail { get; }

		/// <summary>
		/// If the email address gets its code first, as when it is the detail the user changes. Otherwise the phone number does.
		/// </summary>
		public bool EMailFirst { get; init; }

		/// <summary>
		/// Completes with true once every code was accepted and kept, and with false when the user went back or the page
		/// closed before that.
		/// </summary>
		public Task<bool> Confirmed => this.confirmed.Task;

		/// <summary>
		/// Says how the confirmation ended. Only the first call counts.
		/// </summary>
		/// <param name="Value">If every code was accepted.</param>
		/// <returns>If this call ended the confirmation.</returns>
		public bool TrySetConfirmed(bool Value)
		{
			return this.confirmed.TrySetResult(Value);
		}
	}
}
