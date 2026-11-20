namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// Who an answer to an access request applies to. These are the rule ranges the server offers for all three kinds of
	/// requests.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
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
		Anyone
	}
}
