using System.Text;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Cleans the line that says what the user confirms, such as "Send 1 250,50 EUR to Alice", before it is shown on the PIN
	/// sheet and the phone's fingerprint or face prompt. The line can hold an amount and a name from someone else, so it must
	/// read exactly as it is stored, on one line, and never so long that the important part falls off.
	/// </summary>
	/// <remarks>
	/// Control characters, and line and paragraph separators, become spaces. Characters that override or isolate the direction
	/// of text (U+202A to U+202E and U+2066 to U+2069) are removed, so a name cannot make an amount or another name read
	/// backwards. Runs of white space become one space. A line longer than <see cref="MaxLength"/> characters is cut, never in
	/// the middle of a character, and ends with an ellipsis (U+2026).
	/// </remarks>
	public static class ConfirmationDetails
	{
		/// <summary>
		/// The longest line shown, in UTF-16 code units, the ending ellipsis included. An amount and a recipient's name fit with
		/// room to spare, and the line still fits the prompt without hiding its buttons.
		/// </summary>
		public const int MaxLength = 160;

		/// <summary>
		/// The character that ends a line that was cut: the horizontal ellipsis, U+2026.
		/// </summary>
		public const char Ellipsis = (char)0x2026;

		private const char lineSeparator = (char)0x2028;
		private const char paragraphSeparator = (char)0x2029;
		private const char firstEmbeddingOrOverride = (char)0x202A;
		private const char lastEmbeddingOrOverride = (char)0x202E;
		private const char firstIsolate = (char)0x2066;
		private const char lastIsolate = (char)0x2069;

		/// <summary>
		/// Cleans a line that says what the user confirms.
		/// </summary>
		/// <param name="Details">The line, as the caller wrote it, or null.</param>
		/// <returns>The line to show, or null when nothing is left to show.</returns>
		public static string? Clean(string? Details)
		{
			if (string.IsNullOrEmpty(Details))
				return null;

			StringBuilder Result = new(Details.Length);
			bool PendingSpace = false;

			foreach (char Character in Details)
			{
				if (IsDirectionControl(Character))
					continue;

				if (char.IsWhiteSpace(Character) || char.IsControl(Character) || Character is lineSeparator or paragraphSeparator)
				{
					PendingSpace = Result.Length > 0;
					continue;
				}

				if (PendingSpace)
				{
					Result.Append(' ');
					PendingSpace = false;
				}

				Result.Append(Character);
			}

			if (Result.Length == 0)
				return null;

			if (Result.Length > MaxLength)
			{
				int Cut = MaxLength - 1;

				// A character made of two code units is never split.
				if (char.IsHighSurrogate(Result[Cut - 1]))
					Cut--;

				Result.Length = Cut;
				Result.Append(Ellipsis);
			}

			return Result.ToString();
		}

		/// <summary>
		/// Gets if a character overrides or isolates the direction of the text that follows it.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If it is one of U+202A to U+202E, or U+2066 to U+2069.</returns>
		private static bool IsDirectionControl(char Character)
		{
			return Character is (>= firstEmbeddingOrOverride and <= lastEmbeddingOrOverride) or (>= firstIsolate and <= lastIsolate);
		}
	}
}
