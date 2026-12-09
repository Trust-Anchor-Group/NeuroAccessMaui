using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Pages.Petitions;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// A sheet, opened from "See what you share", that lists what the user's ID holds: everything the other person gets when
	/// the user shares or sends the ID, or asks for theirs. A line under the title says that they can keep a copy.
	/// </summary>
	public sealed class OwnIdDetailsSheet : OwnIdSheet
	{
		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Details">What the user's ID holds, from <see cref="IdDetail.SharedBy"/>.</param>
		private OwnIdDetailsSheet(IReadOnlyList<IdDetail> Details)
		{
			this.AutomationId = AutomationIds.PopupIdentityShared;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.IdWhatYouShareTitle)],
				ServiceRef.Localizer[nameof(AppResources.IdWhatYouShareBody)]));

			Border Shared = CreateSharedDetails(Details);
			Shared.AutomationId = AutomationIds.ControlIdentitySharedList;
			this.Add(Shared);
		}

		/// <summary>
		/// Shows the sheet, over the sheet or page that opened it.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <returns>A task that completes when the sheet has closed. Nothing shows when the ID holds nothing to list.</returns>
		public static async Task ShowAsync(LegalIdentity? Identity)
		{
			IReadOnlyList<IdDetail> Details = IdDetail.SharedBy(Identity);
			if (Details.Count == 0)
				return;

			try
			{
				await ShowSheetAsync(new OwnIdDetailsSheet(Details));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
