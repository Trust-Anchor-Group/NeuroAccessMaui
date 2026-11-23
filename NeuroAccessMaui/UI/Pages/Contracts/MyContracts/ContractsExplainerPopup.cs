using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts
{
	/// <summary>
	/// A sheet that says what contracts are, and how the list of contracts is ordered, opened from the question mark on the
	/// list of contracts.
	/// </summary>
	public sealed class ContractsExplainerPopup : BottomSheetPopup
	{
		/// <summary>
		/// Creates the sheet.
		/// </summary>
		public ContractsExplainerPopup()
		{
			this.AutomationId = AutomationIds.PopupContractsListExplain;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.ContractsWhatAreThey)], null));
			this.Add(CreateBodyText(ServiceRef.Localizer[nameof(AppResources.ContractsExplanation)], false));
			this.Add(CreateBodyText(ServiceRef.Localizer[nameof(AppResources.ContractsListExplanation)], true));
		}

		/// <summary>
		/// A paragraph of the sheet, lined up with the sheet's title, which is indented a little.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Secondary">If the text is in the quiet colour.</param>
		/// <returns>The label.</returns>
		private static Label CreateBodyText(string Text, bool Secondary)
		{
			Label Paragraph = CreateText(Text, "FontSizeMd", Secondary);
			Paragraph.Padding = new Thickness(4, 0);

			return Paragraph;
		}

		/// <summary>
		/// Shows the sheet.
		/// </summary>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static Task ShowAsync()
		{
			return ShowSheetAsync(new ContractsExplainerPopup());
		}
	}
}
