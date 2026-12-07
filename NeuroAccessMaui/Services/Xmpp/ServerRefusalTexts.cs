using System.Globalization;
using System.Text;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Popups.OnboardingHelp;

namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// The words the app uses when the server says no, and the two ways the user passes the details to support: copied, or
	/// in an email to the app's support address.
	/// </summary>
	/// <remarks>
	/// The texts never name the server, the provider or its domain, and never show the server's own words or the network
	/// address. Those are only in the details for support.
	/// </remarks>
	public static class ServerRefusalTexts
	{
		/// <summary>
		/// The connection bar's message, such as "Connection paused until 14:05.".
		/// </summary>
		/// <param name="Refusal">What the server said no to.</param>
		/// <returns>The message.</returns>
		public static string BarText(ServerRefusal Refusal)
		{
			return Refusal.Kind switch
			{
				ServerRefusalKind.Paused => ServiceRef.Localizer[nameof(AppResources.ServerPausedBar), UntilPhrase(Refusal)],
				ServerRefusalKind.Blocked => ServiceRef.Localizer[nameof(AppResources.ServerBlockedBar)],
				ServerRefusalKind.TurnedOff => ServiceRef.Localizer[nameof(AppResources.ServerTurnedOffBar)],
				ServerRefusalKind.LostAccess => ServiceRef.Localizer[nameof(AppResources.ServerLostAccessBar)],
				_ => string.Empty
			};
		}

		/// <summary>
		/// When a pause ends, as the connection bar says it after "until": "14:05", "tomorrow at 09:30", "3 Dec at 09:30",
		/// "later today", "tomorrow" or "3 Dec".
		/// </summary>
		/// <param name="Refusal">The pause.</param>
		/// <returns>The words.</returns>
		public static string UntilPhrase(ServerRefusal Refusal)
		{
			(ServerPauseWhen When, DateTime LocalEnd) = Refusal.DescribePauseEnd(TimeZoneInfo.Local, DateTime.UtcNow);

			return When switch
			{
				ServerPauseWhen.TodayAt => ServiceRef.Localizer[nameof(AppResources.ServerUntilTodayAt), TimeText(LocalEnd)],
				ServerPauseWhen.TomorrowAt => ServiceRef.Localizer[nameof(AppResources.ServerUntilTomorrowAt), TimeText(LocalEnd)],
				ServerPauseWhen.DateAt => ServiceRef.Localizer[nameof(AppResources.ServerUntilDateAt), DateText(LocalEnd), TimeText(LocalEnd)],
				ServerPauseWhen.Tomorrow => ServiceRef.Localizer[nameof(AppResources.ServerUntilTomorrow)],
				ServerPauseWhen.Date => ServiceRef.Localizer[nameof(AppResources.ServerUntilDate), DateText(LocalEnd)],
				_ => ServiceRef.Localizer[nameof(AppResources.ServerUntilLaterToday)]
			};
		}

		/// <summary>
		/// When a pause ends, as a sentence says it: "at 14:05", "tomorrow at 09:30", "on 3 Dec at 09:30", "later today",
		/// "tomorrow" or "on 3 Dec".
		/// </summary>
		/// <param name="Refusal">The pause.</param>
		/// <returns>The words.</returns>
		public static string AtPhrase(ServerRefusal Refusal)
		{
			(ServerPauseWhen When, DateTime LocalEnd) = Refusal.DescribePauseEnd(TimeZoneInfo.Local, DateTime.UtcNow);

			return When switch
			{
				ServerPauseWhen.TodayAt => ServiceRef.Localizer[nameof(AppResources.ServerAtTodayAt), TimeText(LocalEnd)],
				ServerPauseWhen.TomorrowAt => ServiceRef.Localizer[nameof(AppResources.ServerAtTomorrowAt), TimeText(LocalEnd)],
				ServerPauseWhen.DateAt => ServiceRef.Localizer[nameof(AppResources.ServerAtDateAt), DateText(LocalEnd), TimeText(LocalEnd)],
				ServerPauseWhen.Tomorrow => ServiceRef.Localizer[nameof(AppResources.ServerAtTomorrow)],
				ServerPauseWhen.Date => ServiceRef.Localizer[nameof(AppResources.ServerAtDate), DateText(LocalEnd)],
				_ => ServiceRef.Localizer[nameof(AppResources.ServerAtLaterToday)]
			};
		}

		/// <summary>
		/// What the sign-up steps that send codes say when the code service said no.
		/// </summary>
		/// <param name="Refusal">What the code service said no to.</param>
		/// <returns>The text.</returns>
		public static string CodesText(ServerRefusal Refusal)
		{
			return Refusal.Kind == ServerRefusalKind.Blocked
				? ServiceRef.Localizer[nameof(AppResources.SignUpCodesBlocked)]
				: ServiceRef.Localizer[nameof(AppResources.SignUpCodesPaused), AtPhrase(Refusal)];
		}

		/// <summary>
		/// What the sign-up says when the provider said no to creating or moving an account.
		/// </summary>
		/// <param name="Refusal">What the provider said no to.</param>
		/// <returns>The text.</returns>
		public static string SignUpText(ServerRefusal Refusal)
		{
			return Refusal.Kind == ServerRefusalKind.Blocked
				? ServiceRef.Localizer[nameof(AppResources.SignUpNetworkBlocked)]
				: ServiceRef.Localizer[nameof(AppResources.SignUpNetworkPaused), AtPhrase(Refusal)];
		}

		/// <summary>
		/// The text of the button that checks again: "Check again", or "Check again at 14:20" while the user waits.
		/// </summary>
		/// <param name="Refusal">What the server said no to.</param>
		/// <returns>The text.</returns>
		public static string CheckAgainText(ServerRefusal Refusal)
		{
			if (Refusal.CanCheckAgain(DateTime.UtcNow))
				return ServiceRef.Localizer[nameof(AppResources.ServerCheckAgain)];

			DateTime At = Refusal.CheckAgainAtUtc.ToLocalTime();
			long PastMinute = At.Ticks % TimeSpan.TicksPerMinute;
			if (PastMinute != 0)
				At = At.AddTicks(TimeSpan.TicksPerMinute - PastMinute);

			return ServiceRef.Localizer[nameof(AppResources.ServerCheckAgainAt), TimeText(At)];
		}

		/// <summary>
		/// When the app first got the answer, such as "Today, 13:41" or "29 Nov, 13:41".
		/// </summary>
		/// <param name="Refusal">What the server said no to.</param>
		/// <returns>The text.</returns>
		public static string SinceText(ServerRefusal Refusal)
		{
			DateTime Local = Refusal.FirstSeenUtc.ToLocalTime();

			if (Local.Date == DateTime.Today)
				return ServiceRef.Localizer[nameof(AppResources.ServerSinceToday), TimeText(Local)];

			return ServiceRef.Localizer[nameof(AppResources.ServerSinceDate), DateText(Local), TimeText(Local)];
		}

		/// <summary>
		/// The details for support, as plain text: what happened, the provider, the account, the network address, the
		/// server's own words, when it was first seen, and the app's version and platform.
		/// </summary>
		/// <param name="Refusal">What the server said no to.</param>
		/// <returns>The details.</returns>
		public static string DetailsText(ServerRefusal Refusal)
		{
			StringBuilder Text = new();

			Text.AppendLine(BarText(Refusal));
			Text.AppendLine();

			AppendDetail(Text, nameof(AppResources.ServerDetailsProvider), Refusal.Domain);
			AppendDetail(Text, nameof(AppResources.ServerDetailAccount), Refusal.Account);
			AppendDetail(Text, nameof(AppResources.ServerDetailNetwork), Refusal.NetworkAddress);
			AppendDetail(Text, nameof(AppResources.ServerDetailsServerText), Refusal.ServerText);

			DateTime FirstSeen = DateTime.SpecifyKind(Refusal.FirstSeenUtc, DateTimeKind.Utc);
			string FirstSeenText = FirstSeen.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) + " (" +
				FirstSeen.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC)";
			AppendDetail(Text, nameof(AppResources.ServerDetailsFirstSeen), FirstSeenText);

			string AppText = AppInfo.VersionString + " (" + AppInfo.BuildString + "), " + DeviceInfo.Platform.ToString() + " " +
				DeviceInfo.VersionString;
			AppendDetail(Text, nameof(AppResources.ServerDetailsApp), AppText);

			return Text.ToString().TrimEnd();
		}

		/// <summary>
		/// Copies the details for support, and says so.
		/// </summary>
		/// <param name="Refusal">What the server said no to.</param>
		/// <returns>A task that completes when the details are copied.</returns>
		public static async Task CopyDetailsAsync(ServerRefusal Refusal)
		{
			try
			{
				await Clipboard.Default.SetTextAsync(DetailsText(Refusal));
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertServerCopyFailedTitle)]);
			}
		}

		/// <summary>
		/// Opens a mail to the app's support address, with the details in it.
		/// </summary>
		/// <param name="Refusal">What the server said no to.</param>
		/// <returns>A task that completes when the mail app has opened, or the user was told it couldn't.</returns>
		public static async Task EmailSupportAsync(ServerRefusal Refusal)
		{
			string Address = OnboardingHelpViewModel.SupportAddress;
			string Subject = ServiceRef.Localizer[nameof(AppResources.ServerSupportSubject)];
			string Body = DetailsText(Refusal);
			string MailTo = "mailto:" + Address + "?subject=" + Uri.EscapeDataString(Subject) + "&body=" + Uri.EscapeDataString(Body);

			bool Opened;
			try
			{
				Opened = await Launcher.Default.OpenAsync(new Uri(MailTo));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				Opened = false;
			}

			if (!Opened)
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertServerNoEmailAppTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertServerEmailInsteadBody), Address]);
			}
		}

		/// <summary>
		/// A time in the phone's short format, such as "14:05" or "2:05 PM".
		/// </summary>
		/// <param name="Time">The time.</param>
		/// <returns>The text.</returns>
		private static string TimeText(DateTime Time)
		{
			return Time.ToString("t", CultureInfo.CurrentCulture);
		}

		/// <summary>
		/// A day and a short month, in the phone's order, such as "3 Dec" or "Dec 3".
		/// </summary>
		/// <param name="Date">The day.</param>
		/// <returns>The text.</returns>
		private static string DateText(DateTime Date)
		{
			string Pattern = CultureInfo.CurrentCulture.DateTimeFormat.MonthDayPattern.Replace("MMMM", "MMM", StringComparison.Ordinal);
			return Date.ToString(Pattern, CultureInfo.CurrentCulture);
		}

		/// <summary>
		/// Adds a line with a label and a value, when there is a value.
		/// </summary>
		/// <param name="Text">The text to add to.</param>
		/// <param name="LabelKey">The resource key of the label.</param>
		/// <param name="Value">The value, or null.</param>
		private static void AppendDetail(StringBuilder Text, string LabelKey, string? Value)
		{
			if (string.IsNullOrWhiteSpace(Value))
				return;

			Text.Append(ServiceRef.Localizer[LabelKey]);
			Text.Append(": ");
			Text.AppendLine(Value);
		}
	}
}
