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
			this.Add(CreateBodyText(ServiceRef.Localizer[nameof(AppResources.WalletExplanation)], false));
			this.Add(CreateBodyText(ServiceRef.Localizer[nameof(AppResources.WalletReservedExplanation)], true));
		}

		/// <summary>
		/// Shows the sheet.
		/// </summary>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static Task ShowAsync()
		{
			return ShowSheetAsync(new WalletExplainerPopup());
		}

		/// <summary>
		/// A paragraph of the sheet, lined up with the sheet's title.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Secondary">If the text is in the quiet colour.</param>
		/// <returns>The label.</returns>
		private static Label CreateBodyText(string Text, bool Secondary)
		{
			Label BodyLabel = CreateText(Text, "FontSizeMd", Secondary);
			BodyLabel.Padding = new Thickness(4, 0);

			return BodyLabel;
		}
	}
}
