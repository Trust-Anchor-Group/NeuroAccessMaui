using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Data;

namespace NeuroAccessMaui.UI.Popups
{
	/// <summary>
	/// A searchable sheet of countries and their calling codes.
	/// </summary>
	public partial class SelectPhoneCodePopup : BottomSheetPopup
	{
		private SelectPhoneCodePopup(SelectPhoneCodeViewModel ViewModel)
		{
			this.InitializeComponent();
			this.KeepsOpeningHeight = true;
			this.BindingContext = ViewModel;
			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.ChangeContactChooseCountry)], null));
		}

		/// <summary>
		/// Opens the country list with the current country marked.
		/// </summary>
		/// <param name="Selected">The current country, if known.</param>
		/// <returns>The chosen country, or null if the sheet was dismissed.</returns>
		public static async Task<ISO_3166_Country?> PickAsync(ISO_3166_Country? Selected)
		{
			ServiceRef.PlatformSpecific.HideKeyboard();
			SelectPhoneCodeViewModel ViewModel = new(Selected);
			await ShowSheetAsync(new SelectPhoneCodePopup(ViewModel));
			return ViewModel.Picked;
		}

		/// <inheritdoc/>
		public override Task OnDisappearingAsync()
		{
			if (this.Search.IsFocused)
			{
				this.Search.Unfocus();
				ServiceRef.PlatformSpecific.HideKeyboard();
			}

			return base.OnDisappearingAsync();
		}
	}
}
