using System.Globalization;
using NeuroAccessMaui.Resources.Languages;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Formats review feedback for Home and lists of identity details for the KYC pages.
	/// </summary>
	public static class KycApplicationNews
	{
		/// <summary>
		/// Describes the changes requested by the reviewer.
		/// </summary>
		/// <param name="Reason">The reviewer's explanation, if given.</param>
		/// <param name="Localize">Formats a localized message.</param>
		/// <returns>The explanation or a generic request for changes.</returns>
		public static string NeedsChanges(string? Reason, Func<string, object[], string> Localize)
		{
			ArgumentNullException.ThrowIfNull(Localize);

			return string.IsNullOrWhiteSpace(Reason)
				? Localize(nameof(AppResources.IdCardNeedsChangesBody), [])
				: Localize(nameof(AppResources.IdCardNeedsChangesReason), [Reason.Trim()]);
		}

		/// <summary>
		/// Gets the reviewer's reason for asking for changes, as the status page shows it: the reason given for the one
		/// detail the review names, or else the reviewer's message. The words are the reviewer's own, which the app shows in
		/// quotes.
		/// </summary>
		/// <param name="ItemReasons">The reason given for each detail or photo the review names, or an empty text when it
		/// gives none, one per detail.</param>
		/// <param name="Message">The reviewer's message, if any.</param>
		/// <returns>The reason, or null when the review gives none.</returns>
		public static string? ReasonOf(IReadOnlyList<string?> ItemReasons, string? Message)
		{
			ArgumentNullException.ThrowIfNull(ItemReasons);

			string? Only = ItemReasons.Count == 1 ? Clean(ItemReasons[0]) : null;
			return Only ?? Clean(Message);
		}

		/// <summary>
		/// Joins names into one, with commas between them and a localized "and" before the last, such as "Johan, Sara and
		/// Lena".
		/// </summary>
		/// <param name="Names">The names. Empty ones are left out.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The names joined, or an empty text when there are none.</returns>
		public static string JoinAnd(IReadOnlyList<string> Names, Func<string, object[], string> Localize)
		{
			ArgumentNullException.ThrowIfNull(Localize);

			IReadOnlyList<string> Kept = NamesOf(Names);
			return Kept.Count switch
			{
				0 => string.Empty,
				1 => Kept[0],
				_ => Localize(nameof(AppResources.HomeApplicationAnd), [string.Join(", ", Kept.Take(Kept.Count - 1)), Kept[^1]])
			};
		}

		/// <summary>
		/// Writes the name of a detail as it reads inside a sentence: with a small first letter, as in "your address", unless
		/// the name is an abbreviation such as "ID card" or "IBAN", or the language writes nouns with a capital letter.
		/// </summary>
		/// <param name="Name">The name, as the app shows it on its own, such as "Address".</param>
		/// <param name="Culture">The culture of the app's texts.</param>
		/// <returns>The name inside a sentence.</returns>
		public static string InSentence(string Name, CultureInfo Culture)
		{
			ArgumentNullException.ThrowIfNull(Culture);

			string Trimmed = Name is null ? string.Empty : Name.Trim();

			if (Trimmed.Length < 2 || !char.IsUpper(Trimmed[0]) || !char.IsLower(Trimmed[1]))
				return Trimmed;

			if (string.Equals(Culture.TwoLetterISOLanguageName, "de", StringComparison.OrdinalIgnoreCase))
				return Trimmed;

			return char.ToLower(Trimmed[0], Culture) + Trimmed[1..];
		}
		/// <summary>
		/// Gets names without the empty ones, each without white space around it.
		/// </summary>
		/// <param name="Names">The names, if any.</param>
		/// <returns>The names.</returns>
		private static IReadOnlyList<string> NamesOf(IReadOnlyList<string>? Names)
		{
			if (Names is null || Names.Count == 0)
				return Array.Empty<string>();

			return Names
				.Where(Name => !string.IsNullOrWhiteSpace(Name))
				.Select(Name => Name.Trim())
				.ToList();
		}

		/// <summary>
		/// Gets a text without white space around it.
		/// </summary>
		/// <param name="Value">The text, if any.</param>
		/// <returns>The text, or null when it is empty.</returns>
		private static string? Clean(string? Value)
		{
			return string.IsNullOrWhiteSpace(Value) ? null : Value.Trim();
		}
	}
}
