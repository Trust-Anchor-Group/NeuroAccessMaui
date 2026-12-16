namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// How the end of a pause is said: with the time when the app knows it in the phone's time zone, and otherwise only the
	/// day.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ServerPauseWhen
	{
		/// <summary>
		/// Today at a time, such as "14:05".
		/// </summary>
		TodayAt,

		/// <summary>
		/// Tomorrow at a time, such as "tomorrow at 09:30".
		/// </summary>
		TomorrowAt,

		/// <summary>
		/// A later day at a time, such as "3 Dec at 09:30".
		/// </summary>
		DateAt,

		/// <summary>
		/// Later today, without a time.
		/// </summary>
		LaterToday,

		/// <summary>
		/// Tomorrow, without a time.
		/// </summary>
		Tomorrow,

		/// <summary>
		/// A later day, without a time, such as "3 Dec".
		/// </summary>
		Date
	}
}
