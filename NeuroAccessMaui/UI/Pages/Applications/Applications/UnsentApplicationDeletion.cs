using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Persistence;

namespace NeuroAccessMaui.UI.Pages.Applications.Applications
{
	/// <summary>
	/// Deletes the user's application for a Personal ID that is not sent, after asking, from the list of applications and
	/// from Free up space alike.
	/// </summary>
	/// <remarks>
	/// The application is read again after the user has answered, and deleted only if it is still the latest application
	/// and still not sent (<see cref="FreeSpaceRules.MayDeleteApplication"/>), since it may have been sent or replaced while
	/// the question showed.
	/// </remarks>
	public static class UnsentApplicationDeletion
	{
		/// <summary>
		/// Asks the user if they want to delete their unfinished application, and deletes it if they do and it is still the
		/// one they saw. A short note says what happened, and a failure is shown with what failed.
		/// </summary>
		/// <param name="IdCardService">Works out the user's ID card, and with it the latest application.</param>
		/// <param name="ShownObjectId">The stored id of the application the user saw.</param>
		public static async Task AskAndDeleteAsync(IIdCardService IdCardService, string? ShownObjectId)
		{
			try
			{
				bool Confirmed = await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.FreeSpaceDeleteApplicationTitle)],
					ServiceRef.Localizer[nameof(AppResources.FreeSpaceDeleteApplicationBody)],
					ServiceRef.Localizer[nameof(AppResources.AlertStorageDeleteApplicationAction)],
					Mark: AlertMark.Delete);

				if (!Confirmed)
					return;

				IdCard Card = await IdCardService.GetAsync();
				KycReference? Current = Card.Reference;

				if (Current is null || !FreeSpaceRules.MayDeleteApplication(Card.ApplicationStage, Current.ObjectId, ShownObjectId))
				{
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.FreeSpaceApplicationChanged)]);
					return;
				}

				await DeleteAsync(Current);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.FreeSpaceApplicationDeleted)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertStorageDeleteApplicationFailedTitle)]);
			}
		}

		/// <summary>
		/// Deletes an unfinished application, as the ID form does when its application is cancelled: a preview ID reserved
		/// for it stops being the application in use, and is retired on the server at once, or the next time the app connects
		/// if it can't be now. Then the application is removed from the phone.
		/// </summary>
		/// <param name="Application">The application, read again just before.</param>
		private static async Task DeleteAsync(KycReference Application)
		{
			string? ReservedId = Application.ReservedPreviewIdentityId?.Trim();

			if (!string.IsNullOrEmpty(ReservedId))
			{
				if (Application.IsUnsubmittedReservedPreviewIdentity(ReservedId) &&
					string.Equals(ServiceRef.TagProfile.IdentityApplication?.Id, ReservedId, StringComparison.OrdinalIgnoreCase))
				{
					await ServiceRef.TagProfile.SetIdentityApplication(null, true);
				}

				// The reservation is forgotten first, under the KYC service's lock, so an update that arrives while the ID is
				// retired no longer matches the application and can't bring it back. Then the application is removed.
				await ServiceRef.KycService.ForgetReservedPreviewIdentityAsync(Application, ReservedId);
				await Database.Delete(Application);
				await Database.Provider.Flush();

				// The ID the app uses is never retired, even if the stored application still names it.
				if (!string.Equals(ServiceRef.TagProfile.LegalIdentity?.Id, ReservedId, StringComparison.OrdinalIgnoreCase))
					await ObsoleteOrAbandonAsync(ReservedId);

				return;
			}

			await Database.Delete(Application);
			await Database.Provider.Flush();
		}

		/// <summary>
		/// Retires a reserved preview ID on the server. If the server can't do it now, for example while offline, the ID is
		/// remembered as abandoned instead: it is never taken for a new application, and is retired once the server can be
		/// reached.
		/// </summary>
		/// <param name="IdentityId">The id of the reserved preview ID.</param>
		private static async Task ObsoleteOrAbandonAsync(string IdentityId)
		{
			try
			{
				await ServiceRef.XmppService.ObsoleteLegalIdentity(IdentityId);
			}
			catch (ItemNotFoundException)
			{
				// Already gone on the server.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.KycService.AddAbandonedApplicationIdentityIdAsync(IdentityId);
			}
		}
	}
}
