namespace NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace
{
	/// <summary>
	/// The unit a size is written in. Each has its own localized text, such as "{0} MB".
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum SizeUnit
	{
		/// <summary>
		/// Kilobytes, 1024 bytes each.
		/// </summary>
		Kilobytes,

		/// <summary>
		/// Megabytes, 1024 kilobytes each.
		/// </summary>
		Megabytes,

		/// <summary>
		/// Gigabytes, 1024 megabytes each.
		/// </summary>
		Gigabytes
	}
}
