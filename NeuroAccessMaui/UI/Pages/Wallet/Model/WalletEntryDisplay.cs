using System.Globalization;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Decides how a payment, a payment waiting to be picked up and a payment code are shown: their state, tint and signed
	/// amount.
	/// </summary>
	/// <remarks>
	/// Payment codes and payments waiting to be picked up expire at a date, not at a time of day. A code is valid until that
	/// date starts: from midnight at the start of the date, the code reader refuses it, and so does the server.
	/// </remarks>
	public static class WalletEntryDisplay
	{
		/// <summary>
		/// The state of a payment the user made that is waiting to be picked up.
		/// </summary>
		/// <param name="Expires">The date the payment expires.</param>
		/// <param name="Now">The current local time.</param>
		/// <returns><see cref="WalletEntryState.Waiting"/>, or <see cref="WalletEntryState.Expired"/> once the date has
		/// started.</returns>
		public static WalletEntryState ForPendingPayment(DateTime Expires, DateTime Now)
		{
			return HasExpired(Expires, Now) ? WalletEntryState.Expired : WalletEntryState.Waiting;
		}

		/// <summary>
		/// The state of an event in the wallet's history, from how it changed the balance.
		/// </summary>
		/// <param name="Change">The change of the balance.</param>
		/// <returns>If money came in, went out, or the balance did not change.</returns>
		public static WalletEntryState ForAccountEvent(decimal Change)
		{
			if (Change > 0)
				return WalletEntryState.Received;
			else if (Change < 0)
				return WalletEntryState.Sent;
			else
				return WalletEntryState.Unchanged;
		}

		/// <summary>
		/// If a payment code someone gave the user can be accepted now.
		/// </summary>
		/// <param name="Expires">The date the code expires.</param>
		/// <param name="Now">The current local time.</param>
		/// <param name="IsConnected">If the phone is connected to the server.</param>
		/// <returns>The state. An expired code stays expired when the phone is offline.</returns>
		public static PaymentCodeState ForPaymentCode(DateTime Expires, DateTime Now, bool IsConnected)
		{
			if (HasExpired(Expires, Now))
				return PaymentCodeState.Expired;
			else if (!IsConnected)
				return PaymentCodeState.Offline;
			else
				return PaymentCodeState.Ready;
		}

		/// <summary>
		/// If something that expires at a date has expired.
		/// </summary>
		/// <param name="Expires">The date it expires.</param>
		/// <param name="Now">The current local time.</param>
		/// <returns>True once the date has started.</returns>
		public static bool HasExpired(DateTime Expires, DateTime Now)
		{
			return Now >= Expires.Date;
		}

		/// <summary>
		/// The tint of an entry's icon tile and status chip.
		/// </summary>
		/// <param name="State">The entry's state.</param>
		/// <returns>Blue while waiting, orange when expired, teal for money in, and grey for money out.</returns>
		public static Tint TintOf(WalletEntryState State)
		{
			return State switch
			{
				WalletEntryState.Waiting => Tint.Blue,
				WalletEntryState.Expired => Tint.Orange,
				WalletEntryState.Received => Tint.Teal,
				_ => Tint.Grey
			};
		}

		/// <summary>
		/// If an entry is money that came into the wallet.
		/// </summary>
		/// <param name="State">The entry's state.</param>
		/// <returns>True for money in.</returns>
		public static bool IsIncoming(WalletEntryState State)
		{
			return State == WalletEntryState.Received;
		}

		/// <summary>
		/// The amount of an entry with its sign. A payment waiting to be picked up, or one that expired, is money the user
		/// sent, so it has a minus sign.
		/// </summary>
		/// <param name="State">The entry's state.</param>
		/// <param name="Amount">The amount, or the change of the balance for an event in the history.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <returns>The signed amount, such as "+250.00" or "-120.00".</returns>
		public static string SignedAmountOf(WalletEntryState State, decimal Amount, CultureInfo Culture)
		{
			return State switch
			{
				WalletEntryState.Waiting or WalletEntryState.Expired => AmountFormat.FormatSigned(-Math.Abs(Amount), Culture),
				_ => AmountFormat.FormatSigned(Amount, Culture)
			};
		}
	}
}
