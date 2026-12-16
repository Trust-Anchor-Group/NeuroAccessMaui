namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// What made the server forget the answers about a thing, which decides which requests and answers it forgot.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ThingAccessClearing
	{
		/// <summary>
		/// The owner reset the thing's access. For the whole thing, the server forgets the rules to connect to it and to read
		/// or control it and every node behind it; for a node, only that node's rules to read or control it.
		/// </summary>
		Reset,

		/// <summary>
		/// The owner released the thing. For the whole thing, the server forgets the rules to connect to it and to read or
		/// control the thing itself, but not its nodes, which are released one by one; for a node, only that node's rules.
		/// </summary>
		Release
	}
}
