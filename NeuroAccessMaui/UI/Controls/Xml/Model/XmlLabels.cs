using System.Text;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Turns the names in XML into words for people: an element's or attribute's name into a label in sentence case, such
	/// as "Occurrence date time" for <c>occurrenceDateTime</c>, and a namespace into a short caption, such as
	/// "hl7.org/fhir" for <c>http://hl7.org/fhir</c>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class XmlLabels
	{
		/// <summary>
		/// The separator between the steps of a path, such as "Membership › Layout 2D".
		/// </summary>
		public const string PathSeparator = " › ";

		/// <summary>
		/// Makes a label of a local name: the name split into words where the case changes, before a run of digits, and at
		/// <c>-</c>, <c>_</c> and <c>.</c>, in sentence case. Runs of capitals are kept, so <c>ID</c> stays "ID",
		/// <c>TokenID</c> becomes "Token ID" and <c>Layout2D</c> becomes "Layout 2D".
		/// </summary>
		/// <param name="LocalName">The local name, without a prefix.</param>
		/// <returns>The label, or an empty string for an empty name.</returns>
		public static string FromName(string? LocalName)
		{
			if (string.IsNullOrEmpty(LocalName))
				return string.Empty;

			List<string> Words = SplitWords(LocalName);
			StringBuilder Label = new();

			for (int i = 0; i < Words.Count; i++)
			{
				string Word = Words[i];

				if (i > 0)
					Label.Append(' ');

				if (KeepsCase(Word))
					Label.Append(Word);
				else if (i == 0)
				{
					Label.Append(char.ToUpperInvariant(Word[0]));
					Label.Append(Word[1..].ToLowerInvariant());
				}
				else
					Label.Append(Word.ToLowerInvariant());
			}

			return Label.ToString();
		}

		/// <summary>
		/// Makes a short caption of a namespace: the namespace without its scheme and without a slash at the end, such as
		/// "hl7.org/fhir" for <c>http://hl7.org/fhir</c> and "hl7-org:v3" for <c>urn:hl7-org:v3</c>.
		/// </summary>
		/// <param name="Namespace">The namespace.</param>
		/// <returns>The caption, or an empty string when there is no namespace.</returns>
		public static string NamespaceText(string? Namespace)
		{
			if (string.IsNullOrWhiteSpace(Namespace))
				return string.Empty;

			string Text = Namespace.Trim();
			int Colon = Text.IndexOf(':', StringComparison.Ordinal);

			if (Colon > 0 && IsScheme(Text[..Colon]))
			{
				Text = Text[(Colon + 1)..];
				if (Text.StartsWith("//", StringComparison.Ordinal))
					Text = Text[2..];
			}

			return Text.TrimEnd('/');
		}

		/// <summary>
		/// Gets the host of a namespace that is a web address, such as "paiwise.tagroot.io" for
		/// <c>https://paiwise.tagroot.io/Schema/NeuroFeatures.xsd</c>.
		/// </summary>
		/// <param name="Namespace">The namespace.</param>
		/// <returns>The host, or an empty string when the namespace has none, such as a <c>urn:</c> namespace.</returns>
		public static string NamespaceHost(string? Namespace)
		{
			if (string.IsNullOrWhiteSpace(Namespace) ||
				!Uri.TryCreate(Namespace.Trim(), UriKind.Absolute, out Uri? Address) ||
				string.IsNullOrEmpty(Address.Host))
			{
				return string.Empty;
			}

			return Address.Host;
		}

		/// <summary>
		/// Splits a name into words: at <c>-</c>, <c>_</c>, <c>.</c> and spaces, before a capital that follows a small
		/// letter or a digit, before the last capital of a run of capitals that a small letter follows, and before a run of
		/// digits that follows a letter. Digits keep the letters right after them, as in "2D".
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <returns>The words.</returns>
		private static List<string> SplitWords(string Name)
		{
			List<string> Words = [];
			StringBuilder Word = new();

			for (int i = 0; i < Name.Length; i++)
			{
				char Ch = Name[i];

				if (Ch is '-' or '_' or '.' || char.IsWhiteSpace(Ch))
				{
					Flush(Words, Word);
					continue;
				}

				if (Word.Length > 0 && StartsWord(Name, i))
					Flush(Words, Word);

				Word.Append(Ch);
			}

			Flush(Words, Word);
			return Words;
		}

		/// <summary>
		/// Checks if a new word starts at a position of a name, inside a run of letters and digits.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <param name="Index">The position, after the first character of a word.</param>
		/// <returns>If a word starts there.</returns>
		private static bool StartsWord(string Name, int Index)
		{
			char Previous = Name[Index - 1];
			char Current = Name[Index];

			if (char.IsDigit(Current))
				return char.IsLetter(Previous);

			if (!char.IsUpper(Current))
				return false;

			if (char.IsLower(Previous))
				return true;

			// The last capital of a run starts the next word when a small letter follows it, as the H in "XMLHttp".
			return char.IsUpper(Previous) && Index + 1 < Name.Length && char.IsLower(Name[Index + 1]);
		}

		/// <summary>
		/// Adds the word being built to the list of words, if it has any characters, and starts a new one.
		/// </summary>
		/// <param name="Words">The words so far.</param>
		/// <param name="Word">The word being built.</param>
		private static void Flush(List<string> Words, StringBuilder Word)
		{
			if (Word.Length == 0)
				return;

			Words.Add(Word.ToString());
			Word.Clear();
		}

		/// <summary>
		/// Checks if a word is written as it is: a run of two or more characters with no small letters, such as "ID", "2D"
		/// or "42".
		/// </summary>
		/// <param name="Word">The word.</param>
		/// <returns>If the word keeps its case.</returns>
		private static bool KeepsCase(string Word)
		{
			if (Word.Length < 2 && !char.IsDigit(Word[0]))
				return false;

			foreach (char Ch in Word)
			{
				if (char.IsLower(Ch))
					return false;
			}

			return true;
		}

		/// <summary>
		/// Checks if a text is the scheme of an address: a letter, then letters, digits, <c>+</c>, <c>-</c> or <c>.</c>.
		/// </summary>
		/// <param name="Text">The text before the first colon.</param>
		/// <returns>If it is a scheme.</returns>
		private static bool IsScheme(string Text)
		{
			if (Text.Length == 0 || !char.IsAsciiLetter(Text[0]))
				return false;

			foreach (char Ch in Text)
			{
				if (!char.IsAsciiLetterOrDigit(Ch) && Ch is not ('+' or '-' or '.'))
					return false;
			}

			return true;
		}
	}
}
