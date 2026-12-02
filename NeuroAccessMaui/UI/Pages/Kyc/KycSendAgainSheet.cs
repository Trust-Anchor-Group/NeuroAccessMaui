using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// A sheet that asks before the application that waits for review is sent again without the details that are not
	/// confirmed yet. It warns that the provider might not accept the application without them, lists the details it leaves
	/// out, and says that the waiting application is withdrawn and replaced. Going ahead is in the warning colour. Nothing is
	/// done here; the caller acts on the answer.
	/// </summary>
	public sealed class KycSendAgainSheet : BottomSheetPopup
	{
		private bool confirmed;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="LeftOut">The names of the details the new application leaves out, in the order of the form.</param>
		private KycSendAgainSheet(IReadOnlyList<string> LeftOut)
		{
			this.AutomationId = AutomationIds.PopupKycSendagain;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.KycSendAgainConfirmTitle)], null));

			InfoBanner Warning = new()
			{
				Text = ServiceRef.Localizer[nameof(AppResources.KycSendAgainConfirmBody)],
				Tint = Tint.Orange,
				Icon = KitIcons.Warning
			};
			this.Add(Warning);

			// One detail on each line, so a long name never runs into the next.
			Label Details = CreateText(string.Join(Environment.NewLine, LeftOut), "FontSizeMd", false);
			Details.Padding = new Thickness(16, 12);
			Details.AutomationId = AutomationIds.LabelKycSendagainDetails;
			this.Add(CreateCard(Details));

			Label Note = CreateText(ServiceRef.Localizer[nameof(AppResources.KycSendAgainConfirmNote)], "FontSizeMd", true);
			Note.Padding = new Thickness(4, 0);
			this.Add(Note);

			// Going ahead is the one main action, and fills the width, in the warning colour.
			TextButton Confirm = CreateButton(ServiceRef.Localizer[nameof(AppResources.KycSendAgainConfirmButton)], "FilledTextButtonWarning",
				new AsyncRelayCommand(this.ConfirmAsync));
			Confirm.MinimumHeightRequest = 48;
			Confirm.MinimumWidthRequest = 48;
			Confirm.AutomationId = AutomationIds.ButtonKycSendagainConfirm;
			this.Add(Confirm);

			TextButton Cancel = CreateButton(ServiceRef.Localizer[nameof(AppResources.Cancel)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Cancel.HorizontalOptions = LayoutOptions.Center;
			Cancel.MinimumHeightRequest = 48;
			Cancel.MinimumWidthRequest = 48;
			Cancel.AutomationId = AutomationIds.ButtonKycSendagainCancel;
			this.Add(Cancel);
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="LeftOut">The names of the details the new application leaves out, in the order of the form.</param>
		/// <returns>If the user chose to go ahead. Cancel, and closing the sheet, give <c>false</c>.</returns>
		public static async Task<bool> AskAsync(IReadOnlyList<string> LeftOut)
		{
			ArgumentNullException.ThrowIfNull(LeftOut);

			KycSendAgainSheet Sheet = new(LeftOut);
			await ShowSheetAsync(Sheet);
			return Sheet.confirmed;
		}

		/// <summary>
		/// Notes that the user wants to go ahead, and closes the sheet. The caller acts once the sheet has closed, so the
		/// next prompt, such as the PIN sheet, never opens under this one.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		private Task ConfirmAsync()
		{
			this.confirmed = true;
			return this.CloseAsync();
		}
	}
}
