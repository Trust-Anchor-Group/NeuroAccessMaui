using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Wallet.MyWallet
{
	/// <summary>
	/// A sheet that says what the wallet is for, opened from the question mark on the Wallet tab.
	/// </summary>
	public sealed class WalletExplainerPopup : BottomSheetPopup
	{
		/// <summary>
		/// Creates the sheet.
		/// </summary>
		public WalletExplainerPopup()
		{
			this.AutomationId = AutomationIds.PopupWalletMainExplain;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.WalletWhatIsIt)], null));
			this.Add(CreateText(ServiceRef.Localizer[nameof(AppResources.WalletExplanation)], "FontSizeMd", false));
			this.Add(CreateText(ServiceRef.Localizer[nameof(AppResources.WalletReservedExplanation)], "FontSizeMd", true));
		}

		/// <summary>
		/// Shows the sheet.
		/// </summary>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static Task ShowAsync()
		{
			return ShowSheetAsync(new WalletExplainerPopup());
		}
	}
}
