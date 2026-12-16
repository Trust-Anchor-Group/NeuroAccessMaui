using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// Reads a number the user typed or pasted, strictly as a culture writes numbers.
	/// </summary>
	/// <remarks>
	/// <para>The culture decides the decimal separator, the thousands separator and how digits are grouped: "1,250.50" in
	/// the United States, "1 250,50" in Sweden, "1.250,50" in Brazil and "1,00,000.50" in India. Thousands separators are
	/// optional, but where they are used they must group the digits as the culture does, and a first group can't start
	/// with zero. In a culture that groups with spaces, a normal space, a no-break space and a narrow no-break space are
	/// all read as that separator, and in one that groups with an apostrophe, both apostrophes are.</para>
	/// <para>Text that doesn't fit the culture is refused, never read another way: "1.250,50", "1,25" and "0,250" in the
	/// United States, or "1.5" in Sweden. A point or comma the culture doesn't use gets its own status, so the user can be
	/// told which separator to use. Text around the number is trimmed; letters, currency signs and other symbols are
	/// refused.</para>
	/// </remarks>
	public static class StrictNumber
	{
		/// <summary>
		/// Reads a text as a number.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Culture">The culture, which decides the separators and the grouping.</param>
		/// <param name="AllowSign">If the number may start with a minus or plus sign.</param>
		/// <returns>The number and what the text is.</returns>
		public static NumberReading Read(string? Text, CultureInfo Culture, bool AllowSign)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return new NumberReading(NumberReadingStatus.Empty, 0, 0);

			NumberFormatInfo Numbers = Culture.NumberFormat;
			string Body = Text.Trim();
			bool Negative = false;

			if (AllowSign)
			{
				int SignLength = SignLengthOf(Body, Numbers, out Negative);
				Body = Body[SignLength..];
			}

			char DecimalSeparator = Numbers.NumberDecimalSeparator.Length > 0 ? Numbers.NumberDecimalSeparator[0] : '.';
			string GroupSeparator = Numbers.NumberGroupSeparator;
			NumberReadingStatus? Problem = CheckCharacters(Body, DecimalSeparator, GroupSeparator);
			if (Problem.HasValue)
				return new NumberReading(Problem.Value, 0, 0);

			int DecimalIndex = Body.IndexOf(DecimalSeparator);
			if (DecimalIndex >= 0 && Body.IndexOf(DecimalSeparator, DecimalIndex + 1) >= 0)
				return new NumberReading(NumberReadingStatus.BadFormat, 0, 0);

			string IntegerPart = DecimalIndex >= 0 ? Body[..DecimalIndex] : Body;
			string FractionPart = DecimalIndex >= 0 ? Body[(DecimalIndex + 1)..] : string.Empty;

			if (!AllDigits(FractionPart))
				return new NumberReading(NumberReadingStatus.BadFormat, 0, 0);

			string? IntegerDigits = UngroupedDigits(IntegerPart, GroupSeparator, Numbers.NumberGroupSizes);
			if (IntegerDigits is null)
				return new NumberReading(NumberReadingStatus.BadFormat, 0, 0);

			if (IntegerDigits.Length == 0 && FractionPart.Length == 0)
				return new NumberReading(NumberReadingStatus.Invalid, 0, 0);

			// A decimal holds 28 significant digits; more would be rounded into a different number than the one shown.
			if (IntegerDigits.TrimStart('0').Length + FractionPart.Length > 28)
				return new NumberReading(NumberReadingStatus.Invalid, 0, 0);

			string Normalized = (IntegerDigits.Length == 0 ? "0" : IntegerDigits) +
				(FractionPart.Length == 0 ? string.Empty : "." + FractionPart);

			if (!decimal.TryParse(Normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal Value))
				return new NumberReading(NumberReadingStatus.Invalid, 0, 0);

			return new NumberReading(NumberReadingStatus.Number, Negative ? -Value : Value, FractionPart.Length);
		}

		/// <summary>
		/// Finds a sign at the start of a text: a minus or plus sign, as typed or as the culture writes it.
		/// </summary>
		/// <param name="Text">The trimmed text.</param>
		/// <param name="Numbers">The culture's number format.</param>
		/// <param name="Negative">If the sign is a minus sign.</param>
		/// <returns>The length of the sign, or zero when there is none.</returns>
		private static int SignLengthOf(string Text, NumberFormatInfo Numbers, out bool Negative)
		{
			Negative = false;

			foreach (string Sign in new[] { "-", Numbers.NegativeSign })
			{
				if (Sign.Length > 0 && Text.StartsWith(Sign, StringComparison.Ordinal))
				{
					Negative = true;
					return Sign.Length;
				}
			}

			foreach (string Sign in new[] { "+", Numbers.PositiveSign })
			{
				if (Sign.Length > 0 && Text.StartsWith(Sign, StringComparison.Ordinal))
					return Sign.Length;
			}

			return 0;
		}

		/// <summary>
		/// Checks that a text has only digits and separators, and says which kind of character is wrong if not.
		/// </summary>
		/// <param name="Text">The text, without sign.</param>
		/// <param name="DecimalSeparator">The culture's decimal separator.</param>
		/// <param name="GroupSeparator">The culture's thousands separator.</param>
		/// <returns>The problem, or null when every character can be part of a number.</returns>
		private static NumberReadingStatus? CheckCharacters(string Text, char DecimalSeparator, string GroupSeparator)
		{
			bool HasForeignSeparator = false;
			bool HasForeignSpace = false;

			foreach (char Character in Text)
			{
				if (IsDigit(Character) || Character == DecimalSeparator || IsGroupSeparator(Character, GroupSeparator))
					continue;

				if (Character == '.' || Character == ',')
					HasForeignSeparator = true;
				else if (IsSpace(Character) || IsApostrophe(Character))
					HasForeignSpace = true;
				else
					return NumberReadingStatus.Invalid;
			}

			if (HasForeignSeparator)
				return NumberReadingStatus.WrongSeparator;

			if (HasForeignSpace)
				return NumberReadingStatus.BadFormat;

			return null;
		}

		/// <summary>
		/// If a character is one of the ASCII digits.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>True for 0 to 9.</returns>
		private static bool IsDigit(char Character)
		{
			return Character >= '0' && Character <= '9';
		}

		/// <summary>
		/// If a character is a space of a kind used to group thousands.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>True for a normal space, a no-break space and a narrow no-break space.</returns>
		private static bool IsSpace(char Character)
		{
			return Character == ' ' || Character == '\u00A0' || Character == '\u202F';
		}

		/// <summary>
		/// If a character is an apostrophe of a kind used to group thousands.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>True for a typewriter apostrophe and a typographic one.</returns>
		private static bool IsApostrophe(char Character)
		{
			return Character == '\'' || Character == '\u2019';
		}

		/// <summary>
		/// If a character is the culture's thousands separator. A culture that groups with a space takes any of the spaces,
		/// and one that groups with an apostrophe takes either apostrophe, since the keyboard may type the other one.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <param name="GroupSeparator">The culture's thousands separator.</param>
		/// <returns>True for the thousands separator.</returns>
		private static bool IsGroupSeparator(char Character, string GroupSeparator)
		{
			if (GroupSeparator.Length != 1)
				return false;

			char Separator = GroupSeparator[0];

			if (IsSpace(Separator) || char.IsWhiteSpace(Separator))
				return IsSpace(Character);

			if (IsApostrophe(Separator))
				return IsApostrophe(Character);

			return Character == Separator;
		}

		/// <summary>
		/// If a text has only digits. An empty text has.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>True if every character is a digit.</returns>
		private static bool AllDigits(string Text)
		{
			foreach (char Character in Text)
			{
				if (!IsDigit(Character))
					return false;
			}

			return true;
		}

		/// <summary>
		/// Takes the thousands separators out of the whole part of a number, checking that they group the digits as the
		/// culture does. The group sizes count from the decimal separator, and the last size repeats; a size of zero means
		/// the digits before it aren't grouped.
		/// </summary>
		/// <param name="IntegerPart">The whole part, before any decimal separator.</param>
		/// <param name="GroupSeparator">The culture's thousands separator.</param>
		/// <param name="GroupSizes">The culture's group sizes, such as 3 in most cultures, or 3 and 2 in India.</param>
		/// <returns>The digits, or null when the separators are in the wrong places.</returns>
		private static string? UngroupedDigits(string IntegerPart, string GroupSeparator, int[] GroupSizes)
		{
			List<string> Groups = [];
			StringBuilder Current = new();

			foreach (char Character in IntegerPart)
			{
				if (IsGroupSeparator(Character, GroupSeparator))
				{
					Groups.Add(Current.ToString());
					Current.Clear();
				}
				else
					Current.Append(Character);
			}

			Groups.Add(Current.ToString());

			if (Groups.Count == 1)
				return Groups[0];

			// No culture writes a number with a first group such as "0,250": someone used to the other separators means 0.25.
			if (Groups[0].StartsWith('0'))
				return null;

			int SizeIndex = 0;
			int Size = GroupSizes.Length > 0 ? GroupSizes[0] : 0;

			for (int i = Groups.Count - 1; i > 0; i--)
			{
				if (Size <= 0 || Groups[i].Length != Size)
					return null;

				if (SizeIndex < GroupSizes.Length - 1)
					Size = GroupSizes[++SizeIndex];
			}

			int FirstLength = Groups[0].Length;
			if (FirstLength < 1 || (Size > 0 && FirstLength > Size))
				return null;

			return string.Concat(Groups);
		}
	}
}
