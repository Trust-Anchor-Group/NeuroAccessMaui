using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Things
{
	/// <summary>
	/// Decides the state a thing is shown in, and how its chip says it. Status is never shown by colour alone, so every state
	/// has its word.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ThingStatusRules
	{
		/// <summary>
		/// Decides the state of a thing from what the app knows about the connection to it.
		/// </summary>
		/// <param name="IsInContacts">If the thing is among the app's contacts, so the app follows it.</param>
		/// <param name="CanSeeOnline">If the thing lets the user see when it is online.</param>
		/// <param name="IsAsking">If the user asked to see when it is online, and that is not answered yet.</param>
		/// <param name="IsOnline">If the thing was last seen online.</param>
		/// <returns>The state to show.</returns>
		public static ThingStatus Decide(bool IsInContacts, bool CanSeeOnline, bool IsAsking, bool IsOnline)
		{
			if (IsOnline)
				return ThingStatus.Online;

			if (!IsInContacts)
				return ThingStatus.NotConnected;

			if (CanSeeOnline)
				return ThingStatus.Offline;

			return IsAsking ? ThingStatus.WaitingForOwner : ThingStatus.NotConnected;
		}

		/// <summary>
		/// Gets the name of the localized word for a state.
		/// </summary>
		/// <param name="Status">The state.</param>
		/// <returns>The name of the text.</returns>
		public static string TextKey(ThingStatus Status)
		{
			return Status switch
			{
				ThingStatus.Online => nameof(AppResources.ChatOnline),
				ThingStatus.Offline => nameof(AppResources.Offline),
				ThingStatus.WaitingForOwner => nameof(AppResources.ThingStatusWaiting),
				_ => nameof(AppResources.ThingStatusNotConnected)
			};
		}

		/// <summary>
		/// Gets the tint of a state's chip: teal when online, orange while waiting, grey otherwise.
		/// </summary>
		/// <param name="Status">The state.</param>
		/// <returns>The tint.</returns>
		public static Tint TintOf(ThingStatus Status)
		{
			return Status switch
			{
				ThingStatus.Online => Tint.Teal,
				ThingStatus.WaitingForOwner => Tint.Orange,
				_ => Tint.Grey
			};
		}
	}
}
