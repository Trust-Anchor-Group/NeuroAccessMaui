using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides what a username may contain, and suggests one when the user typed characters it can't have.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. A username is the first part of the account's address, so it
	/// can't have spaces, control characters or the signs that addresses use for other things, such as <c>@</c>, <c>/</c>
	/// and <c>:</c>. Whether it is free only the provider can tell, when the account is created.
	/// </remarks>
	public static class UsernameRules
	{
		/// <summary>
		/// The signs a username can't have, besides spaces and control characters.
		/// </summary>
		public const string NotAllowedSigns = "\"&'/:<>@|*?\\";

		/// <summary>
		/// Checks a username the user typed.
		/// </summary>
		/// <param name="Username">The username.</param>
		/// <returns>If it is empty, can be asked for, or has a character it can't have.</returns>
		public static UsernameCheck Check(string? Username)
		{
			if (string.IsNullOrEmpty(Username))
				return UsernameCheck.Empty;

			foreach (char Character in Username)
			{
				if (!IsAllowed(Character))
					return UsernameCheck.NotAllowed;
			}

			return UsernameCheck.Valid;
		}

		/// <summary>
		/// Gets if a username can have a character.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If it is allowed.</returns>
		public static bool IsAllowed(char Character)
		{
			if (Character == ' ' || Character < ' ')
				return false;

			return NotAllowedSigns.IndexOf(Character) < 0;
		}

		/// <summary>
		/// Suggests a username from one the user typed with characters it can't have: in lower case, with the words joined by
		/// dots, without the characters it can't have, and with a number at the end so it is less likely to be taken.
		/// </summary>
		/// <param name="Source">What the user typed.</param>
		/// <param name="Number">A number from 0 to 9999, usually random, put at the end with four digits.</param>
		/// <returns>The suggestion, or an empty string when nothing usable was typed.</returns>
		public static string Suggest(string? Source, int Number)
		{
			if (string.IsNullOrWhiteSpace(Source))
				return string.Empty;

			string Normalized = Source.Normalize(NormalizationForm.FormC).ToLowerInvariant();
			List<string> Parts = [];

			foreach (string Word in Normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries))
			{
				StringBuilder Part = new(Word.Length);
				foreach (char Character in Word)
				{
					if (IsAllowed(Character))
						Part.Append(Character);
				}

				string Cleaned = Part.ToString().Trim('.');
				if (Cleaned.Length > 0)
					Parts.Add(Cleaned);
			}

			if (Parts.Count == 0)
				return string.Empty;

			string Joined = string.Join(".", Parts);
			while (Joined.Contains("..", StringComparison.Ordinal))
				Joined = Joined.Replace("..", ".", StringComparison.Ordinal);

			int Suffix = Number < 0 ? 0 : Number % 10000;
			return Joined + Suffix.ToString("D4", CultureInfo.InvariantCulture);
		}
	}
}
