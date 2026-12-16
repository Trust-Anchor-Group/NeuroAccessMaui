using System.Collections.Specialized;
using System.Globalization;
using System.Text;
using System.Web;

namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// Rules for values a new contract is given before the user sees it: values in a contract link, and the terms a payment
	/// service gives for its contract.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A service's terms are one or more offers. Each offer maps keys to values: a key is a parameter's name, or
	/// <c>Min(Name)</c> or <c>Max(Name)</c> for the lowest or highest value the parameter may have. When there is more than
	/// one offer, the user chooses one.
	/// </para>
	/// <para>
	/// The rules work on plain names and values, so they can be tested without the contract classes. Offers are given as
	/// dictionaries whose keys are compared without regard to letter case, as the contract's parameter names are.
	/// </para>
	/// </remarks>
	public static class ContractPresetRules
	{
		/// <summary>
		/// How a number in a link may be written: digits, a point for decimals and a leading sign. Group separators, spaces
		/// and exponents are not accepted.
		/// </summary>
		private const NumberStyles linkNumberStyles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

		/// <summary>
		/// How a date written as text may look: year, month and day.
		/// </summary>
		private const string dateFormat = "yyyy-MM-dd";

		/// <summary>
		/// How a point in time written as text may look: the date, then <c>T</c> and the time, with seconds, parts of a
		/// second and a time zone where needed, or the date alone for the start of that day.
		/// </summary>
		private static readonly string[] momentFormats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mmK", dateFormat];

		/// <summary>
		/// How a time of day written as text may look: hours and minutes, with seconds and parts of a second where needed.
		/// </summary>
		private static readonly string[] timeFormats = [@"hh\:mm", @"hh\:mm\:ss", @"hh\:mm\:ss\.FFFFFFF"];

		/// <summary>
		/// Reads what a key in a service's terms sets.
		/// </summary>
		/// <param name="Key">The key.</param>
		/// <param name="ParameterName">The name of the parameter the key is about.</param>
		/// <returns>What the key sets.</returns>
		public static ContractOptionKeyKind ParseKey(string Key, out string ParameterName)
		{
			string Text = Key.Trim();

			if (Text.EndsWith(')'))
			{
				if (Text.StartsWith("Min(", StringComparison.OrdinalIgnoreCase) && TryGetInnerName(Text, out ParameterName))
					return ContractOptionKeyKind.Minimum;

				if (Text.StartsWith("Max(", StringComparison.OrdinalIgnoreCase) && TryGetInnerName(Text, out ParameterName))
					return ContractOptionKeyKind.Maximum;
			}

			ParameterName = Text;
			return ContractOptionKeyKind.Value;
		}

		/// <summary>
		/// Checks that a value in a service's terms is a single plain value: text, a number, a yes or no, a point in time or
		/// a length of time. A list or a nested object has no meaning as a parameter's value.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>If the value can be given to a parameter.</returns>
		public static bool IsPlainValue(object? Value)
		{
			return Value is null or string or bool or decimal or double or float or int or long or short or sbyte or uint
				or ulong or ushort or byte or DateTime or DateTimeOffset or TimeSpan;
		}

		/// <summary>
		/// Writes a value from the terms as text that is the same in every region, to compare values.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>The text, empty for no value.</returns>
		public static string InvariantText(object? Value)
		{
			if (Value is string[] Texts)
				return string.Join(", ", Texts);

			return Convert.ToString(Value, CultureInfo.InvariantCulture) ?? string.Empty;
		}

		/// <summary>
		/// Leaves out offers that are the same as an earlier one, key for key, so the user isn't asked to choose between
		/// offers that are alike.
		/// </summary>
		/// <param name="Options">The offers.</param>
		/// <returns>The offers, each one once, in their order.</returns>
		public static IReadOnlyList<IReadOnlyDictionary<string, object?>> RemoveRepeats(
			IReadOnlyList<IReadOnlyDictionary<string, object?>> Options)
		{
			List<IReadOnlyDictionary<string, object?>> Result = [];
			HashSet<string> Seen = new(StringComparer.Ordinal);

			foreach (IReadOnlyDictionary<string, object?> Option in Options)
			{
				if (Seen.Add(Fingerprint(Option)))
					Result.Add(Option);
			}

			return Result;
		}

		/// <summary>
		/// Finds the key that names each offer: the first key of a value the user sees in the form, which every offer has,
		/// with a value of its own.
		/// </summary>
		/// <param name="Options">The offers.</param>
		/// <param name="IsShown">If a parameter, by name, is one the user sees in the form.</param>
		/// <returns>The key, or null if no key names every offer.</returns>
		public static string? FindNamingKey(IReadOnlyList<IReadOnlyDictionary<string, object?>> Options, Func<string, bool> IsShown)
		{
			foreach (string Key in KeysInOrder(Options))
			{
				if (ParseKey(Key, out _) != ContractOptionKeyKind.Value || !IsShown(Key))
					continue;

				HashSet<string> Values = new(StringComparer.Ordinal);
				bool NamesEvery = true;

				foreach (IReadOnlyDictionary<string, object?> Option in Options)
				{
					if (!Option.TryGetValue(Key, out object? Value) || !Values.Add(InvariantText(Value).Trim()))
					{
						NamesEvery = false;
						break;
					}
				}

				if (NamesEvery)
					return Key;
			}

			return null;
		}

		/// <summary>
		/// Gets the text the user chooses each offer by: the value of the key that names the offers, or else the values the
		/// user sees that differ between the offers. When that doesn't tell every offer apart, the offers are numbered.
		/// </summary>
		/// <param name="Options">The offers, without repeats.</param>
		/// <param name="IsShown">If a parameter, by name, is one the user sees in the form.</param>
		/// <param name="Culture">The culture values are written in.</param>
		/// <param name="NumberedText">Gives the text for an offer's number, counted from 1.</param>
		/// <returns>A text for each offer, in the same order.</returns>
		public static string[] GetChoiceTexts(IReadOnlyList<IReadOnlyDictionary<string, object?>> Options, Func<string, bool> IsShown,
			CultureInfo Culture, Func<int, string> NumberedText)
		{
			string? NamingKey = FindNamingKey(Options, IsShown);
			string[] Keys = NamingKey is null ? GetDifferingKeys(Options, IsShown) : [NamingKey];
			string[] Texts = new string[Options.Count];

			for (int i = 0; i < Options.Count; i++)
			{
				List<string> Parts = [];

				foreach (string Key in Keys)
				{
					if (Options[i].TryGetValue(Key, out object? Value))
					{
						string Text = (Convert.ToString(Value, Culture) ?? string.Empty).Trim();
						if (Text.Length > 0)
							Parts.Add(Text);
					}
				}

				Texts[i] = string.Join(", ", Parts);
			}

			if (Texts.Any(string.IsNullOrEmpty) || Texts.Distinct(StringComparer.Ordinal).Count() < Texts.Length)
			{
				for (int i = 0; i < Texts.Length; i++)
					Texts[i] = Texts[i].Length > 0 ? NumberedText(i + 1) + ", " + Texts[i] : NumberedText(i + 1);
			}

			return Texts;
		}

		/// <summary>
		/// Reads the values in a contract link's query, such as <c>?Amount=100&amp;Currency=SEK</c>. Names are compared
		/// without regard to letter case. A name given more than once gets all its values, as an array of strings, so it is
		/// never mistaken for one value.
		/// </summary>
		/// <param name="Query">The query, with or without the leading question mark.</param>
		/// <returns>The values by name: a string, or an array of strings for a name given more than once.</returns>
		public static Dictionary<string, object> ReadLinkQuery(string Query)
		{
			Dictionary<string, object> Result = new(StringComparer.OrdinalIgnoreCase);
			NameValueCollection Values = HttpUtility.ParseQueryString(Query);

			foreach (string? Name in Values.AllKeys)
			{
				if (Name is null || Values.GetValues(Name) is not string[] All || All.Length == 0)
					continue;

				Result[Name] = All.Length == 1 ? All[0] : All;
			}

			return Result;
		}

		/// <summary>
		/// Puts the values given for the same name together, so a name given twice is never read as one value. This is
		/// for names that only turn out to be the same when compared the way the contract compares them.
		/// </summary>
		/// <param name="Earlier">The value given first: a string, or an array of strings.</param>
		/// <param name="Later">The value given next: a string, or an array of strings.</param>
		/// <returns>All the values, in order.</returns>
		public static string[] JoinValues(object Earlier, object Later)
		{
			return [.. AsTexts(Earlier), .. AsTexts(Later)];
		}

		/// <summary>
		/// Reads a number written in a link. A link writes numbers with a point, whatever the phone's region, so the same
		/// link never gives different numbers in different regions.
		/// </summary>
		/// <param name="Text">The text in the link.</param>
		/// <param name="Number">The number.</param>
		/// <returns>If the text is a number written that way.</returns>
		public static bool TryParseLinkNumber(string Text, out decimal Number)
		{
			return decimal.TryParse(Text, linkNumberStyles, CultureInfo.InvariantCulture, out Number);
		}

		/// <summary>
		/// Reads a date or a point in time written as text, in a link or in a service's terms. Only the forms a contract
		/// writes are read, the same in every region, so text with a part that doesn't read is refused rather than cut
		/// short.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="DateOnly">If only a date is accepted, with no time.</param>
		/// <param name="Moment">The date or point in time. A time zone in the text is kept.</param>
		/// <returns>If the text is a date or point in time written that way.</returns>
		public static bool TryParseMoment(string Text, bool DateOnly, out DateTime Moment)
		{
			if (DateOnly)
				return DateTime.TryParseExact(Text, dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out Moment);

			return DateTime.TryParseExact(Text, momentFormats, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind,
				out Moment);
		}

		/// <summary>
		/// Reads a time of day written as text, in a link or in a service's terms, the same in every region.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Time">The time of day.</param>
		/// <returns>If the text is a time of day written that way.</returns>
		public static bool TryParseTime(string Text, out TimeSpan Time)
		{
			return TimeSpan.TryParseExact(Text, timeFormats, CultureInfo.InvariantCulture, out Time);
		}

		/// <summary>
		/// Gets the texts of a value read from a link.
		/// </summary>
		/// <param name="Value">A string, an array of strings, or another value.</param>
		/// <returns>The texts.</returns>
		private static string[] AsTexts(object Value)
		{
			return Value switch
			{
				string[] Several => Several,
				string One => [One],
				_ => [InvariantText(Value)]
			};
		}

		/// <summary>
		/// Gets the parameter name inside <c>Min(...)</c> or <c>Max(...)</c>.
		/// </summary>
		/// <param name="Text">The trimmed key, which ends with a closing parenthesis.</param>
		/// <param name="ParameterName">The name inside the parentheses.</param>
		/// <returns>If there is a name.</returns>
		private static bool TryGetInnerName(string Text, out string ParameterName)
		{
			ParameterName = Text[4..^1].Trim();
			return ParameterName.Length > 0;
		}

		/// <summary>
		/// Gets every key in the offers once, in the order they first appear.
		/// </summary>
		/// <param name="Options">The offers.</param>
		/// <returns>The keys.</returns>
		private static List<string> KeysInOrder(IReadOnlyList<IReadOnlyDictionary<string, object?>> Options)
		{
			List<string> Keys = [];
			HashSet<string> Seen = new(StringComparer.OrdinalIgnoreCase);

			foreach (IReadOnlyDictionary<string, object?> Option in Options)
			{
				foreach (string Key in Option.Keys)
				{
					if (Seen.Add(Key))
						Keys.Add(Key);
				}
			}

			return Keys;
		}

		/// <summary>
		/// Gets the keys of values the user sees whose value is not the same in every offer. A missing key counts as an
		/// empty value.
		/// </summary>
		/// <param name="Options">The offers.</param>
		/// <param name="IsShown">If a parameter, by name, is one the user sees in the form.</param>
		/// <returns>The keys, in the order they first appear.</returns>
		private static string[] GetDifferingKeys(IReadOnlyList<IReadOnlyDictionary<string, object?>> Options, Func<string, bool> IsShown)
		{
			List<string> Keys = [];

			foreach (string Key in KeysInOrder(Options))
			{
				if (ParseKey(Key, out _) != ContractOptionKeyKind.Value || !IsShown(Key))
					continue;

				HashSet<string> Values = new(StringComparer.Ordinal);
				foreach (IReadOnlyDictionary<string, object?> Option in Options)
					Values.Add(Option.TryGetValue(Key, out object? Value) ? InvariantText(Value).Trim() : string.Empty);

				if (Values.Count > 1)
					Keys.Add(Key);
			}

			return [.. Keys];
		}

		/// <summary>
		/// Writes an offer as text that is the same for two offers with the same keys and values.
		/// </summary>
		/// <param name="Option">The offer.</param>
		/// <returns>The text.</returns>
		private static string Fingerprint(IReadOnlyDictionary<string, object?> Option)
		{
			StringBuilder Text = new();

			foreach (KeyValuePair<string, object?> Pair in Option.OrderBy(P => P.Key.ToUpperInvariant(), StringComparer.Ordinal))
			{
				Text.Append(Pair.Key.ToUpperInvariant().Length).Append(':').Append(Pair.Key.ToUpperInvariant());
				string Value = InvariantText(Pair.Value);
				Text.Append(Value.Length).Append(':').Append(Value);
			}

			return Text.ToString();
		}
	}
}
