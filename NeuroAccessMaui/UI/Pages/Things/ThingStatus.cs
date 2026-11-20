namespace NeuroAccessMaui.UI.Pages.Things
{
	/// <summary>
	/// The state a thing is shown in, in My things and on the thing's page.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ThingStatus
	{
		/// <summary>
		/// The thing is online.
		/// </summary>
		Online,

		/// <summary>
		/// The user can see when the thing is online, and it is not.
		/// </summary>
		Offline,

		/// <summary>
		/// The user asked to connect to the thing, and its owner has not answered yet.
		/// </summary>
		WaitingForOwner,

		/// <summary>
		/// The user is not connected to the thing, so the app can't tell if it is online.
		/// </summary>
		NotConnected
	}
}
