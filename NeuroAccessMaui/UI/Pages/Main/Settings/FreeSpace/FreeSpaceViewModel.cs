using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Cache;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Persistence;

namespace NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace
{
	/// <summary>
	/// View model for Free up space: how much the saved pictures and attachments take, removing them after the user has
	/// confirmed, and the user's unfinished ID application, which is kept, with the choice to continue or delete it.
	/// </summary>
	/// <remarks>
	/// <see cref="FreeSpaceRules"/> decides what is removed and what is kept. The size is measured when the page first
	/// appears and after freeing up space, since it means reading every saved file. The application is read again each time
	/// the page appears, and once more just before it is deleted.
	/// </remarks>
	public partial class FreeSpaceViewModel : BaseViewModel
	{
		/// <summary>
		/// How many saved files are read at a time, so large files are never all in memory at once.
		/// </summary>
		private const int pageSize = 16;

		private readonly IIdCardService idCardService;
		private KycReference? application;
		private bool measured;

		/// <summary>
		/// Creates the view model for Free up space.
		/// </summary>
		/// <param name="IdCardService">Works out the user's ID card, and with it the latest ID application.</param>
		public FreeSpaceViewModel(IIdCardService IdCardService)
			: base()
		{
			this.idCardService = IdCardService;
		}

		#region Properties

		/// <summary>
		/// If the page is reading what is saved, the first time or after Try again.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsContent))]
		[NotifyPropertyChangedFor(nameof(ShowsSavedFiles))]
		[NotifyPropertyChangedFor(nameof(ShowsApplication))]
		[NotifyPropertyChangedFor(nameof(ShowsNothing))]
		private bool isLoading = true;

		/// <summary>
		/// If what is saved could not be read.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsContent))]
		[NotifyPropertyChangedFor(nameof(ShowsSavedFiles))]
		[NotifyPropertyChangedFor(nameof(ShowsApplication))]
		[NotifyPropertyChangedFor(nameof(ShowsNothing))]
		private bool loadFailed;

		/// <summary>
		/// If the saved pictures and attachments are being removed.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(FreeUpCommand))]
		[NotifyCanExecuteChangedFor(nameof(DeleteApplicationCommand))]
		private bool isFreeingUp;

		/// <summary>
		/// How much the saved pictures and attachments take, in words, such as "84 MB".
		/// </summary>
		[ObservableProperty]
		private string sizeText = string.Empty;

		/// <summary>
		/// The text of the button that removes the saved pictures and attachments, with their size.
		/// </summary>
		[ObservableProperty]
		private string freeUpText = string.Empty;

		/// <summary>
		/// If anything can be removed. The card with the saved pictures and attachments is hidden otherwise.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsSavedFiles))]
		[NotifyPropertyChangedFor(nameof(ShowsNothing))]
		[NotifyCanExecuteChangedFor(nameof(FreeUpCommand))]
		private bool canFreeUp;

		/// <summary>
		/// If the user has an unfinished ID application on the phone, which Free up space keeps.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsApplication))]
		[NotifyPropertyChangedFor(nameof(ShowsNothing))]
		[NotifyCanExecuteChangedFor(nameof(DeleteApplicationCommand))]
		[NotifyCanExecuteChangedFor(nameof(ContinueApplicationCommand))]
		private bool hasApplication;

		/// <summary>
		/// How far the user got in the unfinished application, when it was saved, and that freeing up space keeps it.
		/// </summary>
		[ObservableProperty]
		private string applicationText = string.Empty;

		/// <summary>
		/// If what is saved has been read, without an error.
		/// </summary>
		public bool ShowsContent => !this.IsLoading && !this.LoadFailed;

		/// <summary>
		/// If the card with the saved pictures and attachments shows. It is hidden when nothing can be removed.
		/// </summary>
		public bool ShowsSavedFiles => this.ShowsContent && this.CanFreeUp;

		/// <summary>
		/// If the unfinished application shows. The card is hidden when there is none.
		/// </summary>
		public bool ShowsApplication => this.ShowsContent && this.HasApplication;

		/// <summary>
		/// If the page says that there is nothing to free up: nothing can be removed, and there is no unfinished application.
		/// </summary>
		public bool ShowsNothing => this.ShowsContent && !this.CanFreeUp && !this.HasApplication;

		#endregion

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			// The application may have been continued, sent or deleted on another page since the page last showed it.
			await this.LoadAsync(!this.measured);
		}

		#region Commands

		/// <summary>
		/// Reads what is saved again, after it could not be read.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private Task RetryAsync()
		{
			return this.LoadAsync(true);
		}

