namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// Who an answer to an access request applies to. The first three are the rule ranges the server offers for all three
	/// kinds of requests. The token scopes apply to requests to read or control, for the tokens the request carries.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The values are stored with the answers given, so new ones go last.
	/// </remarks>
	public enum ThingAccessScope
	{
		/// <summary>
		/// Only the one who asked.
		/// </summary>
		Caller,

		/// <summary>
		/// Anyone with an address at the same domain as the one who asked.
		/// </summary>
		Domain,

		/// <summary>
		/// Anyone.
		/// </summary>
		Anyone,

		/// <summary>
		/// Anyone who shows the same user token as the one who asked.
		/// </summary>
		User,

		/// <summary>
		/// Anyone who shows the same service token as the one who asked.
		/// </summary>
		Service,

		/// <summary>
		/// Anyone who shows the same device token as the one who asked.
		/// </summary>
		Device
	}
}
