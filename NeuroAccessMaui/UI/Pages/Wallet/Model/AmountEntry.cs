using System.Globalization;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Reads and checks an amount of money the user types, strictly in the app's culture.
	/// </summary>
	/// <remarks>
	/// <para>The text is read by <see cref="StrictNumber"/>: the culture decides the decimal separator, the thousands
	/// separator and the grouping, and text that doesn't fit the culture is refused, never read another way. An amount has
	/// no sign.</para>
	/// <para>The number of decimals allowed follows the amounts already known, see <see cref="DecimalsFor"/>.</para>
	/// </remarks>
	public static class AmountEntry
	{
		/// <summary>
		/// The number of decimals an amount may have when no amount in the wallet has more, as for most currencies.
		/// </summary>
		public const int DefaultMaxDecimals = 2;

		/// <summary>
		/// Checks an amount the user typed.
		/// </summary>
		/// <param name="Text">The text in the amount field.</param>
		/// <param name="Culture">The app's culture, which decides the separators.</param>
		/// <param name="Available">The most the amount may be, or null when there is no upper limit.</param>
		/// <param name="MaxDecimals">The number of decimals the amount may have.</param>
		/// <returns>The amount and what it is like.</returns>
		public static AmountCheck Check(string? Text, CultureInfo Culture, decimal? Available = null, int MaxDecimals = DefaultMaxDecimals)
		{
			NumberReading Reading = StrictNumber.Read(Text, Culture, false);

			AmountStatus? Problem = Reading.Status switch
			{
				NumberReadingStatus.Empty => AmountStatus.Empty,
				NumberReadingStatus.Invalid => AmountStatus.Invalid,
				NumberReadingStatus.WrongSeparator => AmountStatus.WrongSeparator,
				NumberReadingStatus.BadFormat => AmountStatus.BadFormat,
				_ => null
			};

			if (Problem.HasValue)
				return new AmountCheck(Problem.Value, 0);

			if (Reading.Decimals > MaxDecimals)
				return new AmountCheck(AmountStatus.TooManyDecimals, Reading.Value);

			if (Reading.Value <= 0)
				return new AmountCheck(AmountStatus.NotPositive, Reading.Value);

			if (Available.HasValue && Reading.Value > Available.Value)
				return new AmountCheck(AmountStatus.MoreThanAvailable, Reading.Value);

			return new AmountCheck(AmountStatus.Valid, Reading.Value);
		}

		/// <summary>
		/// Works out how many decimals an amount may have: as many as the amounts already known have, such as the balance,
		/// and at least <see cref="DefaultMaxDecimals"/>.
		/// </summary>
		/// <param name="Known">Amounts already known in the currency, such as the balance or a requested amount.</param>
		/// <returns>The number of decimals.</returns>
		public static int DecimalsFor(params decimal[] Known)
		{
			int Result = DefaultMaxDecimals;

			foreach (decimal Amount in Known)
			{
				int Decimals = DecimalsOf(Amount);
				if (Decimals > Result)
					Result = Decimals;
			}

			return Result;
		}

		/// <summary>
		/// Counts the decimals an amount has, not counting zeros at the end.
		/// </summary>
		/// <param name="Amount">The amount.</param>
		/// <returns>The number of decimals.</returns>
		public static int DecimalsOf(decimal Amount)
		{
			int Decimals = (decimal.GetBits(Amount)[3] >> 16) & 0xff;
			decimal Value = Math.Abs(Amount);

			while (Decimals > 0 && decimal.Remainder(Value * Pow10(Decimals - 1), 1) == 0)
				Decimals--;

			return Decimals;
		}

		/// <summary>
		/// Gives the calculator the amount in a field, in the form the calculator reads: digits and a point.
		/// </summary>
		/// <param name="Text">The text in the amount field.</param>
		/// <param name="Culture">The phone's language.</param>
		/// <returns>The amount for the calculator, or an empty string when the field has no amount.</returns>
		public static string ForCalculator(string? Text, CultureInfo Culture)
		{
			AmountCheck Result = Check(Text, Culture, null, int.MaxValue);

			return Result.Status is AmountStatus.Valid or AmountStatus.NotPositive
				? Result.Amount.ToString(CultureInfo.InvariantCulture)
				: string.Empty;
		}

		/// <summary>
		/// Turns the calculator's result, which is written with a point, into text for the amount field in the phone's
		/// language. A result that is not a number is passed on as it is, and is then refused like other text.
		/// </summary>
		/// <param name="Result">The calculator's result.</param>
		/// <param name="Culture">The phone's language.</param>
		/// <returns>The text for the amount field.</returns>
		public static string FromCalculator(string? Result, CultureInfo Culture)
		{
			if (string.IsNullOrWhiteSpace(Result))
				return string.Empty;

			if (decimal.TryParse(Result.Trim(), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
				out decimal Amount))
			{
				return AmountFormat.FormatForEntry(Amount, Culture);
			}

			return Result;
		}

		/// <summary>
		/// Gives ten to a power.
		/// </summary>
		/// <param name="Exponent">The power, from 0.</param>
		/// <returns>Ten to the power.</returns>
		private static decimal Pow10(int Exponent)
		{
			decimal Result = 1;

			for (int i = 0; i < Exponent; i++)
				Result *= 10;

			return Result;
		}
	}
}
