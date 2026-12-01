using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// What the server said when it said no to a connection, and when the app may try again.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The server counts failed attempts per network address. A pause or a block turns attempts away before they are
	/// checked, so they don't count, and the app tries again by itself. A turned-off account and a password the server no
	/// longer takes count every attempt, so the app doesn't try again by itself, and the user may check again only once
	/// every <see cref="CheckAgainInterval"/>.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	/// <param name="Kind">Why the server said no.</param>
	/// <param name="Domain">The domain of the provider that answered.</param>
	/// <param name="Account">The account the app tried to connect with, or an empty string.</param>
	/// <param name="ServerText">The server's own words, on one line.</param>
	/// <param name="NetworkAddress">This network's address as the server saw it, without the port, when the server named it.</param>
	/// <param name="FirstSeenUtc">When the app first got this answer.</param>
	/// <param name="LastAttemptUtc">When the app last tried to connect.</param>
	/// <param name="PauseEndUtc">When a pause ends, when both the server's time zone and the time in its words are known.</param>
	/// <param name="PauseEndDate">The day a pause ends, on the server's calendar, as far as its words tell.</param>
	public sealed record ServerRefusal(ServerRefusalKind Kind, string Domain, string Account, string ServerText, string? NetworkAddress,
		DateTime FirstSeenUtc, DateTime LastAttemptUtc, DateTime? PauseEndUtc, DateTime? PauseEndDate)
	{
		/// <summary>
		/// How often the app tries again during a pause. Attempts during a pause don't count, so this is safe.
		/// </summary>
		public static readonly TimeSpan PausedRetryInterval = TimeSpan.FromMinutes(10);

		/// <summary>
		/// How long after a pause ends the app tries again, so the server's clock has surely passed the end.
		/// </summary>
		public static readonly TimeSpan PauseEndMargin = TimeSpan.FromSeconds(30);

		/// <summary>
		/// How often the app tries again while the network is blocked.
		/// </summary>
		public static readonly TimeSpan BlockedRetryInterval = TimeSpan.FromMinutes(30);

		/// <summary>
		/// How long the app waits between attempts while the account is turned off or the phone lost access, since each
		/// attempt counts as a failed one.
		/// </summary>
		public static readonly TimeSpan CheckAgainInterval = TimeSpan.FromMinutes(15);

		/// <summary>
		/// If the app tries again by itself: only during a pause or a block, whose attempts don't count.
		/// </summary>
		public bool RetriesAutomatically => this.Kind is ServerRefusalKind.Paused or ServerRefusalKind.Blocked;

		/// <summary>
		/// If the refusal is about the account rather than the network, so every attempt counts as a failed one.
		/// </summary>
		public bool IsAboutAccount => this.Kind is ServerRefusalKind.TurnedOff or ServerRefusalKind.LostAccess;

		/// <summary>
		/// When the app next tries again by itself: during a pause just after it ends, or <see cref="PausedRetryInterval"/>
		/// after the last attempt if that is sooner; while blocked <see cref="BlockedRetryInterval"/> after the last attempt.
		/// Null when the app doesn't try again by itself.
		/// </summary>
		public DateTime? NextAttemptUtc
		{
			get
			{
				switch (this.Kind)
				{
					case ServerRefusalKind.Paused:
						DateTime Next = this.LastAttemptUtc + PausedRetryInterval;
						if (this.PauseEndUtc.HasValue)
						{
							DateTime AfterEnd = this.PauseEndUtc.Value + PauseEndMargin;
							if (AfterEnd > this.LastAttemptUtc && AfterEnd < Next)
								Next = AfterEnd;
						}

						return Next;

					case ServerRefusalKind.Blocked:
						return this.LastAttemptUtc + BlockedRetryInterval;

					default:
						return null;
				}
			}
		}

		/// <summary>
		/// When the user may check again, for a refusal about the account.
		/// </summary>
		public DateTime CheckAgainAtUtc => this.LastAttemptUtc + CheckAgainInterval;

		/// <summary>
		/// Checks if the app should try again by itself now.
		/// </summary>
		/// <param name="UtcNow">Now, in UTC.</param>
		/// <param name="NetworkChanged">If the phone changed network since the last attempt. A new network may have a new
		/// address, which the server hasn't paused or blocked.</param>
		/// <returns>If an attempt is due.</returns>
		public bool IsAttemptDue(DateTime UtcNow, bool NetworkChanged)
		{
			if (!this.RetriesAutomatically)
				return false;

			if (NetworkChanged || this.LastAttemptUtc > UtcNow)
				return true;

			DateTime? Next = this.NextAttemptUtc;
			return Next.HasValue && UtcNow >= Next.Value;
		}

		/// <summary>
		/// Checks if the app may try to connect now, when the user asks to check again or the app starts. A refusal about the
		/// account allows one attempt every <see cref="CheckAgainInterval"/>; any other allows it at once.
		/// </summary>
		/// <param name="UtcNow">Now, in UTC.</param>
		/// <returns>If an attempt is allowed now.</returns>
		public bool CanCheckAgain(DateTime UtcNow)
		{
			if (!this.IsAboutAccount)
				return true;

			// A last attempt in the future means the phone's clock was turned back; the wait would never end.
			if (this.LastAttemptUtc > UtcNow + CheckAgainInterval)
				return true;

			return UtcNow >= this.CheckAgainAtUtc;
		}

		/// <summary>
		/// Checks if the refusal is about a provider and an account.
		/// </summary>
		/// <param name="OtherDomain">The provider's domain.</param>
		/// <param name="OtherAccount">The account.</param>
		/// <returns>If both are the same, ignoring case.</returns>
		public bool IsFor(string? OtherDomain, string? OtherAccount)
		{
			return string.Equals(this.Domain, OtherDomain ?? string.Empty, StringComparison.OrdinalIgnoreCase) &&
				string.Equals(this.Account, OtherAccount ?? string.Empty, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Works out how to say when a pause ends, in a time zone: with the time, rounded up to the minute, when the app
		/// knows it, and otherwise only the day.
		/// </summary>
		/// <param name="Zone">The phone's time zone.</param>
		/// <param name="UtcNow">Now, in UTC.</param>
		/// <returns>How to say it, and the end in the phone's time. Without a time, the end is the day only.</returns>
		public (ServerPauseWhen When, DateTime LocalEnd) DescribePauseEnd(TimeZoneInfo Zone, DateTime UtcNow)
		{
			DateTime LocalToday = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(UtcNow, DateTimeKind.Utc), Zone).Date;

			if (this.PauseEndUtc.HasValue)
			{
				DateTime LocalEnd = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(this.PauseEndUtc.Value, DateTimeKind.Utc), Zone);
				long PastMinute = LocalEnd.Ticks % TimeSpan.TicksPerMinute;
				if (PastMinute != 0)
					LocalEnd = LocalEnd.AddTicks(TimeSpan.TicksPerMinute - PastMinute);

				int DaysAhead = (LocalEnd.Date - LocalToday).Days;
				ServerPauseWhen When = DaysAhead <= 0 ? ServerPauseWhen.TodayAt : DaysAhead == 1 ? ServerPauseWhen.TomorrowAt : ServerPauseWhen.DateAt;

				return (When, LocalEnd);
			}

			DateTime EndDate = (this.PauseEndDate ?? LocalToday).Date;
			int Days = (EndDate - LocalToday).Days;
			ServerPauseWhen DayOnly = Days <= 0 ? ServerPauseWhen.LaterToday : Days == 1 ? ServerPauseWhen.Tomorrow : ServerPauseWhen.Date;

			return (DayOnly, EndDate);
		}

		/// <summary>
		/// Writes the refusal as text, so it can be kept across restarts.
		/// </summary>
		/// <returns>One line per value.</returns>
		public string ToStorage()
		{
			StringBuilder Text = new();

			AppendLine(Text, nameof(this.Kind), this.Kind.ToString());
			AppendLine(Text, nameof(this.Domain), this.Domain);
			AppendLine(Text, nameof(this.Account), this.Account);
			AppendLine(Text, nameof(this.ServerText), this.ServerText);
			AppendLine(Text, nameof(this.NetworkAddress), this.NetworkAddress);
			AppendLine(Text, nameof(this.FirstSeenUtc), FormatTime(this.FirstSeenUtc));
			AppendLine(Text, nameof(this.LastAttemptUtc), FormatTime(this.LastAttemptUtc));
			AppendLine(Text, nameof(this.PauseEndUtc), this.PauseEndUtc.HasValue ? FormatTime(this.PauseEndUtc.Value) : null);
			AppendLine(Text, nameof(this.PauseEndDate), this.PauseEndDate.HasValue ? FormatTime(this.PauseEndDate.Value) : null);

			return Text.ToString();
		}

		/// <summary>
		/// Reads a refusal written by <see cref="ToStorage"/>.
		/// </summary>
		/// <param name="Text">The text, or null.</param>
		/// <returns>The refusal, or null when there is none or the text can't be read.</returns>
		public static ServerRefusal? FromStorage(string? Text)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return null;

			Dictionary<string, string> Values = new(StringComparer.Ordinal);
			foreach (string Line in Text.Split('\n'))
			{
				string Trimmed = Line.TrimEnd('\r');
				int Separator = Trimmed.IndexOf('=');
				if (Separator > 0)
					Values[Trimmed[..Separator]] = Trimmed[(Separator + 1)..];
			}

			if (!Values.TryGetValue(nameof(Kind), out string? KindText) ||
				!Enum.TryParse(KindText, out ServerRefusalKind StoredKind) ||
				StoredKind == ServerRefusalKind.None ||
				!TryReadTime(Values, nameof(FirstSeenUtc), out DateTime? FirstSeen) || !FirstSeen.HasValue ||
				!TryReadTime(Values, nameof(LastAttemptUtc), out DateTime? LastAttempt) || !LastAttempt.HasValue ||
				!TryReadTime(Values, nameof(PauseEndUtc), out DateTime? PauseEnd) ||
				!TryReadTime(Values, nameof(PauseEndDate), out DateTime? PauseDate))
			{
				return null;
			}

			return new ServerRefusal(StoredKind,
				Values.GetValueOrDefault(nameof(Domain)) ?? string.Empty,
				Values.GetValueOrDefault(nameof(Account)) ?? string.Empty,
				Values.GetValueOrDefault(nameof(ServerText)) ?? string.Empty,
				string.IsNullOrEmpty(Values.GetValueOrDefault(nameof(NetworkAddress))) ? null : Values[nameof(NetworkAddress)],
				FirstSeen.Value,
				LastAttempt.Value,
				PauseEnd,
				PauseDate);
		}

		/// <summary>
		/// Adds a value on its own line. A missing value is left out.
		/// </summary>
		/// <param name="Text">The text to add to.</param>
		/// <param name="Name">The value's name.</param>
		/// <param name="Value">The value, on one line, or null.</param>
		private static void AppendLine(StringBuilder Text, string Name, string? Value)
		{
			if (Value is null)
				return;

			Text.Append(Name);
			Text.Append('=');
			Text.Append(Value.Replace('\r', ' ').Replace('\n', ' '));
			Text.Append('\n');
		}

		/// <summary>
		/// Writes a time in UTC as text that reads back exactly.
		/// </summary>
		/// <param name="Time">The time.</param>
		/// <returns>The text.</returns>
		private static string FormatTime(DateTime Time)
		{
			return DateTime.SpecifyKind(Time, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture);
		}

		/// <summary>
		/// Reads a time written by <see cref="FormatTime"/>, when it is there.
		/// </summary>
		/// <param name="Values">The values read.</param>
		/// <param name="Name">The value's name.</param>
		/// <param name="Time">The time in UTC, or null when it isn't there.</param>
		/// <returns>If the value is missing or reads as a time.</returns>
		private static bool TryReadTime(Dictionary<string, string> Values, string Name, out DateTime? Time)
		{
			Time = null;
			if (!Values.TryGetValue(Name, out string? Text) || string.IsNullOrEmpty(Text))
				return true;

			if (!DateTime.TryParse(Text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime Parsed))
				return false;

			Time = DateTime.SpecifyKind(Parsed.Kind == DateTimeKind.Local ? Parsed.ToUniversalTime() : Parsed, DateTimeKind.Utc);
			return true;
		}
	}
}
