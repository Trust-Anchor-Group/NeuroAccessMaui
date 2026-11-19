namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// The phone's region, as the platform reports it, for writing numbers.
	/// </summary>
	/// <param name="LocaleName">The platform's locale, such as <c>en-US</c>, <c>en_SE</c> or <c>sv-SE-u-fw-mon</c>, or null when
	/// it isn't known.</param>
	/// <param name="DecimalSeparator">The decimal separator the platform uses for the locale, which its number keyboard
	/// types, or null to use the one .NET knows for the locale.</param>
	/// <param name="GroupSeparator">The thousands separator the platform uses for the locale, or null to use the one .NET
	/// knows for the locale.</param>
	public sealed record RegionFormat(string? LocaleName, string? DecimalSeparator, string? GroupSeparator);
}
