using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// The sheet that offers the two ways to ask someone who knows the user, and has a digital ID, to confirm their details:
	/// pick them in the contacts, or scan the code of their ID. It says it is optional.
	/// </summary>
	/// <remarks>
	/// Nothing is sent from the sheet; the page asks once the sheet has closed.
	/// </remarks>
	public sealed class KycAskPeopleSheet : BottomSheetPopup
	{
		private KycAskPeopleChoice choice = KycAskPeopleChoice.None;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Description">What people who confirm the user do, with how many the provider counts.</param>
		private KycAskPeopleSheet(string Description)
		{
			this.AutomationId = AutomationIds.PopupKycAskpeople;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.KycPeopleChoiceTitle)], Description));

			View Contacts = this.CreateRow(
				KitIcons.Person,
				ServiceRef.Localizer[nameof(AppResources.KycAskContact)],
				null,
				false,
				null,
				() => this.choice = KycAskPeopleChoice.Contacts);
			Contacts.AutomationId = AutomationIds.ButtonKycAskpeopleContacts;

			View Scan = this.CreateRow(
				KitIcons.Scan,
				ServiceRef.Localizer[nameof(AppResources.KycScanPeerCode)],
				null,
				false,
				null,
				() => this.choice = KycAskPeopleChoice.Scan);
			Scan.AutomationId = AutomationIds.ButtonKycAskpeopleScan;

			this.Add(CreateCard(Contacts, Scan));
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="Description">What people who confirm the user do, with how many the provider counts.</param>
		/// <returns>How the user chose to ask, or <see cref="KycAskPeopleChoice.None"/> when the sheet was closed.</returns>
		public static async Task<KycAskPeopleChoice> AskAsync(string Description)
		{
			KycAskPeopleSheet Sheet = new(Description);
			await ShowSheetAsync(Sheet);
			return Sheet.choice;
		}
	}
}
