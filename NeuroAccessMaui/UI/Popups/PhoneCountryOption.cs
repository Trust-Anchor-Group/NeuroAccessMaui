using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Data;

namespace NeuroAccessMaui.UI.Popups
{
	/// <summary>
	/// One country in the calling code list. Countries can share a calling code.
	/// </summary>
	/// <param name="Country">The country to choose.</param>
	/// <param name="IsSelected">Whether this is the current country.</param>
	public sealed record PhoneCountryOption(ISO_3166_Country Country, bool IsSelected)
	{
		/// <summary>
		/// The country name, calling code and selection state for screen readers.
		/// </summary>
		public string SpokenName => ServiceRef.Localizer[
			this.IsSelected ? nameof(AppResources.FormOptionSelected) : nameof(AppResources.FormOptionNotSelected),
			$"{this.Country.Name}, +{this.Country.DialCode}"];
	}
}
