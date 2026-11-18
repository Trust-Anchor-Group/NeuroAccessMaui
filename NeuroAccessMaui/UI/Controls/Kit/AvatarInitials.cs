using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// Makes the initials shown on an avatar from a name.
	/// </summary>
	public static class AvatarInitials
	{
		private const int maxInitials = 2;

		/// <summary>
		/// The initials of a name: the first letter or digit of each of its first two words that have one, in upper case.
		/// </summary>
		/// <param name="Name">The name, such as "Elin Berg".</param>
		/// <returns>The initials, such as "EB", or an empty string if the name has no letters or digits.</returns>
		/// <remarks>
		/// Words are split on white space. A letter made of more than one character, such as one outside the basic plane or
		/// with a combining accent, is kept whole.
		/// </remarks>
		public static string From(string? Name)
		{
			if (string.IsNullOrWhiteSpace(Name))
				return string.Empty;

			StringBuilder Result = new();
			int Count = 0;

			foreach (string Word in Name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
			{
				string? First = FirstLetterOrDigit(Word);
				if (First is null)
					continue;

				Result.Append(First.ToUpper(CultureInfo.CurrentCulture));

				if (++Count == maxInitials)
					break;
			}

			return Result.ToString();
		}

		/// <summary>
		/// The first text element of a word that starts with a letter or digit.
		/// </summary>
		/// <param name="Word">The word.</param>
		/// <returns>The text element, or null if the word has none.</returns>
		private static string? FirstLetterOrDigit(string Word)
		{
			TextElementEnumerator Elements = StringInfo.GetTextElementEnumerator(Word);

			while (Elements.MoveNext())
			{
				string Element = Elements.GetTextElement();

				if (char.IsLetterOrDigit(Element, 0))
					return Element;
			}

			return null;
		}
	}
}
