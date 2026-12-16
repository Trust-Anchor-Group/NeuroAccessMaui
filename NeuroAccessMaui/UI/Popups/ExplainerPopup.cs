using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Popups
{
	/// <summary>
	/// Explains a feature in two paragraphs below a title and close button.
	/// </summary>
	internal sealed class ExplainerPopup : BottomSheetPopup
	{
		/// <summary>
		/// Creates the explanation from localized resource keys.
		/// </summary>
		/// <param name="TitleKey">The title.</param>
		/// <param name="BodyKey">The primary explanation.</param>
		/// <param name="DetailsKey">The secondary explanation.</param>
		public ExplainerPopup(string TitleKey, string BodyKey, string DetailsKey)
		{
			this.Add(this.CreateHeader(ServiceRef.Localizer[TitleKey], null));
			this.AddParagraph(BodyKey, false);
			this.AddParagraph(DetailsKey, true);
		}

		private void AddParagraph(string Key, bool Secondary)
		{
			Label Paragraph = CreateText(ServiceRef.Localizer[Key], "FontSizeMd", Secondary);
			Paragraph.Padding = new Thickness(4, 0);
			this.Add(Paragraph);
		}

		/// <summary>
		/// Opens the explanation as a bottom sheet.
		/// </summary>
		/// <returns>A task that completes when the sheet has opened.</returns>
		public Task ShowAsync()
		{
			return ShowSheetAsync(this);
		}
	}
}
