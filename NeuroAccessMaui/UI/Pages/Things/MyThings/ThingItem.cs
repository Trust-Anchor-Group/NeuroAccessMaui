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
		{
			this.Thing = Thing;
			this.Name = string.IsNullOrWhiteSpace(Thing.FriendlyName) ? Thing.BareJid.Value : Thing.FriendlyName;
			this.RowKey = Thing.ObjectId ?? Thing.ThingNotificationCategoryKey;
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
		/// If the thing is the user's own.
		/// </summary>
		public bool IsOwn => this.Thing.Owner ?? false;

		/// <summary>
		/// The thing's state, in words.
		/// </summary>
		[ObservableProperty]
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
