using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Identity.ContactChange;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Telemetry;
using NeuroAccessMaui.UI.MVVM; // ObservableTask
using NeuroAccessMaui.UI.MVVM.Building;
using NeuroAccessMaui.UI.MVVM.Policies;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Kyc;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Persistence;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Applications.Applications
{
	/// <summary>
	/// The view model of the list of the user's applications: the current one first, then the earlier IDs, each with its
	/// kind, a dated line and a chip in the ID card's words, and the applications the provider offers to start.
	/// </summary>
	public partial class ApplicationsViewModel : XmppViewModel
	{
		private const int availableTemplatesPageSize = 10; // Unified page size for available applications pagination
		private KycApplicationPage? availableApplicationsPage;
		private int earlierVersion;

		/// <summary>
		/// Gets the locally persisted KYC application references displayed on the page.
		/// </summary>
		public ObservableCollection<KycReference> Applications { get; } = new ObservableCollection<KycReference>();

		/// <summary>
		/// Gets the available KYC application templates the user can start.
		/// </summary>
		public ObservableCollection<KycApplicationTemplate> AvailableApplications { get; } = new ObservableCollection<KycApplicationTemplate>();

		/// <summary>
		/// Gets the rows of the applications the user can start, drawn as one card.
		/// </summary>
		public ObservableCollection<ApplicationTemplateItem> TemplateRows { get; } = new ObservableCollection<ApplicationTemplateItem>();

		/// <summary>
		/// Gets the user's earlier IDs, newest first.
		/// </summary>
		public ObservableCollection<ApplicationRowItem> EarlierRows { get; } = new ObservableCollection<ApplicationRowItem>();

		/// <summary>
		/// The current application on the phone, if any.
		/// </summary>
		[ObservableProperty]
		private KycReference? currentApplication;

		/// <summary>
		/// The row of the current application, if any.
		/// </summary>
		[ObservableProperty]
		private ApplicationRowItem? currentRow;

		/// <summary>
		/// If the user has earlier IDs to list.
		/// </summary>
		[ObservableProperty]
		private bool hasEarlier;

		/// <summary>
		/// If the earlier IDs are being read.
		/// </summary>
		[ObservableProperty]
		private bool isLoadingEarlier;

		/// <summary>
		/// If the provider has more applications to start than are listed.
		/// </summary>
		[ObservableProperty]
		private bool hasMoreAvailableTemplates;

		/// <summary>
		/// Gets a value indicating whether there is a current KYC application.
		/// </summary>
		public bool HasCurrentApplication => this.CurrentApplication is not null && this.CurrentRow is not null;

		/// <summary>
		/// If the current application is not sent, so its row has a button that deletes it, after asking.
		/// </summary>
		public bool CanDeleteCurrentApplication => this.HasCurrentApplication && this.CurrentRow?.State == ApplicationListState.NotSent;

		/// <summary>
		/// Gets a value indicating whether another page of application templates can be loaded.
		/// </summary>
		public bool CanLoadMoreAvailableApplications => this.CanExecuteCommands && this.HasMoreAvailableTemplates;

		/// <summary>
		/// Gets the loader for locally persisted applications.
		/// </summary>
		public ObservableTask<int> Loader { get; init; }

		/// <summary>
		/// Gets the loader for available remote or fallback application templates.
		/// </summary>
		public ObservableTask<int> AvailableLoader { get; init; }

		/// <summary>
		/// Gets a value indicating whether local application loading is running.
		/// </summary>
		public bool IsLoading => this.Loader.IsRunning;

		/// <summary>
		/// Gets the local application loading error message, if any.
		/// </summary>
		public string? LoadError => this.Loader.ErrorMessage;

		/// <summary>
		/// Gets a value indicating whether locally persisted applications are available.
		/// </summary>
		public bool HasApplications => this.Applications.Count > 0;

		partial void OnCurrentApplicationChanged(KycReference? Value)
		{
			this.OnPropertyChanged(nameof(this.HasCurrentApplication));
			this.OnPropertyChanged(nameof(this.CanDeleteCurrentApplication));
		}

		partial void OnCurrentRowChanged(ApplicationRowItem? Value)
		{
			this.OnPropertyChanged(nameof(this.HasCurrentApplication));
			this.OnPropertyChanged(nameof(this.CanDeleteCurrentApplication));
		}

		partial void OnHasMoreAvailableTemplatesChanged(bool Value)
		{
			this.LoadMoreAvailableApplicationsCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Creates an instance of the <see cref="ApplicationsViewModel"/> class.
		/// </summary>
		public ApplicationsViewModel()
			: base()
		{
			// Disable auto-start to avoid immediate generation superseding reload in OnAppearing.
			this.Loader = new ObservableTaskBuilder()
				.Named("LoadApplications")
				.AutoStart(false)
				.WithPolicy(Policies.Retry(3, (attempt, ex) => TimeSpan.FromMilliseconds(250 * attempt * attempt)))
				.WithTelemetry(new LoggerTelemetry())
				.UseTaskRun(false)
				.Run(this.LoadApplicationsAsync)
				.Build(this.CreateNewApplicationCommand, this.OpenApplicationCommand);

			this.AvailableLoader = new ObservableTaskBuilder()
				.Named("LoadAvailableApplications")
				.AutoStart(false)
				.WithPolicy(Policies.Retry(3, (attempt, ex) => TimeSpan.FromMilliseconds(250 * attempt * attempt)))
				.WithTelemetry(new LoggerTelemetry())
				.UseTaskRun(false)
				.Run(this.LoadAvailableApplicationsAsync)
				.Build(this.CreateNewApplicationCommand, this.LoadMoreAvailableApplicationsCommand);
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			this.IdentityApplicationSent = ServiceRef.TagProfile.IdentityApplication is not null;

			this.HasLegalIdentity = ServiceRef.TagProfile.LegalIdentity is not null &&
				ServiceRef.TagProfile.LegalIdentity.State == IdentityState.Approved;

			ServiceRef.XmppService.IdentityApplicationChanged += this.XmppService_IdentityApplicationChanged;
			ServiceRef.XmppService.LegalIdentityChanged += this.XmppService_LegalIdentityChanged;
			ServiceRef.KycService.ApplicationReviewUpdated += this.KycService_ApplicationReviewUpdated;

			await base.OnInitializeAsync();

			this.NotifyCommandsCanExecuteChanged();
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			ServiceRef.XmppService.IdentityApplicationChanged -= this.XmppService_IdentityApplicationChanged;
			ServiceRef.XmppService.LegalIdentityChanged -= this.XmppService_LegalIdentityChanged;
			ServiceRef.KycService.ApplicationReviewUpdated -= this.KycService_ApplicationReviewUpdated;

			// If desired, cancel any in-flight load.
			this.Loader.Cancel();

			return base.OnDisposeAsync();
		}

		private Task XmppService_IdentityApplicationChanged(object? Sender, LegalIdentityEventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.IdentityApplicationSent = ServiceRef.TagProfile.IdentityApplication is not null;
				this.Loader.Reload();
			});

			return Task.CompletedTask;
		}

		private Task XmppService_LegalIdentityChanged(object Sender, LegalIdentityEventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.HasLegalIdentity = ServiceRef.TagProfile.LegalIdentity is not null &&
					ServiceRef.TagProfile.LegalIdentity.State == IdentityState.Approved;
				this.Loader.Reload();
			});

			return Task.CompletedTask;
		}

		/// <summary>
		/// Reads the list again when a review of the current application was stored, so its chip follows.
		/// </summary>
		/// <param name="Sender">The KYC service.</param>
		/// <param name="e">The review.</param>
		private void KycService_ApplicationReviewUpdated(object? Sender, ApplicationReviewEventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(() => this.Loader.Reload());
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			this.Loader.Run();
			this.AvailableLoader.Run();
			this.HasLegalIdentity = ServiceRef.TagProfile.LegalIdentity?.State == IdentityState.Approved;

			// Page is not correctly updated if changes happened when viewing a sub-view. Fix by resending notification.
			bool IdApplicationSent = ServiceRef.TagProfile.IdentityApplication is not null;
			if (this.IdentityApplicationSent != IdApplicationSent)
				this.IdentityApplicationSent = IdApplicationSent;
			else
				this.OnPropertyChanged(nameof(this.IdentityApplicationSent));
		}

		/// <inheritdoc/>
		protected override Task XmppService_ConnectionStateChanged(object? Sender, XmppState NewState)
		{
			return MainThread.InvokeOnMainThreadAsync(async () =>
			{
				await base.XmppService_ConnectionStateChanged(Sender, NewState);
				this.NotifyCommandsCanExecuteChanged();
			});
		}

		/// <inheritdoc/>
		public override void SetIsBusy(bool IsBusy)
		{
			base.SetIsBusy(IsBusy);
			this.NotifyCommandsCanExecuteChanged();
		}

		private void NotifyCommandsCanExecuteChanged()
		{
			this.CreateNewApplicationCommand.NotifyCanExecuteChanged();
			this.OpenApplicationCommand.NotifyCanExecuteChanged();
			this.LoadMoreAvailableApplicationsCommand.NotifyCanExecuteChanged();
		}

		#region Properties

		/// <summary>
		/// Used to find out if a command can execute
		/// </summary>
		public bool CanExecuteCommands => !this.IsBusy;

		/// <summary>
		/// If an identity application has been sent.
		/// </summary>
		[ObservableProperty]
		private bool identityApplicationSent;

		/// <summary>
		/// If the user has an approved legal identity.
		/// </summary>
		[ObservableProperty]
		private bool hasLegalIdentity;

		#endregion

		#region Commands

		[RelayCommand(CanExecute = nameof(CanExecuteCommands))]
		private async Task CreateNewApplication(KycApplicationTemplate? Template)
		{
			try
			{
				// An application sent now would remove the waiting application for the new ID of a phone number or email change.
				if (await ContactChangeService.IsUnderWayAsync())
				{
					await ServiceRef.AlertService.ShowNoticeAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertKycCantApplyYetTitle)],
						ServiceRef.Localizer[nameof(AppResources.KycContactChangeWaiting)]);
					return;
				}

				KycFieldValue[]? PreviousFields = null;

				if (this.CurrentApplication is not null)
				{
					try
					{
						bool RemoveApplicationAttachments = true;
						if (this.CurrentApplication.Fields is not null)
						{
							PreviousFields = this.CurrentApplication.Fields
								.Select(F => new KycFieldValue(F.FieldId, F.Value))
								.ToArray();
						}

						string? ActiveApplicationIdentityId = this.CurrentApplication.GetActiveApplicationIdentityId();
						LegalIdentity? Identity = null;
						if (!string.IsNullOrEmpty(ActiveApplicationIdentityId))
						{
							try
							{
								Identity = await ServiceRef.XmppService.GetLegalIdentity(ActiveApplicationIdentityId);
							}
							catch (Waher.Networking.XMPP.StanzaErrors.ItemNotFoundException)
							{
								// The server no longer has it, such as a preview that ran out of time, so nothing is withdrawn and
								// the old application is let go.
							}
						}

						if (Identity is not null)
						{
							if (Identity.State == IdentityState.Created)
							{
								IAuthenticationService Auth = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();

								if (!await Auth.AuthenticateUserAsync(AuthenticationPurpose.RevokeApplication, true))
									return;

								await ServiceRef.XmppService.ObsoleteLegalIdentity(Identity.Id);
							}
							else if (Identity.IsApproved())
							{
								LegalIdentity? CurrentLegalIdentity = ServiceRef.TagProfile.LegalIdentity;
								if (CurrentLegalIdentity is null ||
									!CurrentLegalIdentity.IsApproved() ||
									string.Equals(CurrentLegalIdentity.Id, Identity.Id, StringComparison.OrdinalIgnoreCase))
								{
									await ServiceRef.TagProfile.SetLegalIdentity(Identity, true);
								}

								RemoveApplicationAttachments = false;
							}
						}

						await ServiceRef.TagProfile.SetIdentityApplication(null, RemoveApplicationAttachments);
						await Database.Delete(this.CurrentApplication);
						await Database.Provider.Flush();
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}
				else
				{
					// No current application: try to find the latest previous draft and reuse its fields
					try
					{
						IEnumerable<KycReference> All = await Database.Find<KycReference>();
						KycReference? LatestWithFields = All
							.OrderByDescending(r => r.UpdatedUtc)
							.FirstOrDefault(r => r.Fields is not null && r.Fields.Length > 0);

						if (LatestWithFields?.Fields is not null)
						{
							PreviousFields = LatestWithFields.Fields
								.Select(F => new KycFieldValue(F.FieldId, F.Value))
								.ToArray();
						}
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}

				string Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
				KycApplicationTemplate? TemplateToUse = Template ?? this.AvailableApplications.FirstOrDefault();
				KycReference Ref = await ServiceRef.KycService.LoadKycReferenceAsync(Language, TemplateToUse);

				await ServiceRef.KycService.PrepareReferenceForNewApplicationAsync(Ref, Language, PreviousFields);

				await OpenKycEntryAsync(Ref, Language, true);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertApplicationNotStartedTitle)]);
			}
		}

		[RelayCommand(CanExecute = nameof(CanLoadMoreAvailableApplications))]
		private async Task LoadMoreAvailableApplications()
		{
			if (!this.CanLoadMoreAvailableApplications)
				return;

			try
			{
				if (this.availableApplicationsPage is null || string.IsNullOrWhiteSpace(this.availableApplicationsPage.NextAfter))
					return;

				string Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
				string After = this.availableApplicationsPage.NextAfter;
				KycApplicationPage Page = await ServiceRef.KycService.LoadKycApplicationsPageAsync(After, null, null, availableTemplatesPageSize, Language).ConfigureAwait(false);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					foreach (KycApplicationTemplate Template in Page.Templates)
					{
						bool Exists = this.AvailableApplications.Any(existing => TemplatesEqual(existing, Template));
						if (!Exists)
						{
							this.AvailableApplications.Add(Template);
							this.TemplateRows.Add(new ApplicationTemplateItem(Template));
						}
					}

					this.availableApplicationsPage = Page;
					// Only allow more if we received a full page, the page indicates more, and it's not fallback.
					this.HasMoreAvailableTemplates = !Page.UsedFallback && Page.Templates.Count == availableTemplatesPageSize && Page.HasMoreAfter;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertApplicationMoreNotLoadedTitle)]);
			}
		}

		[RelayCommand]
		private async Task RemoveApplication(KycReference Item)
		{
			try
			{
				if (Item is null)
					return;

				await Database.Delete(Item);
				await Database.Provider.Flush();

				this.Loader.Refresh();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		[RelayCommand(CanExecute = nameof(CanExecuteCommands))]
		private async Task OpenApplication(KycReference Item)
		{
			try
			{
				if (Item is null)
					return;

				IdentityState? EffectiveApplicationState = Item.GetEffectiveApplicationIdentityState();
				if (EffectiveApplicationState is not null)
				{
					IdentityState? State = EffectiveApplicationState;
					if (State == IdentityState.Approved)
					{
						LegalIdentity? CurrentLegalIdentity = ServiceRef.TagProfile.LegalIdentity;
						if (CurrentLegalIdentity?.IsApproved() == true)
						{
							await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(CurrentLegalIdentity));
							return;
						}

						string? ActiveApplicationIdentityId = Item.GetActiveApplicationIdentityId();
						if (string.IsNullOrEmpty(ActiveApplicationIdentityId))
						{
							await ServiceRef.NavigationService.GoToAsync(nameof(KycProcessPage), new KycProcessNavigationArgs(Item));
							return;
						}

						LegalIdentity? Identity = await ServiceRef.XmppService.GetLegalIdentity(ActiveApplicationIdentityId);
						await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Identity));
					}
					else if (State == IdentityState.Created ||
						State == IdentityState.Rejected ||
						State == IdentityState.Obsoleted ||
						State == IdentityState.Compromised)
					{
						await ServiceRef.NavigationService.GoToAsync(nameof(KycApplicationStatusPage), new KycProcessNavigationArgs(Item));
					}
					else
					{
						// Unknown states: allow editing in KYC.
						await ServiceRef.NavigationService.GoToAsync(nameof(KycProcessPage), new KycProcessNavigationArgs(Item));
					}
				}
				else
				{
					// Open KYC process to resume
					string Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
					await OpenKycEntryAsync(Item, Language, false);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.KycOpenFailedTitle)]);
			}
		}

		/// <summary>
		/// Deletes the current application, which is not sent, after asking, and reads the list again, also when the
		/// application changed in the meantime and was kept.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task DeleteCurrentApplicationAsync()
		{
			KycReference? Shown = this.CurrentApplication;
			if (Shown is null || !this.CanDeleteCurrentApplication)
				return;

			IIdCardService IdCardService = ServiceRef.Provider.GetRequiredService<IIdCardService>();
			await UnsentApplicationDeletion.AskAndDeleteAsync(IdCardService, Shown.ObjectId);
			this.Loader.Reload();
		}

		/// <summary>
		/// Opens an earlier ID of the user's.
		/// </summary>
		/// <param name="Row">The row of the ID.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenEarlierAsync(ApplicationRowItem? Row)
		{
			if (Row?.Identity is null)
				return;

			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Row.Identity));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdNotOpenedTitle)]);
			}
		}

		// Optional: surface loader controls via your VM if you want to bind to buttons/gestures.
		[RelayCommand]
		private void RefreshApplications() => this.Loader.Refresh();

		[RelayCommand]
		private void ReloadApplications() => this.Loader.Reload();

		[RelayCommand]
		private void CancelLoading() => this.Loader.Cancel();

		/// <summary>
		/// Opens the form of an application that is not sent, where the user left it, as a tap on it in the list does. When
		/// the form reads the passport's chip and nothing is filled in yet, the chip comes first.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <returns>A task that completes when the form is shown.</returns>
		internal static Task ContinueFormAsync(KycReference Reference)
		{
			string Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
			return OpenKycEntryAsync(Reference, Language, false);
		}

		private static async Task OpenKycEntryAsync(KycReference Reference, string Language, bool PreferDocumentChip)
		{
			if (await ShouldOpenDocumentChipFirstAsync(Reference, Language, PreferDocumentChip))
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(KycTravelDocumentPage), new KycProcessNavigationArgs(Reference));
				return;
			}

			await ServiceRef.NavigationService.GoToAsync(nameof(KycProcessPage), new KycProcessNavigationArgs(Reference));
		}

		private static async Task<bool> ShouldOpenDocumentChipFirstAsync(KycReference Reference, string Language, bool PreferDocumentChip)
		{
			if (!ServiceRef.Provider.GetRequiredService<NeuroAccessMaui.Services.Nfc.INfcIsoDepSessionService>().IsPlatformSupported)
			{
				return false;
			}

			KycProcess? Process = await Reference.GetProcess(Language);
			bool HasNfcPolicy = Process is not null &&
				Process.ApplicationPolicy.Mode == KycApplicationMode.Preview &&
				Process.EvidencePolicy.TravelDocument.Nfc.Enabled;
			if (!HasNfcPolicy)
				return false;

			if (Reference.HasFullTravelDocumentMrz ||
				!string.IsNullOrWhiteSpace(Reference.NfcReadoutXml))
			{
				return false;
			}

			if (PreferDocumentChip)
				return true;

			return Reference.Fields is null ||
				!Reference.Fields.Any(Field => !string.IsNullOrWhiteSpace(Field.Value));
		}

		private static bool TemplatesEqual(KycApplicationTemplate First, KycApplicationTemplate Second)
		{
			string? FirstId = First.Source?.ItemId;
			string? SecondId = Second.Source?.ItemId;

			if (!string.IsNullOrEmpty(FirstId) && !string.IsNullOrEmpty(SecondId))
				return string.Equals(FirstId, SecondId, System.StringComparison.Ordinal);

			if (First.Source is null && Second.Source is null &&
				!string.IsNullOrEmpty(First.Reference.KycXml) &&
				!string.IsNullOrEmpty(Second.Reference.KycXml))
			{
				return string.Equals(First.Reference.KycXml, Second.Reference.KycXml, System.StringComparison.Ordinal);
			}

			return false;
		}

		#endregion

		#region Loading (refactored to ObservableTask)

		/// <summary>
		/// Factory for the loader. Uses generation &amp; cancellation from TaskContext,
		/// reports simple progress, and performs UI changes on the main thread.
		/// </summary>
		private async Task LoadApplicationsAsync(TaskContext<int> ctx)
		{
			CancellationToken Ct = ctx.CancellationToken;
			IProgress<int> Progress = ctx.Progress;

			try
			{
				Progress.Report(0);

				// Clear existing (UI thread)
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.Applications.Clear();
					this.OnPropertyChanged(nameof(this.HasApplications));
				});

				// 1) Drafts (local). We show at most one (latest) current application.
				IEnumerable<KycReference> Refs = Array.Empty<KycReference>();
				try
				{
					// Database.Find<T>() doesn't accept CT directly; ensure we respect CT around the call.
					Ct.ThrowIfCancellationRequested();
					Refs = await Database.Find<KycReference>();
				}
				catch (OperationCanceledException) { throw; }
				catch (Exception Ex)
				{
					// Non-fatal; log and continue
					ServiceRef.LogService.LogException(Ex);
				}

				Ct.ThrowIfCancellationRequested();

				KycReference? Latest = Refs.OrderByDescending(r => r.UpdatedUtc).FirstOrDefault();
				LegalIdentity? ApprovedIdentity = ServiceRef.TagProfile.LegalIdentity;
				if (Latest is not null &&
					ApprovedIdentity?.State == IdentityState.Approved &&
					Latest.MatchesFinalIdentity(ApprovedIdentity) &&
					(Latest.GetEffectiveApplicationIdentityState() is null or IdentityState.Created))
				{
					await ServiceRef.KycService.UpdateSubmissionStateAsync(Latest, ApprovedIdentity);
				}

				Ct.ThrowIfCancellationRequested();

				IReadOnlyList<string> Withdrawn = await ServiceRef.KycService.GetWithdrawnApplicationIdsAsync();
				ApplicationRowItem? Row = Latest is null ? null : CurrentRowOf(Latest, Withdrawn);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.Applications.Clear();
					this.CurrentRow = Row;
					this.CurrentApplication = Latest;
					// KycReference does not notify bindings when its identity state changes in place.
					this.OnPropertyChanged(nameof(this.CurrentApplication));
					this.OnPropertyChanged(nameof(this.HasCurrentApplication));
					if (Latest is not null)
						this.Applications.Add(Latest);
				});

				Progress.Report(100);

				// Final notify
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.OnPropertyChanged(nameof(this.HasApplications));
					// If you want command states to react to loading completion:
					this.NotifyCommandsCanExecuteChanged();
				});

				// The earlier IDs come from the server, after the current application shows.
				_ = this.LoadEarlierAsync(Latest, Withdrawn);
			}
			catch (OperationCanceledException)
			{
				// Let ObservableTask mark as Canceled; avoid extra UI updates here.
				throw;
			}
			catch (Exception Ex)
			{
				// ObservableTask will capture/log, but keep behavior consistent.
				ServiceRef.LogService.LogException(Ex);
				throw;
			}
		}

		/// <summary>
		/// Makes the row of the current application, read as its status page reads it, so the chip says what the page and the
		/// ID card on Home say.
		/// </summary>
		/// <param name="Reference">The current application on the phone.</param>
		/// <param name="Withdrawn">The applications the user withdrew on this phone.</param>
		/// <returns>The row.</returns>
		private static ApplicationRowItem CurrentRowOf(KycReference Reference, IReadOnlyList<string> Withdrawn)
		{
			LegalIdentity? ProfileApplication = ServiceRef.TagProfile.IdentityApplication;
			LegalIdentity? InUse = ServiceRef.TagProfile.LegalIdentity;
			KycApplicationStatus Status = KycApplicationStatusResolver.Resolve(Reference, InUse, ProfileApplication);
			IdCardApplicationStatus ApplicationStatus = KycStatusRules.StatusOf(IdCardStateMapper.StatusFromName(Status.Kind.ToString()),
				KycApplicationWithdrawal.IsDirectApplication(Reference));
			int Confirmed = KycStatusRules.ConfirmedCountFor(Status.ActiveIdentityId, ProfileApplication?.Id, ServiceRef.TagProfile.NrReviews);
			ApplicationReview? Review = IdCardStateMapper.IsFor(Reference.ApplicationReview, Status.ActiveIdentityId) ? Reference.ApplicationReview : null;
			KycStatusState StatusState = KycStatusRules.StateOf(ApplicationStatus, Review, Confirmed);

			ApplicationListState State = ApplicationListRules.StateOf(StatusState, WasWithdrawn(Status.ActiveIdentityId, Withdrawn));
			ApplicationDateKind DateKind = ApplicationListRules.DateKindOf(State, true);
			DateTime When = DateKind switch
			{
				ApplicationDateKind.Started => Reference.CreatedUtc,
				ApplicationDateKind.Approved when InUse is not null && KycWithdrawRulesSame(InUse.Id, Status.ActiveIdentityId) => InUse.Updated,
				ApplicationDateKind.Approved => Reference.UpdatedUtc,
				_ => ProfileApplication is not null && KycWithdrawRulesSame(ProfileApplication.Id, Status.ActiveIdentityId)
					? ProfileApplication.Created
					: Reference.UpdatedUtc
			};

			string Kind = string.IsNullOrWhiteSpace(Reference.FriendlyName) ? L(nameof(AppResources.PersonalId)) : Reference.FriendlyName.Trim();
			string Key = Status.ActiveIdentityId ?? Reference.ObjectId ?? string.Empty;

			return new ApplicationRowItem(Key, Kind, DateTextOf(DateKind, When), State, ChipTextOf(State), null);
		}

		/// <summary>
		/// Reads the user's earlier IDs: those the server lists for the account that check out and hold the user's own chat
		/// address, and the ID in use, but not the current application. Without a connection, only the ID in use is listed.
		/// </summary>
		/// <param name="Current">The current application on the phone, if any.</param>
		/// <param name="Withdrawn">The applications the user withdrew on this phone.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task LoadEarlierAsync(KycReference? Current, IReadOnlyList<string> Withdrawn)
		{
			int Version = Interlocked.Increment(ref this.earlierVersion);
			List<ApplicationRowItem> Rows = [];

			try
			{
				await MainThread.InvokeOnMainThreadAsync(() => this.IsLoadingEarlier = true);

				LegalIdentity? InUse = ServiceRef.TagProfile.LegalIdentity;
				List<LegalIdentity> Identities = [];

				if (ServiceRef.XmppService.IsOnline)
				{
					try
					{
						LegalIdentity[] All = await ServiceRef.XmppService.GetLegalIdentities();
						string? Address = OwnAddress();

						foreach (LegalIdentity Identity in All)
						{
							if (Identity is null || Current?.MatchesIdentityId(Identity.Id) == true)
								continue;

							// The list comes in an answer that Waher matches by its number alone, so an ID is listed only when it
							// checks out now and holds the user's own address.
							(IdCheck Check, DateTime _) = await ReceivedIdCheck.CheckAsync(Identity);
							if (IdCheckRules.ListsAsOlderId(Check, Identity.GetJid(), Address))
								Identities.Add(Identity);
						}
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}

				if (InUse is not null &&
					Current?.MatchesIdentityId(InUse.Id) != true &&
					!Identities.Any(Identity => KycWithdrawRulesSame(Identity.Id, InUse.Id)))
				{
					Identities.Add(InUse);
				}

				foreach (LegalIdentity Identity in Identities.OrderByDescending(Identity => Identity.Created))
					Rows.Add(EarlierRowOf(Identity, InUse, Withdrawn));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				if (Version != Volatile.Read(ref this.earlierVersion))
					return;

				this.EarlierRows.Clear();
				foreach (ApplicationRowItem Row in Rows)
					this.EarlierRows.Add(Row);

				this.HasEarlier = this.EarlierRows.Count > 0;
				this.IsLoadingEarlier = false;
			});
		}

		/// <summary>
		/// Makes the row of an earlier ID of the user's.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="InUse">The ID the app uses for the user, if any.</param>
		/// <param name="Withdrawn">The applications the user withdrew on this phone.</param>
		/// <returns>The row.</returns>
		private static ApplicationRowItem EarlierRowOf(LegalIdentity Identity, LegalIdentity? InUse, IReadOnlyList<string> Withdrawn)
		{
			bool IsInUse = InUse is not null && KycWithdrawRulesSame(InUse.Id, Identity.Id);
			bool IsPersonalId = HasName(Identity);
			bool IsExpired = Identity.To != DateTime.MinValue && Identity.To != DateTime.MaxValue &&
				IdCardStateMapper.ToUtc(Identity.To) < DateTime.UtcNow;

			ApplicationListState State = ApplicationListRules.StateOfEarlier(StatusOf(Identity.State), IsInUse, IsExpired,
				WasWithdrawn(Identity.Id, Withdrawn));
			ApplicationDateKind DateKind = ApplicationListRules.DateKindOf(State, IsPersonalId);
			DateTime When = DateKind == ApplicationDateKind.Approved ? Identity.Updated : Identity.Created;
			string Kind = IsPersonalId ? L(nameof(AppResources.PersonalId)) : L(nameof(AppResources.IdCardChipBasic));

			return new ApplicationRowItem(Identity.Id, Kind, DateTextOf(DateKind, When), State, ChipTextOf(State), Identity);
		}

		/// <summary>
		/// Gets the ID card's view of an identity's state.
		/// </summary>
		/// <param name="State">The identity's state.</param>
		/// <returns>The state.</returns>
		private static IdCardIdentityStatus StatusOf(IdentityState State)
		{
			return State switch
			{
				IdentityState.Created => IdCardIdentityStatus.Created,
				IdentityState.Approved => IdCardIdentityStatus.Approved,
				IdentityState.Rejected => IdCardIdentityStatus.Rejected,
				IdentityState.Obsoleted => IdCardIdentityStatus.Obsoleted,
				IdentityState.Compromised => IdCardIdentityStatus.Compromised,
				_ => IdCardIdentityStatus.None
			};
		}

		/// <summary>
		/// Gets if an ID holds the user's name, which makes it a Personal ID. The basic ID from sign-up holds none.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>If it holds a name.</returns>
		private static bool HasName(LegalIdentity Identity)
		{
			if (!string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.FullName]))
				return true;

			return !string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.FirstName]) &&
				!string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.LastNames]);
		}

		/// <summary>
		/// Gets if the user withdrew an application on this phone.
		/// </summary>
		/// <param name="IdentityId">The application's identifier.</param>
		/// <param name="Withdrawn">The applications the user withdrew on this phone.</param>
		/// <returns>If it was withdrawn.</returns>
		private static bool WasWithdrawn(string? IdentityId, IReadOnlyList<string> Withdrawn)
		{
			return !string.IsNullOrWhiteSpace(IdentityId) && Withdrawn.Any(Id => KycWithdrawRulesSame(Id, IdentityId));
		}

		/// <summary>
		/// Compares two identity identifiers, as the withdrawal rules do.
		/// </summary>
		/// <param name="First">The first identifier.</param>
		/// <param name="Second">The second identifier.</param>
		/// <returns>If they name the same identity.</returns>
		private static bool KycWithdrawRulesSame(string? First, string? Second)
		{
			return KycWithdrawRules.SameApplication(First, Second);
		}

		/// <summary>
		/// Gets the words of a row's chip, the same as the ID card's.
		/// </summary>
		/// <param name="State">The state in the list.</param>
		/// <returns>The words.</returns>
		private static string ChipTextOf(ApplicationListState State)
		{
			return State switch
			{
				ApplicationListState.NotSent => L(nameof(AppResources.IdCardChipNotSent)),
				ApplicationListState.WaitingForConfirmation => L(nameof(AppResources.IdCardChipWaitingConfirmation)),
				ApplicationListState.NeedsChanges => L(nameof(AppResources.IdCardChipNeedsChanges)),
				ApplicationListState.Finishing => L(nameof(AppResources.IdCardChipFinishing)),
				ApplicationListState.NotApproved => L(nameof(AppResources.IdCardChipNotApproved)),
				ApplicationListState.Approved => L(nameof(AppResources.Approved)),
				ApplicationListState.Expired => L(nameof(AppResources.Expired)),
				ApplicationListState.Replaced => L(nameof(AppResources.IdCardChipReplaced)),
				ApplicationListState.Withdrawn => L(nameof(AppResources.KycChipWithdrawn)),
				ApplicationListState.Blocked => L(nameof(AppResources.IdCardChipBlocked)),
				ApplicationListState.RanOutOfTime => L(nameof(AppResources.IdCardChipRanOutOfTime)),
				_ => L(nameof(AppResources.IdCardChipChecking))
			};
		}

		/// <summary>
		/// Gets a row's dated line, such as "Sent today at 18:20", "Approved 12 Mar 2025" or "Made at sign-up, 1 Mar 2025".
		/// </summary>
		/// <param name="Kind">Which date the row shows.</param>
		/// <param name="Utc">The date, in UTC.</param>
		/// <returns>The line, or an empty string when the date is not known.</returns>
		private static string DateTextOf(ApplicationDateKind Kind, DateTime Utc)
		{
			if (Utc == DateTime.MinValue || Utc == DateTime.MaxValue)
				return string.Empty;

			string When = WhenText(Utc);
			return Kind switch
			{
				ApplicationDateKind.Started => ServiceRef.Localizer[nameof(AppResources.KycListStarted), When],
				ApplicationDateKind.Approved => ServiceRef.Localizer[nameof(AppResources.KycListApproved), When],
				ApplicationDateKind.MadeAtSignUp => ServiceRef.Localizer[nameof(AppResources.KycListMadeAtSignUp), When],
				_ => ServiceRef.Localizer[nameof(AppResources.KycListSent), When]
			};
		}

		/// <summary>
		/// Writes a moment as the list shows it: the time today, such as "today at 18:20", or else the date, such as
		/// "12 Mar 2025".
		/// </summary>
		/// <param name="Utc">The moment, in UTC.</param>
		/// <returns>The moment in words.</returns>
		private static string WhenText(DateTime Utc)
		{
			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			DateTime Local = IdCardStateMapper.ToUtc(Utc).ToLocalTime();

			return Local.Date == DateTime.Today
				? ServiceRef.Localizer[nameof(AppResources.ChatTimeToday), Local.ToString("t", Culture)]
				: Local.ToString("d MMM yyyy", Culture);
		}

		/// <summary>
		/// Gets the user's own chat address.
		/// </summary>
		/// <returns>The address, or null when it is not known.</returns>
		private static string? OwnAddress()
		{
			string? Account = ServiceRef.TagProfile.Account;
			string? Domain = ServiceRef.TagProfile.Domain;

			return string.IsNullOrEmpty(Account) || string.IsNullOrEmpty(Domain) ? null : Account + "@" + Domain;
		}

		/// <summary>
		/// Gets a localized text.
		/// </summary>
		/// <param name="Key">The text's key.</param>
		/// <returns>The text.</returns>
		private static string L(string Key)
		{
			return ServiceRef.Localizer[Key];
		}

		private async Task LoadAvailableApplicationsAsync(TaskContext<int> ctx)
		{
			CancellationToken Ct = ctx.CancellationToken;
			IProgress<int> Progress = ctx.Progress;

			try
			{
				Progress.Report(0);

				string Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
				Ct.ThrowIfCancellationRequested();
				KycApplicationPage Page = await ServiceRef.KycService.LoadKycApplicationsPageAsync(null, null, 0, availableTemplatesPageSize, Language, Ct).ConfigureAwait(false);

				Ct.ThrowIfCancellationRequested();

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.AvailableApplications.Clear();
					this.TemplateRows.Clear();
					foreach (KycApplicationTemplate Template in Page.Templates)
					{
						this.AvailableApplications.Add(Template);
						this.TemplateRows.Add(new ApplicationTemplateItem(Template));
					}
					this.availableApplicationsPage = Page;
					// Only show Load More if full page, remote (not fallback), and server hints more.
					this.HasMoreAvailableTemplates = !Page.UsedFallback && Page.Templates.Count == availableTemplatesPageSize && Page.HasMoreAfter;
				});

				Progress.Report(100);
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				throw;
			}
		}

		#endregion
	}
}
