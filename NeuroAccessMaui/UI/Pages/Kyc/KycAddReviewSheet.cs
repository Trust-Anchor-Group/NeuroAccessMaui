using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// The sheet that asks if the user adds a confirmation of their details, by a person or a review service, to their
	/// application. Adding it signs with the user's keys, so the caller has the user confirm with the PIN afterwards. The
	/// wording is the same for people and services, and never speaks of peers.
	/// </summary>
	public sealed class KycAddReviewSheet : BottomSheetPopup
	{
		private bool adds;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="ConfirmedBy">The name of the person or service that confirmed the details, if known.</param>
		private KycAddReviewSheet(string? ConfirmedBy)
		{
			this.AutomationId = AutomationIds.PopupKycAddreview;

			string Title = string.IsNullOrWhiteSpace(ConfirmedBy)
				? ServiceRef.Localizer[nameof(AppResources.PeerReviewAccepted)]
				: ServiceRef.Localizer[nameof(AppResources.KycReviewAddTitle), ConfirmedBy];

			this.Add(this.CreateHeader(Title, null));

			Label Body = CreateText(ServiceRef.Localizer[nameof(AppResources.KycReviewAddBody)], "FontSizeMd", true);
			Body.Padding = new Thickness(4, 0);
			this.Add(Body);

			TextButton AddButton = CreateButton(
				ServiceRef.Localizer[nameof(AppResources.Add)],
				"FilledTextButton",
				new AsyncRelayCommand(() =>
				{
					this.adds = true;
					return this.CloseAsync();
				}));
			AddButton.HorizontalOptions = LayoutOptions.Fill;
			AddButton.MinimumHeightRequest = 48;
			AddButton.AutomationId = AutomationIds.ButtonKycAddreviewAdd;
			this.Add(AddButton);

			TextButton Later = CreateButton(
				ServiceRef.Localizer[nameof(AppResources.Later)],
				"TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Later.HorizontalOptions = LayoutOptions.Center;
			Later.MinimumHeightRequest = 48;
			Later.MinimumWidthRequest = 48;
			Later.AutomationId = AutomationIds.ButtonKycAddreviewLater;
			this.Add(Later);
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="ConfirmedBy">The name of the person or service that confirmed the details, if known.</param>
		/// <returns>If the user chose to add the confirmation; closing the sheet keeps it for later.</returns>
		public static async Task<bool> AskAsync(string? ConfirmedBy)
		{
			KycAddReviewSheet Sheet = new(ConfirmedBy);
			await ShowSheetAsync(Sheet);
			return Sheet.adds;
		}
	}
}
