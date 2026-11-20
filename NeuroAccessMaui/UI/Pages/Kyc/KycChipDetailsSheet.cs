using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// The sheet that opens when the user says details read from the document's chip are wrong. The chip's details are
	/// verified and can't be changed, so the sheet offers the ways out that keep that rule: scan the document again, or type
	/// the details in without the chip, when the provider does not require the chip.
	/// </summary>
	/// <remarks>
	/// Nothing is done here; the form acts on the choice once the sheet has closed.
	/// </remarks>
	public sealed class KycChipDetailsSheet : BottomSheetPopup
	{
		private KycChipDetailsChoice choice = KycChipDetailsChoice.None;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="CanTypeIn">If the provider lets the user send the application without the chip, so typing the details
		/// in is offered.</param>
		private KycChipDetailsSheet(bool CanTypeIn)
		{
			this.AutomationId = AutomationIds.PopupKycChipdetails;

			this.Add(this.CreateHeader(
				ServiceRef.Localizer[nameof(AppResources.KycChipWrongTitle)],
				ServiceRef.Localizer[nameof(AppResources.KycChipWrongBody)]));

			View ScanAgain = this.CreateRow(
				KitIcons.Scan,
				ServiceRef.Localizer[nameof(AppResources.KycChipWrongScanAgain)],
				ServiceRef.Localizer[nameof(AppResources.KycChipWrongScanAgainHint)],
				false,
				null,
				() => this.choice = KycChipDetailsChoice.ScanAgain);
			ScanAgain.AutomationId = AutomationIds.ButtonKycChipdetailsScan;

			if (!CanTypeIn)
			{
				this.Add(CreateCard(ScanAgain));
				return;
			}

			View TypeIn = this.CreateRow(
				KitIcons.Document,
				ServiceRef.Localizer[nameof(AppResources.KycChipWrongTypeIn)],
				ServiceRef.Localizer[nameof(AppResources.KycChipWrongTypeInHint)],
				false,
				null,
				() => this.choice = KycChipDetailsChoice.TypeIn);
			TypeIn.AutomationId = AutomationIds.ButtonKycChipdetailsType;

			this.Add(CreateCard(ScanAgain, TypeIn));
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="CanTypeIn">If typing the details in without the chip is offered.</param>
		/// <returns>What the user chose, or <see cref="KycChipDetailsChoice.None"/> when the sheet was closed.</returns>
		public static async Task<KycChipDetailsChoice> AskAsync(bool CanTypeIn)
		{
			KycChipDetailsSheet Sheet = new(CanTypeIn);
			await ShowSheetAsync(Sheet);
			return Sheet.choice;
		}
	}
}
