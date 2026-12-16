using System;
using System.Collections.Generic;
using System.Text;

namespace NeuroAccessMaui.Services.Contacts
{
	/// <summary>
	/// Turns the names in a person's ID into the names the app shows. IDs often hold names as a passport prints them, in
	/// capitals. A shown name is written with capitals where names have them, and the name a person goes by is their first
	/// given name and their last names. Only what is shown changes: the ID and its signed values stay as they are.
	/// </summary>
	/// <remarks>
	/// A name that has both capitals and small letters is left as it is, since the person or the provider wrote it so.
	/// Capitals are set with the invariant culture, which handles letters such as Å, Ä, Ö, Æ, Ø and accented letters.
	/// </remarks>
	public static class PersonName
	{
		/// <summary>
		/// Small words in last names that are written in small letters, except when the name starts with them.
		/// </summary>
		private static readonly HashSet<string> particles = new(StringComparer.Ordinal)
		{
			"van", "von", "der", "de", "da", "af", "du", "la", "le", "dos", "das"
		};

		/// <summary>
		/// The name a person goes by: their first given name and their last names, written with capitals where names have
		/// them. Middle names, and the given names after the first, are left out.
		/// </summary>
		/// <param name="FirstName">The first names in the ID, of which the first is used.</param>
		/// <param name="LastNames">The last names in the ID, all of which are used.</param>
		/// <returns>The name, or the empty string if the ID has neither.</returns>
		public static string Short(string? FirstName, string? LastNames)
		{
			string First = FirstGiven(FirstName);
			string Last = Capitalize(LastNames, First.Length == 0);

			if (First.Length == 0)
				return Last;

			return Last.Length == 0 ? First : First + " " + Last;
		}

		/// <summary>
		/// The whole name, with every given name, middle name and last name, written with capitals where names have them.
		/// </summary>
		/// <param name="FirstName">The first names in the ID.</param>
		/// <param name="MiddleNames">The middle names in the ID.</param>
		/// <param name="LastNames">The last names in the ID.</param>
		/// <returns>The name, or the empty string if the ID has no name.</returns>
		public static string Full(string? FirstName, string? MiddleNames, string? LastNames)
		{
			string First = Capitalize(FirstName, true);
			string Middle = Capitalize(MiddleNames, First.Length == 0);
			string Last = Capitalize(LastNames, First.Length == 0 && Middle.Length == 0);

			StringBuilder Result = new();
			foreach (string Part in new[] { First, Middle, Last })
			{
				if (Part.Length == 0)
					continue;

				if (Result.Length > 0)
					Result.Append(' ');

				Result.Append(Part);
			}

			return Result.ToString();
		}

		/// <summary>
		/// Tells if a name is the whole name in an ID, as the ID writes it or as <see cref="Full"/> shows it. A name the user
		/// gave someone themselves is not.
		/// </summary>
		/// <param name="Name">The name to check.</param>
		/// <param name="FirstName">The first names in the ID.</param>
		/// <param name="MiddleNames">The middle names in the ID.</param>
		/// <param name="LastNames">The last names in the ID.</param>
		/// <returns>If the name is the ID's whole name.</returns>
		public static bool IsWholeName(string? Name, string? FirstName, string? MiddleNames, string? LastNames)
		{
			string Given = Join(Name);
			if (Given.Length == 0)
				return false;

			string AsWritten = Join(FirstName + " " + MiddleNames + " " + LastNames);
			return string.Equals(Given, AsWritten, StringComparison.Ordinal) ||
				string.Equals(Given, Full(FirstName, MiddleNames, LastNames), StringComparison.Ordinal);
		}

		/// <summary>
		/// The first given name, written with capitals where names have them.
		/// </summary>
		/// <param name="FirstName">The first names in the ID.</param>
		/// <returns>The first of them, or the empty string if there is none.</returns>
		public static string FirstGiven(string? FirstName)
		{
			string Names = Capitalize(FirstName, true);
			int i = 0;

			while (i < Names.Length && !char.IsWhiteSpace(Names[i]))
				i++;

			return Names[..i];
		}

		/// <summary>
		/// Writes a name, or a part of one, with capitals where names have them, if it is all in capitals or all in small
		/// letters. Each word starts with a capital, as does each part after a hyphen or an apostrophe, as in Anna-Lena and
		/// O'Brien. A name with both capitals and small letters is left as it is, only trimmed.
		/// </summary>
		/// <param name="Value">The name.</param>
		/// <param name="StartsName">If the value starts the shown name. Small words such as "van" and "de" keep small
		/// letters everywhere but at the start of the name.</param>
		/// <returns>The name, or the empty string if there is none.</returns>
		public static string Capitalize(string? Value, bool StartsName = true)
		{
			if (string.IsNullOrWhiteSpace(Value))
				return string.Empty;

			string Trimmed = Value.Trim();
			if (!IsSingleCase(Trimmed))
				return Trimmed;

			string[] Words = Trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
			StringBuilder Result = new();

			for (int i = 0; i < Words.Length; i++)
			{
				if (i > 0)
					Result.Append(' ');

				string Word = Words[i].ToLowerInvariant();

				if ((i > 0 || !StartsName) && particles.Contains(Word))
					Result.Append(Word);
				else
					Result.Append(CapitalizeWord(Word));
			}

			return Result.ToString();
		}

		/// <summary>
		/// Joins the words of a text with single spaces.
		/// </summary>
		/// <param name="Value">The text.</param>
		/// <returns>The words, joined.</returns>
		private static string Join(string? Value)
		{
			return string.IsNullOrWhiteSpace(Value) ? string.Empty :
				string.Join(' ', Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
		}

		/// <summary>
		/// Tells if a text has letters of one case only: all capitals, or all small letters. A text without letters that have
		/// a case, such as one in Chinese, has neither.
		/// </summary>
		/// <param name="Value">The text.</param>
		/// <returns>If the text has capitals or small letters, and not both.</returns>
		private static bool IsSingleCase(string Value)
		{
			bool HasUpper = false;
			bool HasLower = false;

			foreach (char c in Value)
			{
				if (char.IsUpper(c))
					HasUpper = true;
				else if (char.IsLower(c))
					HasLower = true;
			}

			return HasUpper != HasLower;
		}

		/// <summary>
		/// Gives a word in small letters a capital at its start and after each hyphen or apostrophe.
		/// </summary>
		/// <param name="Word">The word, in small letters.</param>
		/// <returns>The word with its capitals.</returns>
		private static string CapitalizeWord(string Word)
		{
			char[] Letters = Word.ToCharArray();
			bool StartsPart = true;

			for (int i = 0; i < Letters.Length; i++)
			{
				char c = Letters[i];

				if (char.IsLetter(c))
				{
					if (StartsPart)
					{
						Letters[i] = char.ToUpperInvariant(c);
						StartsPart = false;
					}
				}
				else
					StartsPart = c is '-' or '\'' or '’';
			}

			return new string(Letters);
		}
	}
}
