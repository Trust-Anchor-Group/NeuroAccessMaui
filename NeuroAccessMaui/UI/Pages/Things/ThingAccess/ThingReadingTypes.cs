namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// The kinds of values someone can be allowed to read from a thing. The values are those of the sensor data field types
	/// the server uses, so a mask converts directly.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	[Flags]
	public enum ThingReadingTypes
	{
		/// <summary>
		/// No values.
		/// </summary>
		None = 0,

		/// <summary>
		/// Values as they are now, such as a temperature.
		/// </summary>
		Now = 1,

		/// <summary>
		/// Values that tell what the thing is, such as a serial number.
		/// </summary>
		Identity = 2,

		/// <summary>
		/// Values that tell the thing's status, such as a battery warning.
		/// </summary>
		Status = 4,

		/// <summary>
		/// Values the thing calculates from others.
		/// </summary>
		Calculated = 8,

		/// <summary>
		/// The highest and lowest values over a time.
		/// </summary>
		Peaks = 16,

		/// <summary>
		/// Values from earlier times.
		/// </summary>
		History = 32,

		/// <summary>
		/// Every kind of value.
		/// </summary>
		All = Now | Identity | Status | Calculated | Peaks | History
	}
}
