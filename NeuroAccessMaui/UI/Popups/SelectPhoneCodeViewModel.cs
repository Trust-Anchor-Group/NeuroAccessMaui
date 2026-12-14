using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UI.Popups
{
	/// <summary>
	/// Filters the countries shown in the calling code sheet and records the user's choice.
	/// </summary>
	public sealed partial class SelectPhoneCodeViewModel : BasePopupViewModel
	{
		private readonly PhoneCountryOption[] countries;

		/// <summary>
		/// Creates the list, identifying the current country by its ISO code.
		/// </summary>
		/// <param name="Selected">The current country, if known.</param>
		public SelectPhoneCodeViewModel(ISO_3166_Country? Selected)
		{
			this.countries = [.. ISO_3166_1.Countries.Select(Country =>
				new PhoneCountryOption(Country, Country.Alpha2 == Selected?.Alpha2))];
		}

		/// <summary>
		/// The text in the search field.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Matches))]
		private string? query;

		/// <summary>
		/// Countries matching the current search.
		/// </summary>
		public PhoneCountryOption[] Matches
		{
			get
			{
				string Query = this.Query?.Trim() ?? string.Empty;
				if (Query.Length == 0)
					return this.countries;

				return [.. this.countries.Where(Option => PhoneCountrySearch.Matches(Option.Country.Name,
					Option.Country.Alpha2, Option.Country.Alpha3, Option.Country.DialCode, Query,
					LocalizationManager.Current.CurrentCulture))];
			}
		}

		/// <summary>
		/// The country picked, or null when the user closed the list without choosing.
		/// </summary>
		public ISO_3166_Country? Picked { get; private set; }

		[RelayCommand]
		private async Task ChooseAsync(ISO_3166_Country Country)
		{
			this.Picked = Country;
			await ServiceRef.PopupService.PopIfTopAsync(this);
		}
	}
}
