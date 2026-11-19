using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UI.Pages.Wallet
{
	/// <summary>
	/// Texts the wallet's pages share.
	/// </summary>
	public static class WalletTexts
	{
		/// <summary>
		/// Says what is wrong with an amount the user typed.
		/// </summary>
		/// <param name="Status">What the amount is like.</param>
		/// <param name="MaxDecimals">The number of decimals the amount may have.</param>
		/// <returns>The text, or null when nothing is wrong or the field is empty.</returns>
		public static string? AmountProblem(AmountStatus Status, int MaxDecimals)
		{
			string? Key = Status switch
			{
				AmountStatus.Invalid => nameof(AppResources.WalletAmountInvalid),
				AmountStatus.NotPositive => nameof(AppResources.WalletAmountNotPositive),
				AmountStatus.TooManyDecimals => nameof(AppResources.WalletAmountTooManyDecimals),
				AmountStatus.MoreThanAvailable => nameof(AppResources.WalletAmountTooMuch),
				_ => null
			};

			if (Key is null)
				return null;

			if (Status == AmountStatus.TooManyDecimals)
				return ServiceRef.Localizer[Key, MaxDecimals].Value;

			return ServiceRef.Localizer[Key].Value;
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
		/// <returns>The reason, or <see cref="PaymentProblem.Unknown"/>.</returns>
		public static PaymentProblem ProblemOf(Exception Ex)
		{
			Exception? Current = Ex;

			while (Current is not null)
			{
				PaymentProblem Problem = PaymentProblems.Classify(Current.Message);
				if (Problem != PaymentProblem.Unknown)
					return Problem;

				Current = Current.InnerException;
			}

			return PaymentProblem.Unknown;
		}
	}
}
