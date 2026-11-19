namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Tells from the server's error text why a request about money was turned down, so the app can say it in plain words.
	/// </summary>
	/// <remarks>
	/// The server and its payment services report errors as fixed English texts, such as "Account has no approved legal
	/// identity." for the lists of payment services, "eDaler transaction already processed." for a code that was used, and
	/// "Unable to buy eDaler: Payment has been cancelled." from a payment service. The texts are matched in lower case.
	/// Reasons about a code, that it expired or was used, are only read where a code is accepted or sent again: elsewhere
	/// the same words are about something else, such as a payment card that expired, and the server's own text is shown.
	/// </remarks>
	public static class PaymentProblems
	{
		/// <summary>
		/// Tells why a request was turned down.
		/// </summary>
		/// <param name="Message">The error text from the server, or null.</param>
		/// <param name="Context">What the user was doing.</param>
		/// <returns>The reason, or <see cref="PaymentProblem.Unknown"/>.</returns>
		public static PaymentProblem Classify(string? Message, PaymentContext Context)
		{
			if (string.IsNullOrWhiteSpace(Message))
				return PaymentProblem.Unknown;

			string Text = Message.ToLowerInvariant();

			if (Text.Contains("no approved legal identity", StringComparison.Ordinal))
				return PaymentProblem.NoApprovedId;

			if (Text.Contains("lacks country", StringComparison.Ordinal))
				return PaymentProblem.IdLacksCountry;

			if (Text.Contains("account has been disabled", StringComparison.Ordinal))
				return PaymentProblem.AccountDisabled;

			if (Text.Contains("lacks funds", StringComparison.Ordinal))
				return PaymentProblem.NotEnoughMoney;

			if (Context == PaymentContext.Code)
			{
				if (Text.Contains("already processed", StringComparison.Ordinal))
					return PaymentProblem.AlreadyUsed;

				if (Text.Contains("expired", StringComparison.Ordinal))
					return PaymentProblem.Expired;
			}

			if (Context == PaymentContext.Service &&
				(Text.Contains("cancelled", StringComparison.Ordinal) || Text.Contains("canceled", StringComparison.Ordinal)))
			{
				return PaymentProblem.Cancelled;
			}

			return PaymentProblem.Unknown;
		}

		/// <summary>
		/// If the user needs an approved ID with a country before payment services can be used.
		/// </summary>
		/// <param name="Problem">The reason.</param>
		/// <returns>True when getting or completing an ID solves the problem.</returns>
		public static bool NeedsId(PaymentProblem Problem)
		{
			return Problem is PaymentProblem.NoApprovedId or PaymentProblem.IdLacksCountry;
		}

		/// <summary>
		/// If a reason is about the user's ID or account, rather than about one request.
		/// </summary>
		/// <param name="Problem">The reason.</param>
		/// <returns>True for a missing ID, an ID without a country, or a disabled account.</returns>
		public static bool IsAccessProblem(PaymentProblem Problem)
		{
			return Problem is PaymentProblem.NoApprovedId or PaymentProblem.IdLacksCountry or PaymentProblem.AccountDisabled;
		}

		/// <summary>
		/// Gives the server's own reason, without the server's opening words such as "Unable to buy eDaler: ", which only say
		/// what failed.
		/// </summary>
		/// <param name="Message">The error text from the server, or null.</param>
		/// <returns>The reason, or null when there is none.</returns>
		public static string? ServerReason(string? Message)
		{
			if (string.IsNullOrWhiteSpace(Message))
				return null;

			string Text = Message.Trim();

			if (Text.StartsWith("Unable to ", StringComparison.OrdinalIgnoreCase))
			{
				int Colon = Text.IndexOf(": ", StringComparison.Ordinal);
				if (Colon > 0 && Colon + 2 < Text.Length)
					Text = Text[(Colon + 2)..].Trim();
			}

			return Text.Length == 0 ? null : Text;
		}
	}
}