		/// <summary>
		/// Says what is removed and what is kept, and removes the saved pictures and attachments when the user confirms.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(CanStartFreeUp))]
		private async Task FreeUpAsync()
		{
			try
			{
				string Size = this.SizeText;
				bool Confirmed = await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.FreeSpaceConfirmTitle)],
					ServiceRef.Localizer[nameof(AppResources.FreeSpaceConfirmBody), Size],
					ServiceRef.Localizer[nameof(AppResources.SettingsFreeUpSpace)],
					Mark: AlertMark.Delete);

				if (!Confirmed)
					return;

				await MainThread.InvokeOnMainThreadAsync(() => this.IsFreeingUp = true);

				long Removed;
				try
				{
					Removed = await RemoveImagesAndFilesAsync();
				}
				finally
				{
					await MainThread.InvokeOnMainThreadAsync(() => this.IsFreeingUp = false);
				}

				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.FreeSpaceDone), SizeTextOf(Removed)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertStorageFreeUpFailedTitle)]);
			}

			await this.LoadAsync(true);
		}

		/// <summary>
		/// Opens the user's ID applications, where the unfinished one is continued.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(HasApplication))]
		private async Task ContinueApplicationAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Deletes the unfinished ID application from the phone, after the user has confirmed, and only if it is still the
		/// unfinished application the page showed.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(CanDeleteApplication))]
		private async Task DeleteApplicationAsync()
		{
			KycReference? Shown = this.application;
			if (Shown is null)
				return;

			try
			{
				bool Confirmed = await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.FreeSpaceDeleteApplicationTitle)],
					ServiceRef.Localizer[nameof(AppResources.FreeSpaceDeleteApplicationBody)],
					ServiceRef.Localizer[nameof(AppResources.AlertStorageDeleteApplicationAction)],
					Mark: AlertMark.Delete);

				if (!Confirmed)
					return;

				// The application may have been sent or replaced since the page read it, also while the question showed.
				IdCard Card = await this.idCardService.GetAsync();
				KycReference? Current = Card.Reference;

				if (Current is null || !FreeSpaceRules.MayDeleteApplication(Card.ApplicationStage, Current.ObjectId, Shown.ObjectId))
				{
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.FreeSpaceApplicationChanged)]);
				}
				else
				{
					await DeleteAsync(Current);
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.FreeSpaceApplicationDeleted)]);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertStorageDeleteApplicationFailedTitle)]);
			}

			await this.LoadAsync(false);
		}

		/// <summary>
		/// If the saved pictures and attachments can be removed now.
		/// </summary>
		public bool CanStartFreeUp => this.CanFreeUp && !this.IsFreeingUp;

		/// <summary>
		/// If the unfinished application can be deleted now.
		/// </summary>
		public bool CanDeleteApplication => this.HasApplication && !this.IsFreeingUp;

		#endregion

		#region Loading

		/// <summary>
		/// Reads the user's unfinished ID application and, when asked, how much the saved pictures and attachments take.
		/// </summary>
		/// <param name="Measure">If the size is measured, which reads every saved file. Otherwise the last size is kept.</param>
		private async Task LoadAsync(bool Measure)
		{
			if (Measure)
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.IsLoading = true;
					this.LoadFailed = false;
				});
			}

			try
			{
				Task<IdCard> CardTask = this.idCardService.GetAsync();
				Task<long>? SizeTask = Measure ? MeasureImagesAndFilesAsync() : null;

				if (SizeTask is not null)
					await Task.WhenAll(CardTask, SizeTask);

				IdCard Card = await CardTask;
				long? Bytes = SizeTask is null ? null : await SizeTask;

				KycReference? Application = FreeSpaceRules.ShowsApplication(Card.ApplicationStage) ? Card.Reference : null;
				string AboutApplication = Application is null ? string.Empty : DescribeApplication(Application);
				string? Size = Bytes.HasValue ? SizeTextOf(Bytes.Value) : null;

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Bytes.HasValue && Size is not null)
					{
						this.measured = true;
						this.SizeText = Size;
						this.FreeUpText = ServiceRef.Localizer[nameof(AppResources.FreeSpaceFreeUp), Size];
						this.CanFreeUp = Bytes.Value > 0;
					}

					this.application = Application;
					this.HasApplication = Application is not null;
					this.ApplicationText = AboutApplication;
					this.LoadFailed = false;
					this.IsLoading = false;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.LoadFailed = true;
					this.IsLoading = false;
				});
			}
		}

		/// <summary>
		/// Says how far the user got in an unfinished application, when it was last saved, and that freeing up space keeps it.
		/// </summary>
		/// <param name="Application">The application.</param>
		/// <returns>The text.</returns>
		private static string DescribeApplication(KycReference Application)
		{
			if (Application.UpdatedUtc == DateTime.MinValue)
				return ServiceRef.Localizer[nameof(AppResources.FreeSpaceApplicationKept)];

			DateTime Saved = DateTime.SpecifyKind(Application.UpdatedUtc, DateTimeKind.Utc).ToLocalTime();
			string SavedText = Saved.ToString("d MMM", CultureInfo.CurrentCulture);

			return ServiceRef.Localizer[nameof(AppResources.FreeSpaceApplicationBody), FreeSpaceRules.PercentOf(Application.Progress), SavedText];
		}

		/// <summary>
		/// Writes a size in the user's language, such as "84 MB".
		/// </summary>
		/// <param name="Bytes">The size in bytes.</param>
		/// <returns>The text.</returns>
		private static string SizeTextOf(long Bytes)
		{
			SizeAmount Amount = FreeSpaceRules.SizeOf(Bytes, CultureInfo.CurrentCulture);
			string Key = Amount.Unit switch
			{
				SizeUnit.Gigabytes => nameof(AppResources.FreeSpaceGigabytes),
				SizeUnit.Megabytes => nameof(AppResources.FreeSpaceMegabytes),
				_ => nameof(AppResources.FreeSpaceKilobytes)
			};

			return ServiceRef.Localizer[Key, Amount.Number];
		}

		#endregion

		#region The unfinished application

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

		#endregion

		#region Saved files

		/// <summary>
		/// Adds up the size of the saved files that Free up space removes.
		/// </summary>
		/// <returns>The size in bytes.</returns>
		private static async Task<long> MeasureImagesAndFilesAsync()
		{
			KnownIds Known = KnownIds.Now();
			long Total = 0;
			int Offset = 0;

			while (true)
			{
				CacheEntry[] Page = (await Database.Find<CacheEntry>(Offset, pageSize, nameof(CacheEntry.Url))).ToArray();

				foreach (CacheEntry Entry in Page)
				{
					if (Known.Removes(Entry))
						Total += Entry.Data?.LongLength ?? 0;
				}

				if (Page.Length < pageSize)
					return Total;

				Offset += Page.Length;
			}
		}

		/// <summary>
		/// Removes the saved files that Free up space removes, and keeps the rest.
		/// </summary>
		/// <returns>The size of what was removed, in bytes.</returns>
		private static async Task<long> RemoveImagesAndFilesAsync()
		{
			KnownIds Known = KnownIds.Now();
			long Removed = 0;
			int Kept = 0;

			try
			{
				while (true)
				{
					// Removed files leave the list, so the next page starts after the files that were kept.
					CacheEntry[] Page = (await Database.Find<CacheEntry>(Kept, pageSize, nameof(CacheEntry.Url))).ToArray();

					foreach (CacheEntry Entry in Page)
					{
						if (Known.Removes(Entry))
						{
							Removed += Entry.Data?.LongLength ?? 0;
							DeleteOlderFile(Entry);
							await Database.Delete(Entry);
						}
						else
							Kept++;
					}

					if (Page.Length < pageSize)
						return Removed;
				}
			}
			finally
			{
				await Database.Provider.Flush();
			}
		}

		/// <summary>
		/// Deletes the file that older versions of the app kept a saved file in, if any.
		/// </summary>
		/// <param name="Entry">The saved file.</param>
		private static void DeleteOlderFile(CacheEntry Entry)
		{
			string? FileName = Entry.LocalFileName?.Value;
			if (string.IsNullOrEmpty(FileName))
				return;

			try
			{
				File.Delete(FileName);
			}
			catch (Exception Ex)
			{
				// The file may already be gone, for example after the phone cleared the app's cache.
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// The ids that tell the saved files apart, read once for each pass over them.
		/// </summary>
		/// <param name="BrandingParentId">The provider's publish-subscribe address, which branding is saved under.</param>
		/// <param name="Domain">The provider's domain.</param>
		/// <param name="IdentityId">The id of the user's ID in use.</param>
		/// <param name="ApplicationId">The id of the user's ID application in use.</param>
		private sealed record KnownIds(string? BrandingParentId, string? Domain, string? IdentityId, string? ApplicationId)
		{
			/// <summary>
			/// Reads the ids from the user's profile now.
			/// </summary>
			/// <returns>The ids.</returns>
			public static KnownIds Now()
			{
				return new KnownIds(ServiceRef.TagProfile.PubSubJid, ServiceRef.TagProfile.Domain,
					ServiceRef.TagProfile.LegalIdentity?.Id, ServiceRef.TagProfile.IdentityApplication?.Id);
			}

			/// <summary>
			/// Checks if Free up space removes a saved file.
			/// </summary>
			/// <param name="Entry">The saved file.</param>
			/// <returns>true for a picture or an attachment that downloads again.</returns>
			public bool Removes(CacheEntry Entry)
			{
				return FreeSpaceRules.Removes(FreeSpaceRules.KindOf(Entry.ParentId?.Value, this.BrandingParentId, this.Domain,
					this.IdentityId, this.ApplicationId));
			}
		}

		#endregion
	}
}
