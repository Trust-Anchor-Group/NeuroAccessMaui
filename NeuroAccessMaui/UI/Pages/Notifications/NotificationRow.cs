using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Notifications
{
	/// <summary>
	/// A row of the notification list: a request under Needs you, or something that only tells the user something. A swipe,
	/// or the remove button while the list is edited, removes it with <see cref="RemoveCommand"/>.
	/// </summary>
	public sealed partial class NotificationRow : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Creates a row.
		/// </summary>
		/// <param name="Id">The notification's identifier.</param>
		/// <param name="Kind">What the notification asks, if anything.</param>
		/// <param name="Channel">The notification's channel, which picks the icon of a notification that only informs.</param>
		/// <param name="Title">The notification's title.</param>
		/// <param name="Subtitle">The line under the title, if any.</param>
		/// <param name="TimeText">When the notification came, in words.</param>
		/// <param name="IsUnread">If the user has not read or opened it.</param>
		/// <param name="IsWaiting">If it is a request that waits for the user's answer, under Needs you.</param>
		/// <param name="RemoveCommand">The command that removes the row from the list, with the row as its parameter.</param>
		public NotificationRow(string Id, NotificationRequestKind Kind, string? Channel, string Title, string? Subtitle, string TimeText,
			bool IsUnread, bool IsWaiting, ICommand? RemoveCommand)
		{
			this.Id = Id;
			this.Kind = Kind;
			this.Channel = Channel?.Trim() ?? string.Empty;
			this.Title = Title;
			this.Subtitle = Subtitle;
			this.TimeText = TimeText;
			this.IsUnread = IsUnread;
			this.IsWaiting = IsWaiting;
			this.RemoveCommand = RemoveCommand;
		}

		/// <summary>
		/// Where the row sits among the rows of its section, which are drawn as one card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// The notification's identifier, which also keys the row's automation id.
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// What the notification asks, or <see cref="NotificationRequestKind.None"/> if it only informs.
		/// </summary>
		public NotificationRequestKind Kind { get; }

		/// <summary>
		/// The notification's channel.
		/// </summary>
		public string Channel { get; }

		/// <summary>
		/// The notification's title.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// The line under the title: why the request is made, or the notification's text.
		/// </summary>
		public string? Subtitle { get; }

		/// <summary>
		/// When the notification came: the time today, "Yesterday", the weekday in the last week, or else the date.
		/// </summary>
		public string TimeText { get; }

		/// <summary>
		/// If the user has not read or opened the notification. A dot shows it, and screen readers say it.
		/// </summary>
		public bool IsUnread { get; }

		/// <summary>
		/// If the row is a request that waits for the user's answer. Removing it asks first, and says what happens to the
		/// request.
		/// </summary>
		public bool IsWaiting { get; }

		/// <summary>
		/// The command that removes the row from the list, with the row as its parameter. The swipe and the remove button
		/// both use it, so the two ways behave alike.
		/// </summary>
		public ICommand? RemoveCommand { get; }

		/// <summary>
		/// What screen readers say for the remove button: that it removes this notification, by its title.
		/// </summary>
		public string RemoveDescription => ServiceRef.Localizer[nameof(AppResources.NotificationsRemoveItem), this.Title].Value;

		/// <summary>
		/// What screen readers say after the time: "Unread" for an unread notification, else nothing.
		/// </summary>
		public string? UnreadDescription => this.IsUnread ? ServiceRef.Localizer[nameof(AppResources.NotificationsUnreadLabel)].Value : null;

		/// <summary>
		/// The icon on the row's tile, which says what the notification is about.
		/// </summary>
		public Geometry Icon => this.Kind switch
		{
			NotificationRequestKind.ContractInvitation => KitIcons.Sign,
			NotificationRequestKind.ContractAccess => KitIcons.ContractSymbol,
			NotificationRequestKind.Signature => KitIcons.Sign,
			NotificationRequestKind.IdRequest => KitIcons.IdSymbol,
			NotificationRequestKind.PeerReview => KitIcons.Verified,
			NotificationRequestKind.ContactRequest => KitIcons.AddContact,
			NotificationRequestKind.ThingAccess => KitIcons.Thing,
			_ => this.Channel switch
			{
				Constants.PushChannels.Messages => KitIcons.Chats,
				Constants.PushChannels.Identities => KitIcons.IdSymbol,
				Constants.PushChannels.Contracts => KitIcons.ContractSymbol,
				Constants.PushChannels.EDaler => KitIcons.CreditsSymbol,
				Constants.PushChannels.Tokens => KitIcons.Token,
				Constants.PushChannels.Provisioning => KitIcons.Thing,
				_ => KitIcons.Notifications
			}
		};

		/// <summary>
		/// The colour of the row's tile: teal for signing and tokens, blue for contracts and peer reviews, the ID's colour for
		/// IDs, gold for credits, purple for people and things, and grey for the rest. Contracts, IDs, credits, tokens and
		/// things take the colours of their symbols on the app's QR codes. It always goes with the icon, so it never carries
		/// meaning alone.
		/// </summary>
		public Tint Tint => this.Kind switch
		{
			NotificationRequestKind.ContractInvitation or
			NotificationRequestKind.Signature => Tint.Teal,
			NotificationRequestKind.ContractAccess or
			NotificationRequestKind.PeerReview => Tint.Blue,
			NotificationRequestKind.IdRequest => Tint.Identity,
			NotificationRequestKind.ContactRequest => Tint.Purple,
			NotificationRequestKind.ThingAccess => Tint.Purple,
			_ => this.Channel switch
			{
				Constants.PushChannels.Tokens => Tint.Teal,
				Constants.PushChannels.Contracts => Tint.Blue,
				Constants.PushChannels.EDaler => Tint.Gold,
				Constants.PushChannels.Identities => Tint.Identity,
				Constants.PushChannels.Messages or Constants.PushChannels.Provisioning => Tint.Purple,
				_ => Tint.Grey
			}
		};

		/// <summary>
		/// Creates the row for a stored notification.
		/// </summary>
		/// <param name="Record">The notification.</param>
		/// <param name="Request">What it asks, or null if it only informs.</param>
		/// <param name="IsWaiting">If it is a request that waits for the user's answer.</param>
		/// <param name="RemoveCommand">The command that removes the row from the list.</param>
		/// <returns>The row.</returns>
		public static NotificationRow From(NotificationRecord Record, NotificationRequest? Request, bool IsWaiting, ICommand? RemoveCommand)
		{
			NotificationRequestKind Kind = Request?.Kind ?? NotificationRequestKind.None;
			string? Subtitle;

			if (Request?.Purpose is not null)
			{
				Subtitle = Kind == NotificationRequestKind.ContractInvitation
					? Request.Purpose
					: ServiceRef.Localizer[nameof(AppResources.NotificationsForPurpose), Request.Purpose].Value;
			}
			else
				Subtitle = string.IsNullOrWhiteSpace(Record.Body) ? null : Record.Body.Trim();

			return new NotificationRow(Record.Id, Kind, Record.Channel, Record.Title, Subtitle, TimeTextOf(Record.TimestampCreated),
				NotificationRequests.IsUnread(Record.State), IsWaiting, RemoveCommand);
		}

		/// <summary>
		/// Gets if the row matches a search: its title or its subtitle contains the text, ignoring case.
		/// </summary>
		/// <param name="Text">The text searched for.</param>
		/// <returns>If the row matches.</returns>
		public bool Matches(string Text)
		{
			return this.Title.Contains(Text, StringComparison.CurrentCultureIgnoreCase) ||
				(this.Subtitle?.Contains(Text, StringComparison.CurrentCultureIgnoreCase) ?? false);
		}

		/// <summary>
		/// Says when a notification came, as Home and the chats list do: the time today, "Yesterday", the weekday in the last
		/// week, or else the date.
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
