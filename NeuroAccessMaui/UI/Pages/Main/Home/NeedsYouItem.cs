using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// A row under Needs you on Home: a notification that asks the user to answer something, or the user's application for a
	/// Personal ID when it needs changes.
	/// </summary>
	public sealed partial class NeedsYouItem : ObservableObject, IListCardItem
	{
		/// <summary>
		/// The identifier of the row for the application for a Personal ID, which keys its automation id. Notifications have
		/// identifiers of their own, which never take this form.
		/// </summary>
		public const string ApplicationId = "idapplication";

		/// <summary>
		/// Creates a row.
		/// </summary>
		/// <param name="Id">The notification's identifier.</param>
		/// <param name="Kind">What the notification asks.</param>
		/// <param name="Title">The notification's title.</param>
		/// <param name="Subtitle">The notification's text, if any.</param>
		/// <param name="TimeText">When the notification came, in words.</param>
		public NeedsYouItem(string Id, NeedsYouKind Kind, string Title, string? Subtitle, string TimeText)
		{
			this.Id = Id;
			this.Kind = Kind;
			this.Title = Title;
			this.Subtitle = Subtitle;
			this.TimeText = TimeText;
		}

		/// <summary>
		/// Where the row sits among the rows under Needs you, which are drawn as one card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// The notification's identifier, or <see cref="ApplicationId"/> for the application, which also keys the row's
		/// automation id.
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// What the notification asks.
		/// </summary>
		public NeedsYouKind Kind { get; }

		/// <summary>
		/// The notification's title.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// The notification's text, if any.
		/// </summary>
		public string? Subtitle { get; }

		/// <summary>
		/// When the notification came: the time today, "Yesterday", the weekday in the last week, or else the date.
		/// </summary>
		public string TimeText { get; }

		/// <summary>
		/// The icon on the row's tile, which says what kind of request it is.
		/// </summary>
		public Geometry Icon => this.Kind switch
		{
			NeedsYouKind.Contract => KitIcons.Sign,
			NeedsYouKind.ContractAccess => KitIcons.ContractSymbol,
			NeedsYouKind.Signature => KitIcons.Sign,
			NeedsYouKind.IdRequest => KitIcons.IdSymbol,
			NeedsYouKind.ContactRequest => KitIcons.AddContact,
			NeedsYouKind.ThingAccess => KitIcons.Thing,
			NeedsYouKind.IdApplication => KitIcons.IdSymbol,
			_ => KitIcons.Notifications
		};

		/// <summary>
		/// The colour of the row's tile: teal for signing, blue for contracts, the ID's colour for IDs and ID applications,
		/// and purple for people and things. Contracts, IDs and things take the colours of their symbols on the app's QR
		/// codes.
		/// </summary>
		public Tint Tint => this.Kind switch
		{
			NeedsYouKind.Contract or NeedsYouKind.Signature => Tint.Teal,
			NeedsYouKind.ContractAccess => Tint.Blue,
			NeedsYouKind.IdRequest => Tint.Identity,
			NeedsYouKind.ContactRequest => Tint.Purple,
			NeedsYouKind.ThingAccess => Tint.Purple,
			NeedsYouKind.IdApplication => Tint.Identity,
			_ => Tint.Grey
		};

		/// <summary>
		/// Creates the row for a stored notification.
		/// </summary>
		/// <param name="Record">The notification.</param>
		/// <param name="Kind">What the notification asks, from <see cref="NeedsYouClassifier"/>.</param>
		/// <returns>The row.</returns>
		public static NeedsYouItem From(NotificationRecord Record, NeedsYouKind Kind)
		{
			string? Body = string.IsNullOrWhiteSpace(Record.Body) ? null : Record.Body.Trim();
			return new NeedsYouItem(Record.Id, Kind, Record.Title, Body, TimeTextOf(Record.TimestampCreated));
		}

		/// <summary>
		/// Creates the row that says the user's application for a Personal ID needs changes. It opens the application, not a
		/// notification.
		/// </summary>
		/// <param name="Title">What the row says, such as "Your ID application needs changes".</param>
		/// <param name="Subtitle">What the reviewer asked for, in the words of the application card, if anything.</param>
		/// <param name="ReviewedUtc">When the review came, in UTC, if known.</param>
		/// <returns>The row.</returns>
		public static NeedsYouItem ForApplication(string Title, string? Subtitle, DateTime? ReviewedUtc)
		{
			string? Body = string.IsNullOrWhiteSpace(Subtitle) ? null : Subtitle.Trim();
			string When = ReviewedUtc.HasValue ? TimeTextOf(ReviewedUtc.Value) : string.Empty;

			return new NeedsYouItem(ApplicationId, NeedsYouKind.IdApplication, Title, Body, When);
		}

		/// <summary>
		/// Says when a notification came, as the chats list does: the time today, "Yesterday", the weekday in the last week,
		/// or else the date.
		/// </summary>
		/// <param name="Utc">When the notification came, in UTC.</param>
		/// <returns>The text.</returns>
		private static string TimeTextOf(DateTime Utc)
		{
			if (Utc == DateTime.MinValue)
				return string.Empty;

			DateTime Local = DateTime.SpecifyKind(Utc, DateTimeKind.Utc).ToLocalTime();
			DateTime Today = DateTime.Today;

			if (Local.Date == Today)
				return Local.ToString("t", CultureInfo.CurrentCulture);

			if (Local.Date == Today.AddDays(-1))
				return ServiceRef.Localizer[nameof(AppResources.Yesterday)];

			if (Local.Date > Today.AddDays(-7))
				return Local.ToString("dddd", CultureInfo.CurrentCulture);

			return Local.ToString("d", CultureInfo.CurrentCulture);
		}
	}
}
