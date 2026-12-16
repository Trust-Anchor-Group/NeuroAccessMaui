namespace NeuroAccessMaui.UI.Pages.Things
{
	/// <summary>
	/// What a thing says about one of its values, as a reading shows it: nothing when the value is a plain reading, else a
	/// word on a chip.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The flags are those of the sensor data quality of service.
	/// </remarks>
	public enum ThingReadingQuality
	{
		/// <summary>
		/// A plain reading.
		/// </summary>
		Normal,

		/// <summary>
		/// The value is estimated, not read.
		/// </summary>
		Estimated,

		/// <summary>
		/// The value is missing.
		/// </summary>
		Missing,

		/// <summary>
		/// The thing warns about the value.
		/// </summary>
		Warning,

		/// <summary>
		/// The thing reports an error for the value.
		/// </summary>
		Error
	}
}
