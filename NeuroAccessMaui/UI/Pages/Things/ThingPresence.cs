using NeuroAccessMaui.Services;
using Waher.Networking.XMPP;

namespace NeuroAccessMaui.UI.Pages.Things
{
	/// <summary>
	/// What the app knows about the connection to a thing: whether the user follows it, and whether it is online.
	/// </summary>
	public static class ThingPresence
	{
		/// <summary>
		/// Gets the state to show for a thing, from its entry in the app's contacts on the server.
		/// </summary>
		/// <param name="BareJid">The thing's address.</param>
		/// <returns>The state.</returns>
		public static ThingStatus StatusOf(string BareJid)
		{
			RosterItem? Item = GetItem(BareJid);

			if (Item is null)
				return ThingStatusRules.Decide(false, false, false, false);

			bool CanSeeOnline = Item.State is SubscriptionState.To or SubscriptionState.Both;
			bool IsAsking = Item.PendingSubscription == PendingSubscription.Subscribe;
			bool IsOnline = Item.HasLastPresence && Item.LastPresence.IsOnline;

			return ThingStatusRules.Decide(true, CanSeeOnline, IsAsking, IsOnline);
		}

		/// <summary>
		/// Gets the full address the thing is online at, which readings and controls are sent to.
		/// </summary>
		/// <param name="BareJid">The thing's address.</param>
		/// <returns>The full address, or null if the thing is not online.</returns>
		public static string? FullJidOf(string BareJid)
		{
			RosterItem? Item = GetItem(BareJid);

			if (Item is null || !Item.HasLastPresence || !Item.LastPresence.IsOnline)
				return null;

			return Item.LastPresenceFullJid;
		}

		/// <summary>
		/// Gets the thing's entry in the app's contacts on the server.
		/// </summary>
		/// <param name="BareJid">The thing's address.</param>
		/// <returns>The entry, or null if there is none or the app can't tell.</returns>
		private static RosterItem? GetItem(string BareJid)
		{
			if (string.IsNullOrEmpty(BareJid))
				return null;

			try
			{
				return ServiceRef.XmppService.GetRosterItem(BareJid);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}
	}
}
