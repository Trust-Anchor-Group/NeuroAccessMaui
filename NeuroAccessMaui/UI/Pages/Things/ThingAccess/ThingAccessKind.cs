namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// What someone asks to do with one of the user's things. The server that keeps the thing's rules asks the owner, and the
	/// owner's answer becomes a rule there.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ThingAccessKind
	{
		/// <summary>
		/// Someone asks to connect to the thing: to see when it is online, and to chat with it.
		/// </summary>
		Connect,

		/// <summary>
		/// Someone asks to read the thing's values.
		/// </summary>
		Read,

		/// <summary>
		/// Someone asks to control the thing, by changing its settings.
		/// </summary>
		Control
	}
}
