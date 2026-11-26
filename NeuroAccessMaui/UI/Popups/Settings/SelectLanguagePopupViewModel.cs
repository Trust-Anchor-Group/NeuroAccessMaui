using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UI.Popups.Settings
{
	public partial class SelectLanguagePopupViewModel : BasePopupViewModel
	{
		// Expose the supported languages.
		public ObservableCollection<ObservableLanguage> Languages { get; }

		[ObservableProperty]
		private string? selectedLanguageName;

		/// <summary>
		/// If a picked language is being applied. Another tap meanwhile is ignored.
		/// </summary>
		private bool isSwitching;

		public SelectLanguagePopupViewModel()
		{
			this.SelectedLanguageName = App.SelectedLanguage.Name;

			this.Languages = new ObservableCollection<ObservableLanguage>(
				App.SupportedLanguages.Select(l =>
					new ObservableLanguage(l, this.SelectLanguageAsync)
					{
						IsSelected = l.Name == this.SelectedLanguageName
					}));


		}


		public override Task OnAppearingAsync()
		{
			if (this.SelectedLanguageName is not null)
				WeakReferenceMessenger.Default.Send(new ScrollToLanguageMessage(this.SelectedLanguageName));

			return base.OnAppearingAsync();
		}

		[RelayCommand(AllowConcurrentExecutions = false)]
		private static async Task CloseAsync()
		{
			await ServiceRef.PopupService.PopAsync();
		}

		/// <summary>
		/// Shows the picked language as selected, and switches the app to it with <see cref="LanguageSwitch"/>: the picker
		/// closes, and the pages show the new language at once. Picking the language in use only closes the picker.
		/// </summary>
		/// <param name="LanguageName">The name of the picked language, such as "sv".</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		public async Task SelectLanguageAsync(string LanguageName)
		{
			// The rows call this directly rather than through the command, so a second tap is ignored here.
			if (this.isSwitching)
				return;

			// Find the language that matches the selection.
			LanguageInfo? SelectedLanguage = this.Languages.FirstOrDefault(Item => Item.Language.Name == LanguageName)?.Language;
			if (SelectedLanguage is null)
				return;

			// Update selection flags for visual feedback.
			foreach (ObservableLanguage Observable in this.Languages)
			{
				bool IsSelected = Observable.Language.Name == LanguageName;
				if (Observable.IsSelected != IsSelected)
					Observable.IsSelected = IsSelected;
			}

			// Update selected language property.
			this.SelectedLanguageName = SelectedLanguage.Name;

			this.isSwitching = true;
			try
			{
				await LanguageSwitch.ChangeAsync(SelectedLanguage, () => ServiceRef.PopupService.PopIfTopAsync(this));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
			finally
			{
				this.isSwitching = false;
			}
		}
	}
}
