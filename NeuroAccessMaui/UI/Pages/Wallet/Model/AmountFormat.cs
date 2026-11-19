using System.Globalization;

namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Writes amounts of money the way the wallet shows them: grouped thousands and at least two decimals, in the phone's
	/// language.
	/// </summary>
	public static class AmountFormat
	{
		/// <summary>
		/// Two decimals always, and up to ten when the amount has more, so no part of an amount is hidden by rounding.
		/// </summary>
		private const string pattern = "#,##0.00##########################";

		/// <summary>
		/// Writes an amount, without a sign.
		/// </summary>
		/// <param name="Amount">The amount. A negative amount is written without its sign.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <returns>The amount, such as "1,250.00".</returns>
		public static string Format(decimal Amount, CultureInfo Culture)
		{
			return Math.Abs(Amount).ToString(pattern, Culture);
		}

		/// <summary>
		/// Writes an amount followed by its currency.
		/// </summary>
		/// <param name="Amount">The amount. A negative amount is written without its sign.</param>
		/// <param name="Currency">The currency, or null or empty to leave it out.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <returns>The amount and currency, such as "1,250.00 TST".</returns>
		public static string FormatWithCurrency(decimal Amount, string? Currency, CultureInfo Culture)
		{
			string Text = Format(Amount, Culture);
			return string.IsNullOrEmpty(Currency) ? Text : Text + " " + Currency;
		}

		/// <summary>
		/// Writes a change of the balance with its sign, so money in and money out are told apart without colour.
		/// </summary>
		/// <param name="Change">The change: positive for money in, negative for money out.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <returns>The change, such as "+250.00" or "-45.00". Zero has no sign.</returns>
		public static string FormatSigned(decimal Change, CultureInfo Culture)
		{
			if (Change > 0)
				return Culture.NumberFormat.PositiveSign + Format(Change, Culture);
			else if (Change < 0)
				return Culture.NumberFormat.NegativeSign + Format(Change, Culture);
			else
				return Format(0, Culture);
		}

		/// <summary>
		/// Writes an amount so it can be put in an amount field: no thousands separators, the language's decimal separator,
		/// and only the decimals the amount has.
		/// </summary>
		/// <param name="Amount">The amount.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <returns>The amount, such as "1250.5" in English or "1250,5" in Swedish.</returns>
		public static string FormatForEntry(decimal Amount, CultureInfo Culture)
		{
			return Amount.ToString("0.############################", Culture);
		}
	}
}
