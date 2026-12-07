using System.Globalization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.UI.Pages.Wallet.Model;
using Waher.Networking.XMPP.StanzaErrors;

namespace NeuroAccessMaui.UI.Pages.Wallet
{
	/// <summary>
	/// Texts the wallet's pages share.
	/// </summary>
	public static class WalletTexts
	{
		/// <summary>
		/// The text of the error the eDaler client throws when the server answered a payment with something it couldn't read.
		/// </summary>
		private const string unreadableAnswer = "Unable to process eDaler URI.";

		/// <summary>
		/// An amount used in texts that show how to write an amount.
		/// </summary>
		private const decimal exampleAmount = 1250.50m;

		/// <summary>
		/// Says what is wrong with an amount the user typed, in the phone's language.
		/// </summary>
		/// <param name="Status">What the amount is like.</param>
		/// <param name="MaxDecimals">The number of decimals the amount may have.</param>
		/// <param name="Culture">The phone's language, which decides the separators the text names.</param>
		/// <returns>The text, or null when nothing is wrong or the field is empty.</returns>
		public static string? AmountProblem(AmountStatus Status, int MaxDecimals, CultureInfo Culture)
		{
			string Example = AmountFormat.Format(exampleAmount, Culture);

			return Status switch
			{
				AmountStatus.Invalid => ServiceRef.Localizer[nameof(AppResources.WalletAmountInvalid), Example].Value,
				AmountStatus.WrongSeparator => SeparatorProblem(Culture, Example),
				AmountStatus.BadFormat => ServiceRef.Localizer[nameof(AppResources.WalletAmountBadFormat), Example].Value,
				AmountStatus.NotPositive => ServiceRef.Localizer[nameof(AppResources.WalletAmountNotPositive)].Value,
				AmountStatus.TooManyDecimals => ServiceRef.Localizer[nameof(AppResources.WalletAmountTooManyDecimals), MaxDecimals].Value,
				AmountStatus.MoreThanAvailable => ServiceRef.Localizer[nameof(AppResources.WalletAmountTooMuch)].Value,
				_ => null
			};
		}

		/// <summary>
		/// Says which decimal separator to use, by name, when the user typed one the language doesn't use.
		/// </summary>
		/// <param name="Culture">The phone's language.</param>
		/// <param name="Example">An amount written in the language.</param>
		/// <returns>The text.</returns>
		private static string SeparatorProblem(CultureInfo Culture, string Example)
		{
			string? Key = Culture.NumberFormat.NumberDecimalSeparator switch
			{
				"," => nameof(AppResources.WalletAmountUseComma),
				"." => nameof(AppResources.WalletAmountUsePoint),
				_ => null
			};

			return ServiceRef.Localizer[Key ?? nameof(AppResources.WalletAmountBadFormat), Example].Value;
		}

		/// <summary>
		/// Says in plain words why the server or a payment service turned down a request.
		/// </summary>
		/// <param name="Problem">The reason.</param>
		/// <returns>The text, or null for a reason the app doesn't know.</returns>
		public static string? Problem(PaymentProblem Problem)
		{
			string? Key = Problem switch
			{
				PaymentProblem.NoApprovedId => nameof(AppResources.WalletNeedsId),
				PaymentProblem.IdLacksCountry => nameof(AppResources.WalletIdNeedsCountry),
				PaymentProblem.AccountDisabled => nameof(AppResources.WalletAccountDisabled),
				PaymentProblem.Expired => nameof(AppResources.WalletCodeExpired),
				PaymentProblem.AlreadyUsed => nameof(AppResources.WalletCodeAlreadyUsed),
				PaymentProblem.NotEnoughMoney => nameof(AppResources.WalletNotEnoughMoney),
				PaymentProblem.Cancelled => nameof(AppResources.WalletPaymentCancelled),
				_ => null
			};

			return Key is null ? null : ServiceRef.Localizer[Key].Value;
		}

		/// <summary>
		/// Tells why the server or a payment service turned down a request, from the exception it caused.
		/// </summary>
		/// <param name="Ex">The exception.</param>
		/// <param name="Context">What the user was doing, which decides the reasons that fit.</param>
		/// <returns>The reason, or <see cref="PaymentProblem.Unknown"/>.</returns>
		public static PaymentProblem ProblemOf(Exception Ex, PaymentContext Context)
		{
			Exception? Current = Ex;

			while (Current is not null)
			{
				PaymentProblem Problem = PaymentProblems.Classify(Current.Message, Context);

				// The server turned the account off while the session stayed open. The app shows that everywhere.
				if (Problem == PaymentProblem.AccountDisabled)
					_ = ServiceRef.XmppService.NoteAccountTurnedOffAsync(Current.Message);

				if (Problem != PaymentProblem.Unknown)
					return Problem;

				Current = Current.InnerException;
			}

			return PaymentProblem.Unknown;
		}

		/// <summary>
		/// Tells if a payment may have gone through even though the app got an error: when the server didn't answer in time,
		/// or answered in a way the app couldn't read.
		/// </summary>
		/// <param name="Ex">The exception.</param>
		/// <returns>If the app can't tell whether the payment went through.</returns>
		public static bool OutcomeUnknown(Exception Ex)
		{
			if (ExceptionMessages.MayHaveGoneThrough(Ex))
				return true;

			// The server took the payment, but its answer couldn't be read.
			for (Exception? Current = Ex; Current is not null; Current = Current.InnerException)
			{
				if (Current.GetType() == typeof(Exception) &&
					string.Equals(Current.Message.Trim(), unreadableAnswer, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>
		/// Gives the reason the server or a payment service gave in its own words, when the exception carries one. An error
		/// of the app or the network carries none; it is shown as an error message instead.
		/// </summary>
		/// <param name="Ex">The exception.</param>
		/// <returns>The server's reason, or null.</returns>
		public static string? ServerTextOf(Exception Ex)
		{
			Exception? Current = Ex;

			while (Current is not null)
			{
				// A refused request comes as a stanza error, and a failed payment as a plain exception with the service's text.
				if (Current is StanzaExceptionException || Current.GetType() == typeof(Exception))
				{
					string? Reason = PaymentProblems.ServerReason(Current.Message);
					if (Reason is not null)
						return Reason;
				}

				Current = Current.InnerException;
			}

			return null;
		}
	}
}
