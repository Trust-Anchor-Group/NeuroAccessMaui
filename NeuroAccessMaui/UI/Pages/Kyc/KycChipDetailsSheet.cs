using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// The sheet that opens when the user says details read from the document are wrong. Details read from the document,
	/// from its machine-readable lines or from its chip, are locked, so the sheet offers the ways out that keep that rule:
	/// scan the document again, or type the details in without the document, when the provider does not require the chip.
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
		/// <param name="FromChip">If the details were read from the document's chip, rather than only scanned from its
		/// machine-readable lines.</param>
		private KycChipDetailsSheet(bool CanTypeIn, bool FromChip)
		{
			this.AutomationId = AutomationIds.PopupKycChipdetails;

			this.Add(this.CreateHeader(
				ServiceRef.Localizer[nameof(AppResources.KycChipWrongTitle)],
				FromChip
					? ServiceRef.Localizer[nameof(AppResources.KycChipWrongBody)]
					: ServiceRef.Localizer[nameof(AppResources.KycScanWrongBody)]));

			View ScanAgain = this.CreateRow(
				KitIcons.Scan,
				ServiceRef.Localizer[nameof(AppResources.KycChipWrongScanAgain)],
				FromChip
					? ServiceRef.Localizer[nameof(AppResources.KycChipWrongScanAgainHint)]
					: ServiceRef.Localizer[nameof(AppResources.KycScanWrongScanAgainHint)],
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
		/// <param name="FromChip">If the details were read from the document's chip, rather than only scanned from its
		/// machine-readable lines.</param>
		/// <returns>What the user chose, or <see cref="KycChipDetailsChoice.None"/> when the sheet was closed.</returns>
		public static async Task<KycChipDetailsChoice> AskAsync(bool CanTypeIn, bool FromChip)
		{
			KycChipDetailsSheet Sheet = new(CanTypeIn, FromChip);
			await ShowSheetAsync(Sheet);
			return Sheet.choice;
		}
	}
}
