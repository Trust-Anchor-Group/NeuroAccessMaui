using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Reads and checks an amount of money the user types.
	/// </summary>
	/// <remarks>
	/// Both a point and a comma are read as the decimal separator, whatever the phone's language, since the number keyboard
	/// offers the one of the language and people type the one they are used to. Spaces are ignored, so "1 250.50" is read
	/// as 1250.50. Group separators other than spaces are not accepted: "1,250.50" has two separators and is invalid, and
	/// "1,250" has three decimals, more than most currencies use, so neither is read as a different amount than meant.
	/// The number of decimals allowed follows the amounts already known, see <see cref="DecimalsFor"/>.
	/// </remarks>
	public static class AmountEntry
	{
		/// <summary>
		/// The number of decimals an amount may have when no amount in the wallet has more, as for most currencies.
		/// </summary>
		public const int DefaultMaxDecimals = 2;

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

		/// <summary>
		/// Checks an amount the user typed.
		/// </summary>
		/// <param name="Text">The text in the amount field.</param>
		/// <param name="Available">The most the amount may be, or null when there is no upper limit.</param>
		/// <param name="MaxDecimals">The number of decimals the amount may have.</param>
		/// <returns>The amount and what it is like.</returns>
		public static AmountCheck Check(string? Text, decimal? Available, int MaxDecimals = DefaultMaxDecimals)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return new AmountCheck(AmountStatus.Empty, 0);

			StringBuilder Normalized = new();
			bool HasDigit = false;
			bool HasSeparator = false;
			int Decimals = 0;

			foreach (char Character in Text)
			{
				if (char.IsWhiteSpace(Character))
					continue;

				if (Character >= '0' && Character <= '9')
				{
					Normalized.Append(Character);
					HasDigit = true;

					if (HasSeparator)
						Decimals++;
				}
				else if (Character == '.' || Character == ',')
				{
					if (HasSeparator)
						return new AmountCheck(AmountStatus.Invalid, 0);

					HasSeparator = true;
					Normalized.Append('.');
				}
				else
					return new AmountCheck(AmountStatus.Invalid, 0);
			}

			if (!HasDigit)
				return new AmountCheck(AmountStatus.Invalid, 0);

			if (!decimal.TryParse(Normalized.ToString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal Amount))
				return new AmountCheck(AmountStatus.Invalid, 0);

			if (Decimals > MaxDecimals)
				return new AmountCheck(AmountStatus.TooManyDecimals, Amount);

			if (Amount <= 0)
				return new AmountCheck(AmountStatus.NotPositive, Amount);

			if (Available.HasValue && Amount > Available.Value)
				return new AmountCheck(AmountStatus.MoreThanAvailable, Amount);

			return new AmountCheck(AmountStatus.Valid, Amount);
		}
	}
}
