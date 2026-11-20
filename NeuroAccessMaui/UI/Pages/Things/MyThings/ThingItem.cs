using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Things.MyThings
{
	/// <summary>
	/// A thing in My things: its name, and whether it is online, in words on a chip.
	/// </summary>
	public sealed partial class ThingItem : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Creates the row of a thing.
		/// </summary>
		/// <param name="Thing">The thing, as the app keeps it.</param>
		public ThingItem(ContactInfo Thing)
			: this(Thing, null)
		{
		}

		/// <summary>
		/// Creates the row of a thing, with what it shows on its right.
		/// </summary>
		/// <param name="Thing">The thing, as the app keeps it.</param>
		/// <param name="Value">How many things are behind it, or its main value from the last time its page read it, or null.</param>
		public ThingItem(ContactInfo Thing, string? Value)
		{
			this.Thing = Thing;
			this.Name = string.IsNullOrWhiteSpace(Thing.FriendlyName) ? Thing.BareJid.Value : Thing.FriendlyName;
			this.RowKey = Thing.ObjectId ?? Thing.ThingNotificationCategoryKey;
			this.Value = Value;
			this.UpdateStatus();
		}

		/// <summary>
		/// The thing, as the app keeps it.
		/// </summary>
		public ContactInfo Thing { get; }

		/// <summary>
		/// The thing's name.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// A stable key for the row's automation id: the stored thing's object ID.
		/// </summary>
		public string RowKey { get; }

		/// <summary>
		/// How many things are behind it, or its main value from the last time its page read it, or null to show none.
		/// </summary>
		public string? Value { get; }

		/// <summary>
		/// If the row shows a value.
		/// </summary>
		public bool HasValue => !string.IsNullOrEmpty(this.Value);

		/// <summary>
		/// What screen readers say for the right of the row: the value, if any, the state, and how many requests about the
		/// thing wait, if any.
		/// </summary>
		public string SpokenTrailing => string.Join(", ", new[] { this.Value, this.StatusText, this.RequestsText }
			.Where(Part => !string.IsNullOrEmpty(Part)));

		/// <summary>
		/// How many requests about the thing wait for the user, as Needs you lists them.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasRequests))]
		[NotifyPropertyChangedFor(nameof(RequestsBadge))]
		[NotifyPropertyChangedFor(nameof(RequestsText))]
		[NotifyPropertyChangedFor(nameof(SpokenTrailing))]
		private int requestCount;

		/// <summary>
		/// If requests about the thing wait, so the row shows a badge.
		/// </summary>
		public bool HasRequests => this.RequestCount > 0;

		/// <summary>
		/// The badge's text: how many requests wait.
		/// </summary>
		public string RequestsBadge => ThingRowRules.BadgeText(this.RequestCount) ?? string.Empty;

		/// <summary>
		/// How many requests wait, in words, as screen readers say it, or empty when none do.
		/// </summary>
		public string RequestsText => ThingRowRules.WaitingKey(this.RequestCount) is string Key
			? ServiceRef.Localizer[Key, this.RequestCount].Value
			: string.Empty;

		/// <summary>
		/// If the thing is the user's own.
		/// </summary>
		public bool IsOwn => this.Thing.Owner ?? false;

		/// <summary>
		/// The thing's state, in words.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SpokenTrailing))]
		private string statusText = string.Empty;

		/// <summary>
		/// The colour family of the state's chip.
		/// </summary>
		[ObservableProperty]
		private Tint statusTint = Tint.Grey;

		/// <summary>
		/// Where the row sits in its card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// Shows the thing's state as the app knows it now.
		/// </summary>
		public void UpdateStatus()
		{
			ThingStatus Status = ThingPresence.StatusOf(this.Thing.BareJid);

			this.StatusText = ServiceRef.Localizer[ThingStatusRules.TextKey(Status)];
			this.StatusTint = ThingStatusRules.TintOf(Status);
		}
	}
}
