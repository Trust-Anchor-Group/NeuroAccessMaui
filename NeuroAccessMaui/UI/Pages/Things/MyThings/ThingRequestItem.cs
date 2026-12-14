using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Services.Notification.Things;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;

namespace NeuroAccessMaui.UI.Pages.Things.MyThings
{
	/// <summary>
	/// A request under Needs you in My things: someone asks to connect to, read or control one of the user's things.
	/// </summary>
	public sealed partial class ThingRequestItem : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Creates the row of a request.
		/// </summary>
		/// <param name="Id">The request's notification record ID, or the older event's object ID.</param>
		/// <param name="Title">Who asks, what, and about which thing.</param>
		/// <param name="Subtitle">What the user decides, if anything is said.</param>
		/// <param name="TimeText">When the request was made, in words.</param>
		/// <param name="RequesterName">The name of the one who asks, if known, for their avatar.</param>
		/// <param name="ColorKey">A stable key for the colour of their avatar.</param>
		/// <param name="LegacyEvent">The request, when the app kept it the way it did before the notification records.</param>
		public ThingRequestItem(string Id, string Title, string? Subtitle, string TimeText, string? RequesterName, string ColorKey,
			ProvisioningNotificationEvent? LegacyEvent)
		{
			this.Id = Id;
			this.Title = Title;
			this.Subtitle = Subtitle;
			this.TimeText = TimeText;
			this.RequesterName = RequesterName;
			this.ColorKey = ColorKey;
			this.LegacyEvent = LegacyEvent;
		}

		/// <summary>
		/// The request's notification record ID, or the older event's object ID. It also keys the row's automation id.
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// The request, when the record holds one that can be read, so the request can be counted on its thing's row.
		/// </summary>
		public ThingAccessRequest? Request { get; init; }

		/// <summary>
		/// Who asks, what, and about which thing.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// What the user decides, if anything is said.
		/// </summary>
		public string? Subtitle { get; }

		/// <summary>
		/// When the request was made, in words.
		/// </summary>
		public string TimeText { get; }

		/// <summary>
		/// The name of the one who asks, if known. Their initials are shown.
		/// </summary>
		public string? RequesterName { get; }

		/// <summary>
		/// A stable key for the colour of the avatar.
		/// </summary>
		public string ColorKey { get; }

		/// <summary>
		/// The thing icon, shown when the one who asks is not known.
		/// </summary>
		public Geometry? Icon => string.IsNullOrEmpty(this.RequesterName) ? KitIcons.Thing : null;

		/// <summary>
		/// The request, when the app kept it the way it did before the notification records. It opens itself.
		/// </summary>
		public ProvisioningNotificationEvent? LegacyEvent { get; }

		/// <summary>
		/// Where the row sits in its card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;
	}
}
