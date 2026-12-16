namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// How to say when a request was made.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ThingAskedDay
	{
		/// <summary>
		/// Today: the time is said.
		/// </summary>
		Today,

		/// <summary>
		/// Yesterday.
		/// </summary>
		Yesterday,

		/// <summary>
		/// In the last week: the weekday is said.
		/// </summary>
		ThisWeek,

		/// <summary>
		/// Earlier: the date is said.
		/// </summary>
		Earlier
	}
}
