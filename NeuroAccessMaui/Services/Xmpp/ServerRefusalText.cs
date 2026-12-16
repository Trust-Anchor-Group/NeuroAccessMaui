using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// Reads what the server says when it says no: if the network is paused or blocked, if the account is turned off, when a
	/// pause ends, and the network address the server saw.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The server pauses a network after too many failed attempts, with words such as "Too many failed login attempts in a
	/// row registered. Try again after 14:05:00[ tomorrow|, 12/3/2026]. Remote Endpoint: 85.228.12.34:5222", and blocks it
	/// for good with "This endpoint (85.228.12.34:5222) has been blocked from the system.". The code service says the same in
	/// English, Swedish, Spanish or Portuguese. The time is the server's local time, written in the server's own format,
	/// without a time zone, so the app needs the server's time zone to know the moment.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class ServerRefusalText
	{
		/// <summary>
		/// Reads the ID property requested by the provider without including a trailing diagnostic.
		/// </summary>
		/// <param name="Text">The provider's response.</param>
		/// <returns>The missing property or null for a different response.</returns>
		internal static string? MissingIdProperty(string Text)
		{
			const string Prefix = "Legal identity does not have required property ";
			const string Suffix = " defined.";
			if (Text.Length <= Prefix.Length + Suffix.Length || !Text.StartsWith(Prefix, StringComparison.Ordinal) ||
				!Text.EndsWith(Suffix, StringComparison.Ordinal))
				return null;

			string Name = Text[Prefix.Length..^Suffix.Length].Trim();
			return Name.Length == 0 ? null : Name;
		}

		/// <summary>
		/// Reads a rejected contract field's name without its value or the provider's error details.
		/// </summary>
		/// <param name="Text">The provider's response.</param>
		/// <returns>The parameter name or null for a different response.</returns>
		internal static string? InvalidContractParameter(string Text)
		{
			const string Prefix = "Contract parameter ";
			if (!Text.StartsWith(Prefix, StringComparison.Ordinal))
				return null;

			int End = Text.IndexOf(" contains invalid value", Prefix.Length, StringComparison.Ordinal);
			if (End <= Prefix.Length)
				return null;

			string Name = Text[Prefix.Length..End].Trim();
			return Name.Length == 0 ? null : Name;
		}

		private const string remoteEndpointMarker = "Remote Endpoint:";

		/// <summary>
		/// Words that say the network is blocked for good, in the languages the server uses.
		/// </summary>
		private static readonly string[] blockedMarkers =
		[
			"has been blocked from the system",
			"har blockerats från systemet",
			"foi bloqueado do sistema",
			"ha sido bloqueado del sistema"
		];

		/// <summary>
		/// Words that come right before the time a pause ends, in the languages the server uses.
		/// </summary>
		private static readonly string[] tryAgainMarkers =
		[
			"try again after",
			"försök igen efter",
			"tente novamente após",
			"inténtalo de nuevo después de"
		];

		/// <summary>
		/// Words that open a pause, in the languages the server uses.
		/// </summary>
		private static readonly string[] pauseMarkers =
		[
			"too many failed login attempts",
			"för många misslyckade inloggningsförsök",
			"muitas tentativas de login com falha",
			"demasiados intentos fallidos"
		];

		/// <summary>
		/// Words that say a pause ends tomorrow, in the languages the server uses, also as a server that lost the accents
		/// writes them.
		/// </summary>
		private static readonly string[] tomorrowWords =
		[
			"tomorrow",
			"i morgon",
			"imorgon",
			"mañana",
			"amanhã",
			"ma\uFFFDana",
			"amanh\uFFFD"
		];

		/// <summary>
		/// Words the server uses for a turned-off account: on a sign-in, and on requests of a session that stays open.
		/// </summary>
		private static readonly string[] accountDisabledMarkers =
		[
			"account has been disabled",
			"account disabled"
		];

		/// <summary>
		/// A time of day: hours, minutes and maybe seconds, apart by colons or dots, with AM or PM when the server writes
		/// them, but not the start of a word such as "amanhã".
		/// </summary>
		private static readonly Regex timeExpression = new(
			@"^\s*(?<Hour>\d{1,2})[:.](?<Minute>\d{2})(?:[:.](?<Second>\d{2}))?(?:\s*(?<Half>[AaPp])\.?\s?[Mm]\.?(?!\p{L}))?",
			RegexOptions.CultureInvariant);

		private static readonly Regex dateExpression = new(
			@"(?<First>\d{1,4})[-./](?<Second>\d{1,2})[-./](?<Third>\d{1,4})",
			RegexOptions.CultureInvariant);

		private static readonly Regex offsetExpression = new(
			@"^\s*(?<Sign>[+-])(?<Hours>\d{1,2}):?(?<Minutes>\d{2})\s*$",
			RegexOptions.CultureInvariant);

		/// <summary>
		/// Tells from the server's words why it said no.
		/// </summary>
		/// <param name="Text">The server's words, or null.</param>
		/// <returns>Why, or <see cref="ServerRefusalKind.None"/> when the words aren't a refusal the app knows.</returns>
		public static ServerRefusalKind KindOf(string? Text)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return ServerRefusalKind.None;

			if (ContainsAny(Text, blockedMarkers))
				return ServerRefusalKind.Blocked;

			if (ContainsAny(Text, tryAgainMarkers) || ContainsAny(Text, pauseMarkers))
				return ServerRefusalKind.Paused;

			if (IsAccountDisabled(Text))
				return ServerRefusalKind.TurnedOff;

			return ServerRefusalKind.None;
		}

		/// <summary>
		/// Checks if the server's words say the account is turned off, such as "Account has been disabled." on a request.
		/// </summary>
		/// <param name="Text">The server's words, or null.</param>
		/// <returns>If they do.</returns>
		public static bool IsAccountDisabled(string? Text)
		{
			return !string.IsNullOrWhiteSpace(Text) && ContainsAny(Text, accountDisabledMarkers);
		}

		/// <summary>
		/// Puts the server's words on one line, as they are kept and copied for support.
		/// </summary>
		/// <param name="Text">The server's words, or null.</param>
		/// <returns>The words on one line.</returns>
		public static string OneLine(string? Text)
		{
			return (Text ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
		}

		/// <summary>
		/// Finds the network address the server names, without the port: the one after "Remote Endpoint:", or the one in
		/// brackets in a block.
		/// </summary>
		/// <param name="Text">The server's words, or null.</param>
		/// <returns>The address, or null when the words name none.</returns>
		public static string? NetworkAddressOf(string? Text)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return null;

			string? EndPoint = null;
			int Marker = Text.IndexOf(remoteEndpointMarker, StringComparison.OrdinalIgnoreCase);
			if (Marker >= 0)
			{
				string After = Text[(Marker + remoteEndpointMarker.Length)..].Trim();
				int End = After.IndexOfAny([' ', '\t', '\r', '\n']);
				EndPoint = (End >= 0 ? After[..End] : After).TrimEnd('.', ',', ';');
			}
			else if (ContainsAny(Text, blockedMarkers))
			{
				int Open = Text.IndexOf('(');
				int Close = Open >= 0 ? Text.IndexOf(')', Open + 1) : -1;
				if (Close > Open + 1)
					EndPoint = Text[(Open + 1)..Close].Trim();
			}

			return string.IsNullOrEmpty(EndPoint) ? null : WithoutPort(EndPoint);
		}

		/// <summary>
		/// Reads the server's time zone, as the server tells it in its time (XEP-0202), such as <c>+01:00</c> or <c>Z</c>.
		/// </summary>
		/// <param name="Text">The time zone offset, or null.</param>
		/// <param name="Offset">The offset from UTC.</param>
		/// <returns>If the text is an offset.</returns>
		public static bool TryParseOffset(string? Text, out TimeSpan Offset)
		{
			Offset = TimeSpan.Zero;
			if (string.IsNullOrWhiteSpace(Text))
				return false;

			if (string.Equals(Text.Trim(), "Z", StringComparison.OrdinalIgnoreCase))
				return true;

			Match Found = offsetExpression.Match(Text);
			if (!Found.Success)
				return false;

			int Hours = int.Parse(Found.Groups["Hours"].Value, CultureInfo.InvariantCulture);
			int Minutes = int.Parse(Found.Groups["Minutes"].Value, CultureInfo.InvariantCulture);
			if (Hours > 14 || Minutes > 59)
				return false;

			Offset = new TimeSpan(Hours, Minutes, 0);
			if (Found.Groups["Sign"].Value == "-")
				Offset = -Offset;

			return true;
		}

		/// <summary>
		/// Makes a refusal from the server's words.
		/// </summary>
		/// <param name="Kind">Why the server said no.</param>
		/// <param name="Text">The server's words, or null.</param>
		/// <param name="Domain">The domain of the provider that answered.</param>
		/// <param name="Account">The account the app tried to connect with, or an empty string.</param>
		/// <param name="Offset">The server's time zone, when the app knows it.</param>
		/// <param name="UtcNow">Now, in UTC.</param>
		/// <param name="LocalToday">Today on the phone, used as the server's day when its time zone isn't known.</param>
		/// <returns>The refusal, first seen and last tried now.</returns>
		public static ServerRefusal Interpret(ServerRefusalKind Kind, string? Text, string Domain, string Account, TimeSpan? Offset,
			DateTime UtcNow, DateTime LocalToday)
		{
			string Words = OneLine(Text);
			DateTime? EndUtc = null;
			DateTime? EndDate = null;

			if (Kind == ServerRefusalKind.Paused)
			{
				ReadPauseEnd(Words, Offset, UtcNow, LocalToday, out EndUtc, out DateTime Day);
				EndDate = Day;
			}

			DateTime Now = DateTime.SpecifyKind(UtcNow, DateTimeKind.Utc);
			return new ServerRefusal(Kind, Domain, Account, Words, NetworkAddressOf(Words), Now, Now, EndUtc, EndDate);
		}

		/// <summary>
		/// Works out when a pause ends from the server's words. The time follows the words "Try again after", in the server's
		/// format: <c>H:mm:ss</c>, <c>HH:mm:ss</c>, <c>h:mm:ss tt</c> or <c>H.mm.ss</c>. A pause that ends on another day
		/// adds "tomorrow", or the date in the server's short format, which the app reads by trying the common orders of day,
		/// month and year and picking the one 1 to 8 days after the server's today.
		/// </summary>
		/// <param name="Text">The server's words.</param>
		/// <param name="Offset">The server's time zone, when the app knows it.</param>
		/// <param name="UtcNow">Now, in UTC.</param>
		/// <param name="LocalToday">Today on the phone, used as the server's day when its time zone isn't known.</param>
		/// <param name="EndUtc">When the pause ends, when both the time zone and the time are known.</param>
		/// <param name="EndDate">The day the pause ends on the server's calendar: today when the words name no other day.</param>
		public static void ReadPauseEnd(string Text, TimeSpan? Offset, DateTime UtcNow, DateTime LocalToday, out DateTime? EndUtc,
			out DateTime EndDate)
		{
			DateTime ServerToday = Offset.HasValue ? (UtcNow + Offset.Value).Date : LocalToday.Date;
			string Rest = Text;
			TimeSpan? Time = null;

			int Marker = IndexOfAny(Text, tryAgainMarkers, out int MarkerLength);
			if (Marker >= 0)
			{
				Rest = Text[(Marker + MarkerLength)..];

				Match TimeFound = timeExpression.Match(Rest);
				if (TimeFound.Success && TryReadTime(TimeFound, out TimeSpan TimeOfDay))
				{
					Time = TimeOfDay;
					Rest = Rest[(TimeFound.Index + TimeFound.Length)..];
				}
			}

			// The address after "Remote Endpoint:" would read as a date.
			int EndPoint = Rest.IndexOf(remoteEndpointMarker, StringComparison.OrdinalIgnoreCase);
			if (EndPoint >= 0)
				Rest = Rest[..EndPoint];

			EndDate = ServerToday;
			if (ContainsAny(Rest, tomorrowWords))
				EndDate = ServerToday.AddDays(1);
			else if (TryReadDate(Rest, ServerToday, Offset.HasValue, out DateTime Date))
				EndDate = Date;

			EndUtc = Time.HasValue && Offset.HasValue
				? DateTime.SpecifyKind(EndDate + Time.Value - Offset.Value, DateTimeKind.Utc)
				: null;
		}

		/// <summary>
		/// Reads a time of day the expression found, with or without AM or PM.
		/// </summary>
		/// <param name="Found">What the expression found.</param>
		/// <param name="TimeOfDay">The time of day.</param>
		/// <returns>If it is a valid time.</returns>
		private static bool TryReadTime(Match Found, out TimeSpan TimeOfDay)
		{
			TimeOfDay = TimeSpan.Zero;

			int Hour = int.Parse(Found.Groups["Hour"].Value, CultureInfo.InvariantCulture);
			int Minute = int.Parse(Found.Groups["Minute"].Value, CultureInfo.InvariantCulture);
			int Second = Found.Groups["Second"].Success ? int.Parse(Found.Groups["Second"].Value, CultureInfo.InvariantCulture) : 0;

			if (Minute > 59 || Second > 59)
				return false;

			if (Found.Groups["Half"].Success)
			{
				if (Hour < 1 || Hour > 12)
					return false;

				bool Afternoon = Found.Groups["Half"].Value is "P" or "p";
				Hour %= 12;
				if (Afternoon)
					Hour += 12;
			}
			else if (Hour > 23)
				return false;

			TimeOfDay = new TimeSpan(Hour, Minute, Second);
			return true;
		}

		/// <summary>
		/// Reads a date in a server's short format, such as <c>2026-12-03</c>, <c>12/3/2026</c>, <c>03/12/2026</c> or
		/// <c>3.12.2026</c>. Of the orders of day, month and year that make a date, the one closest after the server's today
		/// is picked, within the days a pause can last.
		/// </summary>
		/// <param name="Text">The words after the time.</param>
		/// <param name="ServerToday">The server's today, or the phone's when the server's time zone isn't known.</param>
		/// <param name="KnowsToday">If <paramref name="ServerToday"/> is the server's own. When it isn't, the window is a day
		/// wider at each end.</param>
		/// <param name="Date">The date.</param>
		/// <returns>If a date was found.</returns>
		private static bool TryReadDate(string Text, DateTime ServerToday, bool KnowsToday, out DateTime Date)
		{
			Date = ServerToday;

			Match Found = dateExpression.Match(Text);
			if (!Found.Success)
				return false;

			string First = Found.Groups["First"].Value;
			string Second = Found.Groups["Second"].Value;
			string Third = Found.Groups["Third"].Value;
			int A = int.Parse(First, CultureInfo.InvariantCulture);
			int B = int.Parse(Second, CultureInfo.InvariantCulture);
			int C = int.Parse(Third, CultureInfo.InvariantCulture);

			List<DateTime> Candidates = [];
			if (First.Length == 4)
				AddCandidate(Candidates, A, B, C);
			else if (Third.Length is 4 or 2)
			{
				int Year = Third.Length == 2 ? 2000 + C : C;
				AddCandidate(Candidates, Year, A, B);
				AddCandidate(Candidates, Year, B, A);
			}

			int Earliest = KnowsToday ? 1 : 0;
			int Latest = KnowsToday ? 8 : 9;
			bool Picked = false;

			foreach (DateTime Candidate in Candidates)
			{
				int Days = (Candidate - ServerToday.Date).Days;
				if (Days < Earliest || Days > Latest)
					continue;

				if (!Picked || Candidate < Date)
				{
					Date = Candidate;
					Picked = true;
				}
			}

			return Picked;
		}

		/// <summary>
		/// Adds a date to the candidates, when the numbers make one.
		/// </summary>
		/// <param name="Candidates">The candidates.</param>
		/// <param name="Year">The year.</param>
		/// <param name="Month">The month.</param>
		/// <param name="Day">The day.</param>
		private static void AddCandidate(List<DateTime> Candidates, int Year, int Month, int Day)
		{
			if (Year < 2000 || Year > 9999 || Month < 1 || Month > 12 || Day < 1 || Day > DateTime.DaysInMonth(Year, Month))
				return;

			DateTime Candidate = new(Year, Month, Day);
			if (!Candidates.Contains(Candidate))
				Candidates.Add(Candidate);
		}

		/// <summary>
		/// Takes the port off a network end point, such as <c>85.228.12.34:5222</c> or <c>[2001:db8::1]:5222</c>. An IPv4
		/// address written as IPv6, <c>::ffff:85.228.12.34</c>, is given as IPv4.
		/// </summary>
		/// <param name="EndPoint">The end point.</param>
		/// <returns>The address.</returns>
		private static string WithoutPort(string EndPoint)
		{
			string Address = EndPoint;

			if (Address.StartsWith('['))
			{
				int Close = Address.IndexOf(']');
				if (Close > 1)
					Address = Address[1..Close];
			}
			else
			{
				int Colon = Address.IndexOf(':');
				if (Colon > 0 && Colon == Address.LastIndexOf(':'))
					Address = Address[..Colon];
			}

			const string MappedPrefix = "::ffff:";
			if (Address.StartsWith(MappedPrefix, StringComparison.OrdinalIgnoreCase) && Address.IndexOf('.') > 0)
				Address = Address[MappedPrefix.Length..];

			return Address;
		}

		/// <summary>
		/// Checks if a text holds any of some words, ignoring case.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Words">The words.</param>
		/// <returns>If it holds one of them.</returns>
		private static bool ContainsAny(string Text, string[] Words)
		{
			return IndexOfAny(Text, Words, out _) >= 0;
		}

		/// <summary>
		/// Finds the first of some words in a text, ignoring case.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Words">The words.</param>
		/// <param name="Length">The length of the word found.</param>
		/// <returns>Where the word starts, or -1.</returns>
		private static int IndexOfAny(string Text, string[] Words, out int Length)
		{
			foreach (string Word in Words)
			{
				int Index = Text.IndexOf(Word, StringComparison.OrdinalIgnoreCase);
				if (Index >= 0)
				{
					Length = Word.Length;
					return Index;
				}
			}

			Length = 0;
			return -1;
		}
	}
}
