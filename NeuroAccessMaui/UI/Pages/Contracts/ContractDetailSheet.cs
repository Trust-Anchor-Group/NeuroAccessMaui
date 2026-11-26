using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Markdown;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// A small sheet about a marked detail of a contract, opened by a tap on its mark in the contract's text: the detail's
	/// label with its value or state, and a sentence about this kind of detail, such as how an encrypted value is kept.
	/// </summary>
	public sealed class ContractDetailSheet : BottomSheetPopup
	{
		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Mark">How the detail is marked, with the sheet's words.</param>
		private ContractDetailSheet(ContractDetailMark Mark)
		{
			this.AutomationId = AutomationIds.PopupContractsDetail;

			Avatar Tile = new()
			{
				Icon = ContractMarkViews.IconOf(Mark.Kind),
				IsTile = true,
				Size = AvatarSize.Small,
				Tint = ContractMarkViews.TintOf(Mark.Kind),
				VerticalOptions = LayoutOptions.Start
			};

			Label Title = CreateText(Mark.SheetTitle, "FontSizeXl", false);
			Title.FontFamily = "SpaceGroteskBold";
			SemanticProperties.SetHeadingLevel(Title, SemanticHeadingLevel.Level1);

			VerticalStackLayout Texts = new()
			{
				Spacing = 4,
				VerticalOptions = LayoutOptions.Center,
				Children = { Title }
			};

			if (!string.IsNullOrEmpty(Mark.SheetState))
				Texts.Add(CreateText(Mark.SheetState, "FontSizeSm", true));

			Grid Header = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(4, 0, 0, 0)
			};
			Header.Add(Tile, 0, 0);
			Header.Add(Texts, 1, 0);
			this.Add(Header);

			if (!string.IsNullOrEmpty(Mark.SheetNote))
			{
				Label Note = CreateText(Mark.SheetNote, "FontSizeMd", false);
				Note.Padding = new Thickness(4, 0);
				this.Add(Note);
			}

			// OK is the sheet's only action, so it fills the width.
			TextButton Ok = CreateButton(ServiceRef.Localizer[nameof(AppResources.Ok)], "SecondTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Ok.AutomationId = AutomationIds.ButtonContractsDetailOk;
			this.Add(Ok);
		}

		/// <summary>
		/// Shows the sheet about a marked detail.
		/// </summary>
		/// <param name="Mark">How the detail is marked, with the sheet's words.</param>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static async Task ShowAsync(ContractDetailMark Mark)
		{
			try
			{
				await ShowSheetAsync(new ContractDetailSheet(Mark));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
