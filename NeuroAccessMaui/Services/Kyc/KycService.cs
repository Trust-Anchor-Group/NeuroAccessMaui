using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Channels;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc.Domain;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Kyc.Photography;
using NeuroAccessMaui.Services.Kyc.ViewModels;
using NeuroAccessMaui.Services.Resilience;
using NeuroAccessMaui.Services.Resilience.Dispatch;
using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UI.MVVM;
using NeuroAccessMaui.UI.MVVM.Building;
using NeuroAccessMaui.UI.MVVM.Policies;
using Waher.Runtime.Inventory;
using Waher.Persistence;
using Waher.Persistence.Filters;
using Waher.Runtime.Settings;
using SkiaSharp;
using Waher.Networking.XMPP.Contracts;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Xml;
using Microsoft.Maui.Storage;
using Waher.Networking.XMPP.PubSub;
using Waher.Networking.XMPP.ResultSetManagement;
using Waher.Security;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Service providing KYC process loading, validation, snapshotting and persistence.
	/// Implements ordered, serialized snapshot persistence to avoid data races.
	/// </summary>
	[Singleton]
	public class KycService : IKycService, IDisposable
	{
		private static readonly string[] fallbackKycTemplateFiles = new string[]
		{
			"PersonalId.xml"
		};
		private const string kycTemplateNodeId = "NeuroAccessKyc";
		private const int defaultTemplatePageSize = 20;
		private const string unknownTelemetryValue = "Unknown";
		private const string photoVerificationMethod = "Photo";

		/// <summary>
		/// How an application sent with the document's chip read is recorded in
		/// <see cref="KycReference.SubmittedVerificationMethod"/>.
		/// </summary>
		public const string NfcVerificationMethod = "NFC";
		private const char abandonedApplicationIdentityIdSeparator = '|';
		private static readonly SemaphoreSlim abandonedApplicationIdentityIdsLock = new SemaphoreSlim(1, 1);
		private const string withdrawnApplicationIdsKey = "Kyc.WithdrawnApplicationIds";
		private const int maxWithdrawnApplicationIds = 50;
		private const int compressedMaxSide = 1920;
		private const int compressedJpegQuality = 80;
		private static readonly SemaphoreSlim withdrawnApplicationIdsLock = new SemaphoreSlim(1, 1);

		/// <summary>
		/// Results of the automatic check of applications the app has not yet recorded as sent. The result can come before
		/// the app records the sending, and is applied when it does.
		/// </summary>
		private readonly KycHeldReviews heldReviews = new KycHeldReviews();

		private readonly System.Collections.Concurrent.ConcurrentDictionary<string, AsyncLock> referenceLocks = new();
		private readonly Channel<string> autosaveChannel;
		private readonly System.Collections.Concurrent.ConcurrentDictionary<string, AutosaveEntry> pendingAutosave = new();
		private readonly CancellationTokenSource autosaveCts = new();
		private readonly Task autosaveWorkerTask;

		// Snapshot metrics (exposed for future diagnostics)
		private long snapshotsPersisted = 0;
		private long snapshotsSkipped = 0;

		private sealed class AutosaveEntry
		{
			public AutosaveEntry(KycReference reference, KycReferenceSnapshot snapshot)
			{
				this.Reference = reference;
				this.Snapshot = snapshot;
			}
			public KycReference Reference { get; }
			public KycReferenceSnapshot Snapshot { get; }
		}

		private bool disposedValue;
		public event EventHandler<ApplicationReviewEventArgs>? ApplicationReviewUpdated;

		/// <summary>
		/// Creates a new instance of the <see cref="KycService"/> class.
		/// Initializes the autosave channel and background worker.
		/// </summary>
		public KycService()
		{
			this.UserWithdrawals = new KycUserWithdrawals(IdentityId => _ = RememberWithdrawnApplicationAsync(IdentityId));
			this.autosaveChannel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions
			{
				SingleReader = true,
				SingleWriter = false,
				AllowSynchronousContinuations = false
			});
			this.autosaveWorkerTask = Task.Run(this.AutosaveWorkerLoop);
		}

		/// <summary>
		/// Background worker that serially persists the latest pending snapshot per reference.
		/// </summary>
		private async Task AutosaveWorkerLoop()
		{
			ChannelReader<string> Reader = this.autosaveChannel.Reader;
			while (await Reader.WaitToReadAsync(this.autosaveCts.Token).ConfigureAwait(false))
			{
				while (Reader.TryRead(out string? Key))
				{
					if (this.autosaveCts.IsCancellationRequested)
						return;
					if (!this.pendingAutosave.TryRemove(Key, out AutosaveEntry? Entry))
						continue; // Coalesced away
					try
					{
						await this.SaveSnapshotAsync(Entry.Reference, Entry.Snapshot, false).ConfigureAwait(false);
					}
					catch (OperationCanceledException)
					{
						return;
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.AutosaveWorker"));
					}
				}
			}
		}

		#region Loading & Persistence

		/// <summary>
		/// Loads the single persisted <see cref="KycReference"/> (creating a new one if none exists) and ensures KYC XML is available.
		/// Optionally localizes the friendly name using the provided language.
		/// </summary>
		/// <param name="Lang">Optional language code for process localization.</param>
		/// <param name="Template">Optional KYC application template to apply to the reference.</param>
		/// <returns>The loaded reference.</returns>
		public async Task<KycReference> LoadKycReferenceAsync(string? Lang = null, KycApplicationTemplate? Template = null)
		{
			KycReference? LoadedReference;
			try
			{
				LoadedReference = await ServiceRef.StorageService.FindFirstDeleteRest<KycReference>();
			}
			catch (Exception FindEx)
			{
				ServiceRef.LogService.LogException(FindEx, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				LoadedReference = null;
			}

			if (LoadedReference is null || string.IsNullOrEmpty(LoadedReference.ObjectId))
			{
				LoadedReference = new KycReference
				{
					CreatedUtc = DateTime.UtcNow
				};
				try
				{
					await ServiceRef.StorageService.Insert(LoadedReference);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				}
			}

			KycApplicationTemplate? TemplateToApply = Template;
			if (TemplateToApply is null && string.IsNullOrEmpty(LoadedReference.KycXml))
			{
				try
				{
					KycApplicationPage TemplatePage = await this.LoadKycApplicationsPageAsync(null, null, null, 1, Lang).ConfigureAwait(false);
					TemplateToApply = TemplatePage.Templates.FirstOrDefault();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				}
			}

			if (TemplateToApply is not null)
			{
				try
				{
					await this.ApplyTemplateToReferenceAsync(LoadedReference, TemplateToApply, Lang).ConfigureAwait(false);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				}
			}

			if (string.IsNullOrEmpty(LoadedReference.KycXml))
			{
				try
				{
					await this.ApplyBundledTemplateAsync(LoadedReference, Lang).ConfigureAwait(false);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				}
			}

			// Localize friendly name if available
			try
			{
				KycProcess? Process = await LoadedReference.GetProcess(Lang).ConfigureAwait(false);
				if (Process?.Name is not null)
				{
					string NewName = Process.Name.Text;
					if (!string.Equals(LoadedReference.FriendlyName, NewName, StringComparison.Ordinal))
					{
						LoadedReference.FriendlyName = NewName;
						try { await ServiceRef.StorageService.Update(LoadedReference); } catch { }
					}
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
			}

			return LoadedReference;
		}

		/// <summary>
		/// Persists an existing <see cref="KycReference"/> instance (insert or update).
		/// </summary>
		/// <param name="Reference">Reference to persist.</param>
		public async Task SaveKycReferenceAsync(KycReference Reference)
		{
			try
			{
				if (string.IsNullOrEmpty(Reference.ObjectId))
					await ServiceRef.StorageService.Insert(Reference);
				else
					await ServiceRef.StorageService.Update(Reference);
			}
			catch (KeyNotFoundException)
			{
				await ServiceRef.StorageService.Insert(Reference);
			}
		}

		/// <inheritdoc/>
		public async Task<KycReference?> FindReferenceByIdentityIdAsync(string? IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return null;

			string NormalizedIdentityId = IdentityId.Trim();

			try
			{
				KycReference? LegacyMatch = await Database.FindFirstIgnoreRest<KycReference>(
					new FilterFieldEqualTo(nameof(KycReference.CreatedIdentityId), NormalizedIdentityId)).ConfigureAwait(false);
				if (LegacyMatch is not null)
					return LegacyMatch;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
			}

			try
			{
				IEnumerable<KycReference> References = await Database.Find<KycReference>().ConfigureAwait(false);
				return References
					.Where(Reference => Reference.MatchesIdentityId(NormalizedIdentityId))
					.OrderByDescending(Reference => Reference.UpdatedUtc)
					.FirstOrDefault();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				return null;
			}
		}

		/// <summary>
		/// Loads available KYC references from the provider; falls back to local bundled test definition.
		/// Always returns a list (empty on failure).
		/// </summary>
		/// <param name="Lang">Optional language code.</param>
		public async Task<IReadOnlyList<KycReference>> LoadAvailableKycReferencesAsync(string? Lang = null)
		{
			try
			{
				KycApplicationPage Page = await this.LoadKycApplicationsPageAsync(null, null, null, null, Lang).ConfigureAwait(false);
				List<KycReference> References = new List<KycReference>();
				foreach (KycApplicationTemplate Template in Page.Templates)
				{
					References.Add(Template.Reference);
				}
				return References;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				return Array.Empty<KycReference>();
			}
		}

		public async Task<KycApplicationPage> LoadKycApplicationsPageAsync(string? After = null, string? Before = null, int? Index = null, int? Max = null, string? Lang = null, CancellationToken CancellationToken = default)
		{
			int PageSize = Max.HasValue && Max.Value > 0 ? Max.Value : defaultTemplatePageSize;
			string Domain = ServiceRef.TagProfile.Domain ?? string.Empty;
			string? ServiceAddress = ServiceRef.TagProfile.PubSubJid;

			bool IsInitialRequest = After is null && Before is null && (!Index.HasValue || Index.Value == 0);

			try
			{
				PubSubPageResult? PageResult = await ServiceRef.XmppService.GetItemsPageAsync(kycTemplateNodeId, ServiceAddress, After, Before, Index, PageSize).ConfigureAwait(false);
				if (PageResult is null && !string.IsNullOrWhiteSpace(ServiceAddress))
				{
					PageResult = await ServiceRef.XmppService.GetItemsPageAsync(kycTemplateNodeId, null, After, Before, Index, PageSize).ConfigureAwait(false);
				}
				if (PageResult is null)
				{
					if (IsInitialRequest)
					{
						IReadOnlyList<KycApplicationTemplate> FallbackTemplates = await this.LoadFallbackTemplatesAsync(Lang, CancellationToken).ConfigureAwait(false);
						return new KycApplicationPage(FallbackTemplates, null, true);
					}
					// Subsequent page but could not load -> return empty page, no fallback.
					return new KycApplicationPage(Array.Empty<KycApplicationTemplate>(), null, false);
				}

				IReadOnlyList<KycApplicationTemplate> Templates = await this.ConvertToTemplatesAsync(PageResult.Items, Domain, Lang, CancellationToken).ConfigureAwait(false);
				if (Templates.Count == 0)
				{
					if (IsInitialRequest)
					{
						IReadOnlyList<KycApplicationTemplate> FallbackTemplates = await this.LoadFallbackTemplatesAsync(Lang, CancellationToken).ConfigureAwait(false);
						return new KycApplicationPage(FallbackTemplates, PageResult.ResultPage, true);
					}
					// No more remote items -> return empty page without fallback.
					return new KycApplicationPage(Array.Empty<KycApplicationTemplate>(), PageResult.ResultPage, false);
				}

				return new KycApplicationPage(Templates, PageResult.ResultPage, false);
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				if (IsInitialRequest)
				{
					IReadOnlyList<KycApplicationTemplate> FallbackTemplates = await this.LoadFallbackTemplatesAsync(Lang, CancellationToken).ConfigureAwait(false);
					return new KycApplicationPage(FallbackTemplates, null, true);
				}
				return new KycApplicationPage(Array.Empty<KycApplicationTemplate>(), null, false);
			}
		}

		private async Task<IReadOnlyList<KycApplicationTemplate>> ConvertToTemplatesAsync(PubSubItem[]? Items, string Domain, string? Lang, CancellationToken CancellationToken)
		{
			List<KycApplicationTemplate> Templates = new List<KycApplicationTemplate>();
			if (Items is null || Items.Length == 0)
				return Templates;

			foreach (PubSubItem Item in Items)
			{
				CancellationToken.ThrowIfCancellationRequested();

				if (!KycApplicationItem.TryCreate(Item, out KycApplicationItem? Application) || Application is null)
					continue;

				try
				{
					KycApplicationTemplate? Template = await this.CreateTemplateAsync(Application, Application.ProcessXml, Domain, Lang, CancellationToken).ConfigureAwait(false);
					if (Template is not null)
						Templates.Add(Template);
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				}
			}

			return Templates;
		}

		private async Task<KycApplicationTemplate?> CreateTemplateAsync(KycApplicationItem? Application, string Xml, string Domain, string? Lang, CancellationToken CancellationToken)
		{
			CancellationToken.ThrowIfCancellationRequested();
			bool IsValid = await this.ValidateKycXmlAsync(string.IsNullOrWhiteSpace(Domain) ? "unknown" : Domain, Xml).ConfigureAwait(false);
			if (!IsValid)
				return null;

			CancellationToken.ThrowIfCancellationRequested();
			KycProcess Process = await KycProcessParser.LoadProcessAsync(Xml, Lang).ConfigureAwait(false);
			string? FriendlyName = Process.Name?.PrimaryText;
			if (string.IsNullOrWhiteSpace(FriendlyName) && Application is not null)
				FriendlyName = Application.PrimaryDisplayName ?? Application.DisplayName;
			if (string.IsNullOrWhiteSpace(FriendlyName) && Application is not null)
				FriendlyName = Application.ItemId;
			if (string.IsNullOrWhiteSpace(FriendlyName))
				FriendlyName = "KYC Application";

			KycReference Reference = KycReference.FromProcess(Process, Xml, FriendlyName);
			return new KycApplicationTemplate(Reference, Application);
		}

		private async Task<IReadOnlyList<KycApplicationTemplate>> LoadFallbackTemplatesAsync(string? Lang, CancellationToken CancellationToken)
		{
			List<KycApplicationTemplate> Templates = new List<KycApplicationTemplate>();
			foreach (string FileName in fallbackKycTemplateFiles)
			{
				try
				{
					string Xml = await this.LoadBundledKycXmlAsync(FileName, CancellationToken).ConfigureAwait(false);
					KycApplicationTemplate? Template = await this.CreateTemplateAsync(null, Xml, "fallback", Lang, CancellationToken).ConfigureAwait(false);
					if (Template is not null)
						Templates.Add(Template);
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				}
			}

			return Templates;
		}

		private async Task<string> LoadBundledKycXmlAsync(string FileName, CancellationToken CancellationToken)
		{
			CancellationToken.ThrowIfCancellationRequested();
			using Stream Stream = await FileSystem.OpenAppPackageFileAsync(FileName);
			using StreamReader Reader = new StreamReader(Stream);
			string Xml = await Reader.ReadToEndAsync(CancellationToken).ConfigureAwait(false);
			return Xml;
		}

		private async Task<bool> ValidateKycXmlAsync(string Domain, string Xml)
		{
			try
			{
				bool Valid = await ServiceRef.XmlSchemaValidationService.ValidateAsync(Constants.Schemes.NeuroAccessKycProcessUrl, Xml).ConfigureAwait(false);
				if (Valid)
				{
					ServiceRef.LogService.LogDebug("KycXmlValidationPrimarySuccess", new KeyValuePair<string, object?>("Domain", Domain));
					return true;
				}

				bool LegacyValid = await ServiceRef.XmlSchemaValidationService.ValidateAsync(Constants.Schemes.KYCProcess, Xml).ConfigureAwait(false);
				if (LegacyValid)
				{
					ServiceRef.LogService.LogInformational(
						"KycXmlValidationFallbackSuccess",
						new KeyValuePair<string, object?>("Domain", Domain),
						new KeyValuePair<string, object?>("LegacyKey", Constants.Schemes.KYCProcess));
					return true;
				}

				ServiceRef.LogService.LogWarning(
					"KycXmlValidationBothFailed",
					new KeyValuePair<string, object?>("Domain", Domain),
					new KeyValuePair<string, object?>("PrimaryKey", Constants.Schemes.NeuroAccessKycProcessUrl),
					new KeyValuePair<string, object?>("LegacyKey", Constants.Schemes.KYCProcess));
				return false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				return false;
			}
		}

		private async Task ApplyTemplateToReferenceAsync(KycReference Reference, KycApplicationTemplate Template, string? Lang)
		{
			if (Template.Reference.KycXml is null)
				return;

			string Xml = Template.Reference.KycXml;
			KycProcess Process = await KycProcessParser.LoadProcessAsync(Xml, Lang).ConfigureAwait(false);

			Reference.SetProcess(Process, Xml, DateTime.UtcNow, DateTime.UtcNow);
			string? ItemId = Template.Source?.ItemId;
			Reference.KycTemplateId = string.IsNullOrWhiteSpace(ItemId)
				? null
				: ItemId.Trim();
			string? FriendlyName = Process.Name?.PrimaryText ?? Template.Reference.FriendlyName;
			if (!string.IsNullOrWhiteSpace(FriendlyName))
				Reference.FriendlyName = FriendlyName;
		}

		private async Task ApplyBundledTemplateAsync(KycReference Reference, string? Lang)
		{
			string Xml = await this.LoadBundledKycXmlAsync(fallbackKycTemplateFiles[0], default).ConfigureAwait(false);
			KycProcess Process = await KycProcessParser.LoadProcessAsync(Xml, Lang).ConfigureAwait(false);
			Reference.SetProcess(Process, Xml, DateTime.UtcNow, DateTime.UtcNow);
			Reference.KycTemplateId = null;
			string? FriendlyName = Process.Name?.Text;
			if (!string.IsNullOrWhiteSpace(FriendlyName))
				Reference.FriendlyName = FriendlyName;
		}

		#endregion

		#region Validation
		/// <summary>
		/// Validates all visible fields on a page (including sections) using synchronous and asynchronous validators.
		/// </summary>
		/// <param name="Page">Page to validate.</param>
		/// <returns>True if all visible fields validate; otherwise false.</returns>
		public async Task<bool> ValidatePageAsync(KycPage Page)
		{
			if (Page is null)
				return false;
			IEnumerable<ObservableKycField> Fields = Page.VisibleFields;
			ReadOnlyObservableCollection<KycSection> Sections = Page.VisibleSections;
			if (Sections is not null)
				Fields = Fields.Concat(Sections.SelectMany(S => S.VisibleFields));
			bool Ok = true;
			List<Task> Tasks = new();
			foreach (ObservableKycField Field in Fields)
			{
				Field.ForceSynchronousValidation();
				Field.ValidationTask.Run();
				Task T = MainThread.InvokeOnMainThreadAsync(async () =>
				{
					await Field.ValidationTask.WaitAllAsync();
					if (!Field.IsValid)
						Ok = false;
				});
				Tasks.Add(T);
			}
			await Task.WhenAll(Tasks);
			return Ok;
		}

		/// <summary>
		/// Finds the first visible page index that fails validation, or -1 if all visible pages are valid.
		/// </summary>
		/// <param name="Process">KYC process.</param>
		public async Task<int> GetFirstInvalidVisiblePageIndexAsync(KycProcess Process)
		{
			if (Process is null)
				return -1;
			for (int i = 0; i < Process.Pages.Count; i++)
			{
				KycPage Page = Process.Pages[i];
				if (!Page.IsVisible(Process.Values))
					continue;
				if (!await this.ValidatePageAsync(Page))
					return i;
			}
			return -1;
		}
		#endregion

		#region Data Preparation
		/// <summary>
		/// Builds identity properties and attachments (images) from a process, respecting visibility and transforms.
		/// </summary>
		public async Task<(IReadOnlyList<Property> Properties, IReadOnlyList<LegalIdentityAttachment> Attachments)> PreparePropertiesAndAttachmentsAsync(KycProcess Process, CancellationToken CancellationToken)
		{
			List<Property> Mapped = new();
			List<LegalIdentityAttachment> Attachments = new();
			foreach (KycPage Page in Process.Pages)
			{
				if (!Page.IsVisible(Process.Values))
					continue;
				foreach (ObservableKycField Field in Page.VisibleFields)
				{
					if (this.CheckAndHandleFile(Process, Field, Attachments))
						continue;
					foreach (Property P in await this.BuildPropertiesFromFieldAsync(Process, Field, CancellationToken))
						Mapped.Add(P);
				}
				foreach (KycSection Section in Page.AllSections)
				{
					foreach (ObservableKycField Field in Section.VisibleFields)
					{
						if (this.CheckAndHandleFile(Process, Field, Attachments))
							continue;
						foreach (Property P in await this.BuildPropertiesFromFieldAsync(Process, Field, CancellationToken))
							Mapped.Add(P);
					}
				}
			}
			KycOrderingComparer Comparer = KycOrderingComparer.Create(Process);
			Mapped.Sort(Comparer.PropertyComparer);
			return (Mapped, Attachments);
		}

		/// <summary>
		/// Prepares the minimal preview identity properties used to reserve an identity before NFC readout.
		/// </summary>
		/// <param name="Reference">Reference containing the active KYC process and field values.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>Preview reservation properties.</returns>
		public async Task<IReadOnlyList<Property>> PreparePreviewReservationPropertiesAsync(KycReference Reference, CancellationToken CancellationToken)
		{
			if (Reference is null)
				return Array.Empty<Property>();

			string Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
			KycProcess? Process = await Reference.GetProcess(Language).ConfigureAwait(false);
			if (Process is null)
				return Array.Empty<Property>();

			Reference.ApplyEvidenceStateToProcess(Process);
			(IReadOnlyList<Property> Properties, _) = await this.PreparePropertiesAndAttachmentsAsync(Process, CancellationToken).ConfigureAwait(false);
			List<Property> Result = Properties.ToList();
			KycService.AddApplicationRequiredProperties(Process, Result);

			KycOrderingComparer Comparer = KycOrderingComparer.Create(Process);
			Result.Sort(Comparer.PropertyComparer);
			return Result;
		}

		/// <summary>
		/// Captures a snapshot and schedules an asynchronous persistence operation (coalescing by reference).
		/// </summary>
		public Task ScheduleSnapshotAsync(KycReference Reference, KycProcess Process, KycNavigationSnapshot Navigation, double Progress, string? CurrentPageId)
		{
			if (Reference is null || Process is null)
				return Task.CompletedTask;
			AsyncLock Lock = this.GetLockFor(Reference);
			return this.ScheduleSnapshotCoreAsync(Lock, Reference, Process, Navigation, Progress, CurrentPageId);
		}

		private async Task ScheduleSnapshotCoreAsync(AsyncLock Lock, KycReference Reference, KycProcess Process, KycNavigationSnapshot Navigation, double Progress, string? CurrentPageId)
		{
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				KycReferenceSnapshot Snapshot = CreateSnapshot(Reference, Process, Navigation, Progress, CurrentPageId);
				string Key = Reference.ObjectId ?? string.Empty;
				this.pendingAutosave[Key] = new AutosaveEntry(Reference, Snapshot); // coalesce to latest
				_ = this.autosaveChannel.Writer.TryWrite(Key);
			}
		}

		/// <summary>
		/// Captures a snapshot and persists it immediately (bypasses the autosave queue).
		/// </summary>
		public async Task FlushSnapshotAsync(KycReference Reference, KycProcess Process, KycNavigationSnapshot Navigation, double Progress, string? CurrentPageId)
		{
			if (Reference is null || Process is null)
				return;
			AsyncLock Lock = this.GetLockFor(Reference);
			KycReferenceSnapshot Snapshot;
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				Snapshot = CreateSnapshot(Reference, Process, Navigation, Progress, CurrentPageId);
			}
			try
			{
				await this.SaveSnapshotAsync(Reference, Snapshot, true).ConfigureAwait(false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ImmediateAutosave"));
			}
			string Key = Reference.ObjectId ?? string.Empty;
			this.pendingAutosave.TryRemove(Key, out _);
		}

		/// <summary>
		/// Records submission data (identity id + state) and persists the reference.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Submitted identity.</param>
		/// <param name="UsedNfc">True when NFC evidence was included in the submitted application.</param>
		public async Task ApplySubmissionAsync(KycReference Reference, LegalIdentity Identity, bool UsedNfc)
		{
			if (Reference is null || Identity is null)
				return;
			bool SubmissionTransition;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				SubmissionTransition = !string.Equals(Reference.FinalIdentityId, Identity.Id, StringComparison.OrdinalIgnoreCase) ||
					Reference.IdentityStage is KycIdentityApplicationStage.None or KycIdentityApplicationStage.ReservedPreview;
				Reference.CreatedIdentityId = Identity.Id;
				Reference.CreatedIdentityState = Identity.State;
				Reference.FinalIdentityId = Identity.Id;
				Reference.FinalIdentityState = Identity.State;
				Reference.IdentityStage = Identity.State == IdentityState.Approved
					? KycIdentityApplicationStage.Completed
					: KycIdentityApplicationStage.FinalPendingApproval;
				Reference.AdoptedIdentityId = null;
				if (SubmissionTransition)
					KycService.SetSubmittedTelemetry(Reference, UsedNfc);
				Reference.ApplicationReview = await StoredReviewForAsync(Reference, Identity.Id).ConfigureAwait(false);
				Reference.RejectionMessage = null;
				Reference.RejectionCode = null;
				Reference.InvalidClaims = null;
				Reference.InvalidPhotos = null;
				Reference.InvalidClaimDetails = null;
				Reference.InvalidPhotoDetails = null;
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);
			}

			if (SubmissionTransition)
			{
				KycService.TryLogIdentityTelemetry(Constants.LogEventIds.IdApplicationSubmittedTelemetry, Reference);
				KycService.TryLogTerminalIdentityTelemetry(Reference, Identity.State, true);
			}

			await this.ApplyHeldReviewAsync(Reference, Identity.Id);
		}

		/// <summary>
		/// Records submission data for the preview identity and persists the reference.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Submitted preview identity.</param>
		/// <param name="UsedNfc">True when NFC evidence was included in the submitted application.</param>
		public async Task ApplyPreviewSubmissionAsync(KycReference Reference, LegalIdentity Identity, bool UsedNfc)
		{
			if (Reference is null || Identity is null)
				return;

			bool SubmissionTransition;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				SubmissionTransition = !string.Equals(Reference.PreviewIdentityId, Identity.Id, StringComparison.OrdinalIgnoreCase) ||
					Reference.IdentityStage is KycIdentityApplicationStage.None or KycIdentityApplicationStage.ReservedPreview;
				Reference.ReservedPreviewIdentityId = null;
				Reference.PreviewIdentityId = Identity.Id;
				Reference.PreviewIdentityState = Identity.State;
				Reference.FinalIdentityId = null;
				Reference.FinalIdentityState = null;
				Reference.IdentityStage = KycIdentityApplicationStage.PreviewPendingReview;
				Reference.AdoptedIdentityId = null;
				Reference.CreatedIdentityId = Identity.Id;
				Reference.CreatedIdentityState = Identity.State;
				if (SubmissionTransition)
					KycService.SetSubmittedTelemetry(Reference, UsedNfc);
				Reference.ApplicationReview = await StoredReviewForAsync(Reference, Identity.Id).ConfigureAwait(false);
				Reference.RejectionMessage = null;
				Reference.RejectionCode = null;
				Reference.InvalidClaims = null;
				Reference.InvalidPhotos = null;
				Reference.InvalidClaimDetails = null;
				Reference.InvalidPhotoDetails = null;
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);
			}

			if (SubmissionTransition)
			{
				KycService.TryLogIdentityTelemetry(Constants.LogEventIds.IdApplicationSubmittedTelemetry, Reference);
				KycService.TryLogTerminalIdentityTelemetry(Reference, Identity.State, false);
			}

			await this.ApplyHeldReviewAsync(Reference, Identity.Id);
		}

		/// <summary>
		/// Persists a preview identity that has been reserved but not submitted for review.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Reserved preview identity.</param>
		public async Task SetReservedPreviewIdentityAsync(KycReference Reference, LegalIdentity Identity)
		{
			if (Reference is null || Identity is null || string.IsNullOrWhiteSpace(Identity.Id))
				return;

			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				Reference.ReservedPreviewIdentityId = Identity.Id;
				Reference.PreviewIdentityId = null;
				Reference.PreviewIdentityState = null;
				Reference.FinalIdentityId = null;
				Reference.FinalIdentityState = null;
				Reference.IdentityStage = KycIdentityApplicationStage.ReservedPreview;
				Reference.CreatedIdentityId = Identity.Id;
				Reference.CreatedIdentityState = Identity.State;
				Reference.ApplicationReview = null;
				Reference.RejectionMessage = null;
				Reference.RejectionCode = null;
				Reference.InvalidClaims = null;
				Reference.InvalidPhotos = null;
				Reference.InvalidClaimDetails = null;
				Reference.InvalidPhotoDetails = null;
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);
			}
		}

		/// <summary>
		/// Clears a reserved preview identity without changing captured evidence or user-entered fields.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="ReservedPreviewIdentityId">Reserved preview identity identifier to forget.</param>
		public async Task ForgetReservedPreviewIdentityAsync(KycReference Reference, string ReservedPreviewIdentityId)
		{
			if (Reference is null || string.IsNullOrWhiteSpace(ReservedPreviewIdentityId))
				return;

			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				string NormalizedIdentityId = ReservedPreviewIdentityId.Trim();
				if (!Reference.IsReservedPreviewIdentity(NormalizedIdentityId))
					return;

				bool CreatedIdentityMatchesReservation =
					!string.IsNullOrWhiteSpace(Reference.CreatedIdentityId) &&
					string.Equals(Reference.CreatedIdentityId, NormalizedIdentityId, StringComparison.OrdinalIgnoreCase);

				Reference.ReservedPreviewIdentityId = null;
				if (CreatedIdentityMatchesReservation)
				{
					Reference.CreatedIdentityId = null;
					Reference.CreatedIdentityState = null;
				}

				if (Reference.IdentityStage == KycIdentityApplicationStage.ReservedPreview)
					Reference.IdentityStage = KycIdentityApplicationStage.None;

				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);
			}
		}

		/// <summary>
		/// Marks the approved preview identity and records that final identity creation is underway.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Approved preview identity.</param>
		public async Task MarkPreviewApprovedForFinalizationAsync(KycReference Reference, LegalIdentity Identity)
		{
			if (Reference is null || Identity is null)
				return;

			KycReference CallerReference = Reference;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				KycReference? PersistedReference = await LoadSubmissionReferenceAsync(CallerReference).ConfigureAwait(false);
				if (PersistedReference is null || !PersistedReference.IsPreviewIdentity(Identity.Id))
					return;
				Reference = PersistedReference;

				if (!string.IsNullOrWhiteSpace(Reference.FinalIdentityId))
					return;

				Reference.ReservedPreviewIdentityId = null;
				Reference.PreviewIdentityId ??= Identity.Id;
				Reference.PreviewIdentityState = Identity.State;
				Reference.IdentityStage = KycIdentityApplicationStage.FinalizationInProgress;
				Reference.CreatedIdentityId = Reference.PreviewIdentityId;
				Reference.CreatedIdentityState = IdentityState.Created;
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);
				CopySubmissionState(Reference, CallerReference);
			}
		}

		/// <summary>
		/// Records submission data for the final identity and persists the reference.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Submitted final identity.</param>
		public async Task ApplyFinalSubmissionAsync(KycReference Reference, LegalIdentity Identity)
		{
			if (Reference is null || Identity is null)
				return;

			KycReference CallerReference = Reference;
			bool StateTransition;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				KycReference? PersistedReference = await LoadSubmissionReferenceAsync(CallerReference).ConfigureAwait(false);
				if (PersistedReference is null)
					return;
				Reference = PersistedReference;
				if (!string.IsNullOrWhiteSpace(Reference.FinalIdentityId) &&
					(!Reference.IsFinalIdentity(Identity.Id) ||
						(Identity.State == IdentityState.Created && Reference.FinalIdentityState is not (null or IdentityState.Created))))
				{
					return;
				}

				StateTransition = Reference.FinalIdentityState != Identity.State ||
					!string.Equals(Reference.FinalIdentityId, Identity.Id, StringComparison.OrdinalIgnoreCase);
				Reference.ReservedPreviewIdentityId = null;
				Reference.FinalIdentityId = Identity.Id;
				Reference.FinalIdentityState = Identity.State;
				Reference.IdentityStage = Identity.State == IdentityState.Approved
					? KycIdentityApplicationStage.Completed
					: KycIdentityApplicationStage.FinalPendingApproval;
				Reference.CreatedIdentityId = Identity.Id;
				Reference.CreatedIdentityState = Identity.State;
				Reference.ApplicationReview = await StoredReviewForAsync(Reference, Identity.Id).ConfigureAwait(false);
				Reference.RejectionMessage = null;
				Reference.RejectionCode = null;
				Reference.InvalidClaims = null;
				Reference.InvalidPhotos = null;
				Reference.InvalidClaimDetails = null;
				Reference.InvalidPhotoDetails = null;
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);
				CopySubmissionState(Reference, CallerReference);
			}

			if (StateTransition)
				KycService.TryLogTerminalIdentityTelemetry(Reference, Identity.State, true);

			await this.ApplyHeldReviewAsync(Reference, Identity.Id);
		}

		/// <inheritdoc/>
		public async Task<bool> UpdateSubmissionStateAsync(KycReference Reference, LegalIdentity Identity)
		{
			if (Reference is null || Identity is null)
				return false;
			KycReference CallerReference = Reference;
			bool StateTransition;
			bool AllowApproval;
			bool RanOutOfTime;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				KycReference? PersistedReference = await LoadSubmissionReferenceAsync(CallerReference).ConfigureAwait(false);
				if (PersistedReference is null ||
					(!PersistedReference.MatchesIdentityId(Identity.Id) && !PersistedReference.MatchesFinalIdentity(Identity)))
				{
					return false;
				}
				Reference = PersistedReference;

				bool WasReservedPreview = Reference.IsReservedPreviewIdentity(Identity.Id) && !Reference.IsPreviewIdentity(Identity.Id);
				bool WasPreview = Reference.IsPreviewIdentity(Identity.Id);
				IdentityState? PreviousState = WasReservedPreview
					? Reference.CreatedIdentityState
					: WasPreview
						? Reference.PreviewIdentityState
						: Reference.FinalIdentityState ?? Reference.CreatedIdentityState;
				if (Identity.State == IdentityState.Created && PreviousState is not (null or IdentityState.Created))
					return false;

				bool HasFinalApplication = !string.IsNullOrWhiteSpace(Reference.FinalIdentityId);
				bool PreviewEndedBefore = KycServerStates.OfApplication(PreviousState) == KycServerState.Ended;
				bool PreviewObsoleted = WasPreview && Identity.State == IdentityState.Obsoleted;

				// An earlier version of the app stored an obsoleted preview but left the application waiting for its final ID.
				bool StuckFinishing = WasPreview && !HasFinalApplication &&
					Reference.IdentityStage == KycIdentityApplicationStage.FinalizationInProgress;

				// The server obsoletes a preview it removes, also one that was turned down. That tells nothing new, so the
				// application keeps the end it had, such as a review that asks for changes.
				if (WasPreview && !StuckFinishing && KycPreviewEndRules.KeepsEndedPreview(PreviewEndedBefore, PreviewObsoleted))
					return false;

				RanOutOfTime = PreviewObsoleted &&
					(StuckFinishing || KycPreviewEndRules.RanOutOfTime(HasFinalApplication, KycServerStates.OfApplication(PreviousState)));

				StateTransition = !WasReservedPreview && PreviousState != Identity.State;
				AllowApproval = !WasPreview;
				if (!WasPreview || string.IsNullOrWhiteSpace(Reference.FinalIdentityId))
				{
					Reference.CreatedIdentityId = Identity.Id;
					Reference.CreatedIdentityState = Identity.State;
				}
				if (Reference.IsReservedPreviewIdentity(Identity.Id) && !Reference.IsPreviewIdentity(Identity.Id))
				{
					Reference.IdentityStage = KycIdentityApplicationStage.ReservedPreview;
					Reference.FinalIdentityId = null;
					Reference.FinalIdentityState = null;
				}
				else if (Reference.IsPreviewIdentity(Identity.Id))
				{
					Reference.PreviewIdentityState = Identity.State;
					if (Identity.State == IdentityState.Approved &&
						string.IsNullOrWhiteSpace(Reference.FinalIdentityId))
					{
						Reference.IdentityStage = KycIdentityApplicationStage.FinalizationInProgress;
					}
					else if (Identity.IsDiscarded() &&
						Reference.IdentityStage == KycIdentityApplicationStage.FinalizationInProgress &&
						string.IsNullOrWhiteSpace(Reference.FinalIdentityId))
					{
						// The preview ended before its final application was sent, so the application no longer waits for its
						// final ID: it shows how the preview ended.
						Reference.IdentityStage = KycIdentityApplicationStage.PreviewPendingReview;
					}
				}
				else
				{
					Reference.FinalIdentityId = Identity.Id;
					Reference.FinalIdentityState = Identity.State;
					Reference.IdentityStage = Identity.State == IdentityState.Approved
						? KycIdentityApplicationStage.Completed
						: KycIdentityApplicationStage.FinalPendingApproval;
				}

				// The chip check was read for the application that ended, so it can never go with the next one, which reads the
				// chip again. The scan is kept, as when the user withdraws. While the application waits or is approved, the
				// chip check stays, since its final application takes it along.
				bool EndsChipCheck = KycChipReadoutRules.DropsChipCheck(KycServerStates.Of(Identity.State));
				if (EndsChipCheck)
					ClearChipCheck(Reference);

				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);
				CopySubmissionState(Reference, CallerReference);
				if (EndsChipCheck && !ReferenceEquals(Reference, CallerReference))
					ClearChipCheck(CallerReference);
			}

			if (StateTransition)
				KycService.TryLogTerminalIdentityTelemetry(Reference, Identity.State, AllowApproval);

			return RanOutOfTime;
		}

		/// <inheritdoc/>
		public Task<bool> EndRemovedPreviewAsync(KycReference Reference, string PreviewIdentityId)
		{
			if (Reference is null || string.IsNullOrWhiteSpace(PreviewIdentityId) || !Reference.IsPreviewIdentity(PreviewIdentityId))
				return Task.FromResult(false);

			// The same as the server's update that the preview is obsoleted, which comes just before it removes the preview.
			LegalIdentity Removed = new()
			{
				Id = PreviewIdentityId.Trim(),
				State = IdentityState.Obsoleted
			};

			return this.UpdateSubmissionStateAsync(Reference, Removed);
		}

		/// <inheritdoc/>
		public async Task AddAbandonedApplicationIdentityIdAsync(string IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return;

			await abandonedApplicationIdentityIdsLock.WaitAsync().ConfigureAwait(false);
			try
			{
				List<string> IdentityIds = await LoadAbandonedApplicationIdentityIdsAsync().ConfigureAwait(false);
				if (IdentityIds.Contains(IdentityId.Trim(), StringComparer.OrdinalIgnoreCase))
					return;

				IdentityIds.Add(IdentityId.Trim());
				await SaveAbandonedApplicationIdentityIdsAsync(IdentityIds).ConfigureAwait(false);
			}
			finally
			{
				abandonedApplicationIdentityIdsLock.Release();
			}
		}

		/// <inheritdoc/>
		public async Task<IReadOnlyList<string>> GetAbandonedApplicationIdentityIdsAsync()
		{
			await abandonedApplicationIdentityIdsLock.WaitAsync().ConfigureAwait(false);
			try
			{
				return await LoadAbandonedApplicationIdentityIdsAsync().ConfigureAwait(false);
			}
			finally
			{
				abandonedApplicationIdentityIdsLock.Release();
			}
		}

		/// <inheritdoc/>
		public async Task RemoveAbandonedApplicationIdentityIdAsync(string IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return;

			await abandonedApplicationIdentityIdsLock.WaitAsync().ConfigureAwait(false);
			try
			{
				List<string> IdentityIds = await LoadAbandonedApplicationIdentityIdsAsync().ConfigureAwait(false);
				string CleanIdentityId = KycPreviewPromotionService.StripIdentityDomain(IdentityId);
				if (IdentityIds.RemoveAll(Id => string.Equals(KycPreviewPromotionService.StripIdentityDomain(Id), CleanIdentityId, StringComparison.OrdinalIgnoreCase)) > 0)
					await SaveAbandonedApplicationIdentityIdsAsync(IdentityIds).ConfigureAwait(false);
			}
			finally
			{
				abandonedApplicationIdentityIdsLock.Release();
			}
		}

		private static async Task<List<string>> LoadAbandonedApplicationIdentityIdsAsync()
		{
			string Stored = await RuntimeSettings.GetAsync(Constants.Settings.AbandonedApplicationIdentityIds, string.Empty).ConfigureAwait(false);
			return Stored
				.Split(abandonedApplicationIdentityIdSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
				.ToList();
		}

		private static async Task SaveAbandonedApplicationIdentityIdsAsync(IEnumerable<string> IdentityIds)
		{
			await RuntimeSettings.SetAsync(Constants.Settings.AbandonedApplicationIdentityIds,
				string.Join(abandonedApplicationIdentityIdSeparator, IdentityIds)).ConfigureAwait(false);
		}

		/// <summary>
		/// Clears stored submission information from the reference.
		/// </summary>
		/// <remarks>
		/// A page may hold an older copy of the reference than the saved one, so the submission is cleared on the saved copy,
		/// and the caller's copy follows it. Saving the caller's copy could otherwise write old data back.
		/// </remarks>
		public Task ClearSubmissionAsync(KycReference Reference)
		{
			return this.ClearSubmissionAsync(Reference, false);
		}

		/// <inheritdoc/>
		public KycUserWithdrawals UserWithdrawals { get; }

		/// <inheritdoc/>
		public KycReviewRequestStore ReviewRequests { get; } = new KycReviewRequestStore();

		/// <inheritdoc/>
		public async Task<IReadOnlyList<string>> GetWithdrawnApplicationIdsAsync()
		{
			await withdrawnApplicationIdsLock.WaitAsync().ConfigureAwait(false);
			try
			{
				return await LoadWithdrawnApplicationIdsAsync().ConfigureAwait(false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return Array.Empty<string>();
			}
			finally
			{
				withdrawnApplicationIdsLock.Release();
			}
		}

		/// <summary>
		/// Remembers an application the user withdrew on this phone, so the list of the user's applications can say so. The
		/// latest ones are kept.
		/// </summary>
		/// <param name="IdentityId">The application's identifier.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private static async Task RememberWithdrawnApplicationAsync(string IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return;

			await withdrawnApplicationIdsLock.WaitAsync().ConfigureAwait(false);
			try
			{
				List<string> IdentityIds = await LoadWithdrawnApplicationIdsAsync().ConfigureAwait(false);
				IdentityIds.RemoveAll(Id => string.Equals(Id, IdentityId.Trim(), StringComparison.OrdinalIgnoreCase));
				IdentityIds.Add(IdentityId.Trim());

				if (IdentityIds.Count > maxWithdrawnApplicationIds)
					IdentityIds.RemoveRange(0, IdentityIds.Count - maxWithdrawnApplicationIds);

				await RuntimeSettings.SetAsync(withdrawnApplicationIdsKey,
					string.Join(abandonedApplicationIdentityIdSeparator, IdentityIds)).ConfigureAwait(false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				withdrawnApplicationIdsLock.Release();
			}
		}

		/// <summary>
		/// Reads the applications the user withdrew on this phone.
		/// </summary>
		/// <returns>Their identifiers, oldest first.</returns>
		private static async Task<List<string>> LoadWithdrawnApplicationIdsAsync()
		{
			string Stored = await RuntimeSettings.GetAsync(withdrawnApplicationIdsKey, string.Empty).ConfigureAwait(false);
			return Stored
				.Split(abandonedApplicationIdentityIdSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
				.ToList();
		}

		/// <inheritdoc/>
		public async Task ClearSubmissionAsync(KycReference Reference, bool KeepScannedDocument)
		{
			if (Reference is null)
				return;

			KycReference CallerReference = Reference;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				KycReference? PersistedReference = await LoadSubmissionReferenceAsync(CallerReference).ConfigureAwait(false);
				if (PersistedReference is null)
					return;
				Reference = PersistedReference;

				Reference.CreatedIdentityId = null;
				Reference.CreatedIdentityState = null;
				Reference.ReservedPreviewIdentityId = null;
				Reference.PreviewIdentityId = null;
				Reference.PreviewIdentityState = null;
				Reference.FinalIdentityId = null;
				Reference.FinalIdentityState = null;
				Reference.IdentityStage = KycIdentityApplicationStage.None;
				Reference.AdoptedIdentityId = null;
				if (KeepScannedDocument)
					ClearChipCheck(Reference);
				else
					ClearEvidence(Reference);
				Reference.SubmittedKycTemplateId = null;
				Reference.SubmittedVerificationMethod = null;
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);

				if (!ReferenceEquals(Reference, CallerReference))
				{
					CopySubmissionAndEvidence(Reference, CallerReference);
					CallerReference.ReservedFieldIds = null;
				}
			}
		}

		/// <inheritdoc/>
		public async Task ClearChipCheckAsync(KycReference Reference)
		{
			if (Reference is null)
				return;

			KycReference CallerReference = Reference;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				KycReference? PersistedReference = await LoadSubmissionReferenceAsync(CallerReference).ConfigureAwait(false);
				if (PersistedReference is null)
					return;
				Reference = PersistedReference;

				if (HasChipCheck(Reference))
				{
					ClearChipCheck(Reference);
					Reference.Version++;
					Reference.UpdatedUtc = DateTime.UtcNow;
					await SaveReferenceAsync(Reference);
				}

				if (!ReferenceEquals(Reference, CallerReference))
				{
					ClearChipCheck(CallerReference);
					CallerReference.Version = Reference.Version;
					CallerReference.UpdatedUtc = Reference.UpdatedUtc;
				}
			}
		}

		/// <inheritdoc/>
		public async Task<KycReference?> FindReferenceForIdentityAsync(LegalIdentity Identity)
		{
			if (Identity is null || string.IsNullOrWhiteSpace(Identity.Id))
				return null;

			KycReference? ById = await this.FindReferenceByIdentityIdAsync(Identity.Id).ConfigureAwait(false);
			if (ById is not null)
				return ById;

			try
			{
				// A final application made from a preview may not be recorded yet, so its link to the preview finds the
				// application that sent the preview.
				IEnumerable<KycReference> References = await Database.Find<KycReference>().ConfigureAwait(false);
				return References
					.Where(Reference => Reference.MatchesFinalIdentity(Identity))
					.OrderByDescending(Reference => Reference.UpdatedUtc)
					.FirstOrDefault();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				return null;
			}
		}

		/// <inheritdoc/>
		public async Task AdoptApplicationAsync(KycReference Reference, LegalIdentity Identity)
		{
			if (Reference is null || Identity is null || string.IsNullOrWhiteSpace(Identity.Id))
				return;

			KycReference CallerReference = Reference;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				KycReference? PersistedReference = await LoadSubmissionReferenceAsync(CallerReference).ConfigureAwait(false);
				if (PersistedReference is null)
					return;
				Reference = PersistedReference;

				Reference.ReservedPreviewIdentityId = null;
				Reference.ReservedFieldIds = null;
				Reference.PreviewIdentityId = null;
				Reference.PreviewIdentityState = null;
				Reference.CreatedIdentityId = Identity.Id;
				Reference.CreatedIdentityState = Identity.State;
				Reference.FinalIdentityId = Identity.Id;
				Reference.FinalIdentityState = Identity.State;
				Reference.IdentityStage = Identity.State == IdentityState.Approved
					? KycIdentityApplicationStage.Completed
					: KycIdentityApplicationStage.FinalPendingApproval;
				Reference.AdoptedIdentityId = Identity.Id;
				Reference.ApplicationReview = null;
				Reference.ReviewedFieldFingerprints = null;
				Reference.ReviewedIdentityId = null;
				ClearEvidence(Reference);
				Reference.SubmittedKycTemplateId = null;
				Reference.SubmittedVerificationMethod = null;
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);

				if (!ReferenceEquals(Reference, CallerReference))
				{
					CopySubmissionAndEvidence(Reference, CallerReference);
					CallerReference.ReservedFieldIds = null;
				}
			}
		}

		/// <summary>
		/// Clears the scanned document and its chip check from a reference.
		/// </summary>
		/// <param name="Reference">The reference.</param>
		private static void ClearEvidence(KycReference Reference)
		{
			Reference.TravelDocumentMrz = null;
			Reference.TravelDocumentMrzUpdatedUtc = null;
			Reference.ScannedFieldIds = null;
			Reference.TravelDocumentChipSkipped = false;
			ClearChipCheck(Reference);
		}

		/// <summary>
		/// Clears the chip check from a reference. A chip check is read with a key made from the application it was made for,
		/// so it can never go with another application.
		/// </summary>
		/// <param name="Reference">The reference.</param>
		private static void ClearChipCheck(KycReference Reference)
		{
			Reference.NfcReadoutXml = null;
			Reference.NfcReadoutUpdatedUtc = null;
			Reference.NfcReadoutSeedId = null;
			Reference.NfcVerifiedFieldIds = null;
			Reference.ReservedFieldIds = null;
			Reference.ReservedFieldFingerprints = null;
		}

		/// <summary>
		/// Gets if a reference holds a chip check, or anything kept with one.
		/// </summary>
		/// <param name="Reference">The reference.</param>
		/// <returns>If there is something to clear.</returns>
		private static bool HasChipCheck(KycReference Reference)
		{
			return !string.IsNullOrWhiteSpace(Reference.NfcReadoutXml) ||
				Reference.NfcReadoutUpdatedUtc is not null ||
				Reference.NfcReadoutSeedId is not null ||
				Reference.NfcVerifiedFieldIds is not null ||
				Reference.ReservedFieldIds is not null ||
				Reference.ReservedFieldFingerprints is not null;
		}

		/// <summary>
		/// Lets a caller's copy of a reference follow the saved copy's submission, its scanned document and its chip check.
		/// </summary>
		/// <param name="Source">The saved copy.</param>
		/// <param name="Target">The caller's copy.</param>
		private static void CopySubmissionAndEvidence(KycReference Source, KycReference Target)
		{
			CopySubmissionState(Source, Target);
			Target.TravelDocumentMrz = Source.TravelDocumentMrz;
			Target.TravelDocumentMrzUpdatedUtc = Source.TravelDocumentMrzUpdatedUtc;
			Target.ScannedFieldIds = Source.ScannedFieldIds;
			Target.TravelDocumentChipSkipped = Source.TravelDocumentChipSkipped;
			Target.NfcReadoutXml = Source.NfcReadoutXml;
			Target.NfcReadoutUpdatedUtc = Source.NfcReadoutUpdatedUtc;
			Target.NfcReadoutSeedId = Source.NfcReadoutSeedId;
			Target.NfcVerifiedFieldIds = Source.NfcVerifiedFieldIds;
			Target.ReservedFieldFingerprints = Source.ReservedFieldFingerprints;
			Target.SubmittedKycTemplateId = Source.SubmittedKycTemplateId;
			Target.SubmittedVerificationMethod = Source.SubmittedVerificationMethod;
		}

		/// <summary>
		/// Records the latest application review from the provider.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Review">Review payload to persist.</param>
		public async Task ApplyApplicationReviewAsync(KycReference Reference, ApplicationReview Review)
		{
			if (Reference is null || Review is null)
				return;

			KycReference CallerReference = Reference;
			ApplicationReview Clone = CloneReview(Review)!;
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				KycReference? PersistedReference = await LoadSubmissionReferenceAsync(CallerReference).ConfigureAwait(false);
				if (PersistedReference is null)
					return;
				Reference = PersistedReference;

				// A review names the application it is for, so it is never stored with another one.
				if (!string.IsNullOrWhiteSpace(Clone.ApplicationId) && !Reference.MatchesIdentityId(Clone.ApplicationId))
				{
					ServiceRef.LogService.LogWarning("A review for another application is not stored.",
						new KeyValuePair<string, object?>("ReviewApplicationId", Clone.ApplicationId),
						new KeyValuePair<string, object?>("ActiveApplicationId", Reference.GetActiveApplicationIdentityId()));
					return;
				}

				Reference.ApplicationReview = Clone;
				Reference.RejectionMessage = null;
				Reference.RejectionCode = null;
				Reference.InvalidClaims = null;
				Reference.InvalidPhotos = null;
				Reference.InvalidClaimDetails = null;
				Reference.InvalidPhotoDetails = null;
				TakeReviewedFingerprints(Reference, Clone);
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference).ConfigureAwait(false);
				CopySubmissionState(Reference, CallerReference);
			}

			this.RaiseApplicationReviewUpdated(Reference, Clone);
		}

		/// <inheritdoc/>
		public async Task<KycReviewRoute> ReceiveApplicationReviewAsync(ApplicationReview Review, string? SenderBareJid, bool FromLegalComponent)
		{
			ArgumentNullException.ThrowIfNull(Review);

			string? ApplicationId = string.IsNullOrWhiteSpace(Review.ApplicationId) ? null : Review.ApplicationId.Trim();
			KycReviewRequest? Service = null;
			KycReference? Reference = null;
			bool ServiceWasUsed = false;

			if (ApplicationId is not null)
			{
				Review.ApplicationId = ApplicationId;
				Service = await this.ReviewRequests.PendingServiceAsync(ApplicationId).ConfigureAwait(false);
				ServiceWasUsed = await this.ReviewRequests.ServiceWasUsedAsync(ApplicationId).ConfigureAwait(false);
				Reference = await this.FindReferenceByIdentityIdAsync(ApplicationId).ConfigureAwait(false);
			}

			KycReviewRoute Route = KycReviewRouting.Route(new KycReviewFacts
			{
				ApplicationId = ApplicationId,
				Code = Review.Code,
				FromLegalComponent = FromLegalComponent,
				FromWaitingService = Service is not null && KycReviewRequests.SameAddress(Service.ReviewerJid, SenderBareJid),
				HasReference = Reference is not null,
				HasStoredReview = Reference?.ApplicationReview is not null,
				ServiceWasUsed = ServiceWasUsed
			});

			switch (Route)
			{
				case KycReviewRoute.ServiceResult:
					// The service's own lists never replace the automatic result, and its failure never turns the application down.
					await this.ReviewRequests.FailServiceAsync(ApplicationId).ConfigureAwait(false);
					break;

				case KycReviewRoute.Held when ApplicationId is not null:
					// Held unless the application was recorded meanwhile, under the same lock the recording takes it with.
					ApplicationReview Clone = CloneReview(Review) ?? Review;
					if (!await this.heldReviews.HoldUnlessRecordedAsync(ApplicationId, Clone,
						async () => await this.FindReferenceByIdentityIdAsync(ApplicationId).ConfigureAwait(false) is not null,
						DateTime.UtcNow).ConfigureAwait(false))
					{
						KycReference? Recorded = await this.FindReferenceByIdentityIdAsync(ApplicationId).ConfigureAwait(false);
						if (Recorded is not null && Recorded.ApplicationReview is null)
						{
							await this.ApplyApplicationReviewAsync(Recorded, Review).ConfigureAwait(false);
							Route = KycReviewRoute.AutomaticResult;
						}
					}
					break;

				case KycReviewRoute.AutomaticResult when Reference is not null:
					await this.ApplyApplicationReviewAsync(Reference, Review).ConfigureAwait(false);
					break;

				default:
					ServiceRef.LogService.LogWarning("A review message is not stored.",
						new KeyValuePair<string, object?>("ApplicationId", ApplicationId ?? string.Empty),
						new KeyValuePair<string, object?>("Code", Review.Code),
						new KeyValuePair<string, object?>("Sender", SenderBareJid ?? string.Empty),
						new KeyValuePair<string, object?>("FromLegalComponent", FromLegalComponent));
					break;
			}

			return Route;
		}

		/// <summary>
		/// Applies the result of the automatic check that came before the app recorded the application as sent. Call it after
		/// the application is saved as sent. It never throws, so whatever the caller does next always runs.
		/// </summary>
		/// <param name="Reference">The application on the phone, now recorded as sent.</param>
		/// <param name="IdentityId">The identifier of the application sent.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ApplyHeldReviewAsync(KycReference Reference, string? IdentityId)
		{
			try
			{
				ApplicationReview? Review = await this.heldReviews.TakeAsync(IdentityId, DateTime.UtcNow).ConfigureAwait(false);
				if (Review is not null)
					await this.ApplyApplicationReviewAsync(Reference, Review).ConfigureAwait(false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ApplyHeldReview"));
			}
		}

		/// <summary>
		/// Gets the review to keep when the app records an application as sent: the review for that very application, from the
		/// caller's copy or else from the saved copy, where a fast automatic result may have been stored meanwhile.
		/// </summary>
		/// <param name="Reference">The caller's copy of the application on the phone.</param>
		/// <param name="IdentityId">The identifier of the application sent.</param>
		/// <returns>The review to keep, or null.</returns>
		private static async Task<ApplicationReview?> StoredReviewForAsync(KycReference Reference, string? IdentityId)
		{
			ApplicationReview? Review = ReviewKeptFor(Reference.ApplicationReview, IdentityId);
			if (Review is not null || string.IsNullOrEmpty(Reference.ObjectId))
				return Review;

			try
			{
				KycReference? Saved = await Database.TryLoadObject<KycReference>(Reference.ObjectId).ConfigureAwait(false);
				return ReviewKeptFor(Saved?.ApplicationReview, IdentityId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Gets the review to keep when the app records an application as sent: only a review for that very application,
		/// since the automatic check can answer before the app has recorded the sending, and its result must not be lost.
		/// </summary>
		/// <param name="Review">The review stored, if any.</param>
		/// <param name="IdentityId">The identifier of the application sent.</param>
		/// <returns>The review to keep, or null.</returns>
		private static ApplicationReview? ReviewKeptFor(ApplicationReview? Review, string? IdentityId)
		{
			return Review is not null &&
				!string.IsNullOrWhiteSpace(Review.ApplicationId) &&
				!string.IsNullOrWhiteSpace(IdentityId) &&
				string.Equals(Review.ApplicationId.Trim(), IdentityId.Trim(), StringComparison.OrdinalIgnoreCase)
				? Review
				: null;
		}

		/// <summary>
		/// Keeps fingerprints of the values the provider reviewed, the first time it asks for changes to an application, so
		/// the pages can tell which details the user has changed since.
		/// </summary>
		/// <remarks>
		/// Later reviews of the same application keep the first fingerprints, since the user may have changed details in the
		/// meantime. An application sent again gets new ones with its first review.
		/// </remarks>
		/// <param name="Reference">The saved reference, holding the values that were sent.</param>
		/// <param name="Review">The review.</param>
		private static void TakeReviewedFingerprints(KycReference Reference, ApplicationReview Review)
		{
			if (!IdCardStateMapper.AsksForChanges(Review))
				return;

			string? ApplicationId = Reference.GetActiveApplicationIdentityId();
			if (Reference.ReviewedFieldFingerprints is not null &&
				string.Equals(Reference.ReviewedIdentityId, ApplicationId, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}

			IEnumerable<KeyValuePair<string, string?>> Values = (Reference.Fields ?? Array.Empty<KycFieldValue>())
				.Where(Field => Field is not null && !string.IsNullOrWhiteSpace(Field.FieldId))
				.Select(Field => new KeyValuePair<string, string?>(Field.FieldId, Field.Value));

			Reference.ReviewedFieldFingerprints = KycReviewFingerprints.Take(Values);
			Reference.ReviewedIdentityId = ApplicationId;
		}

		/// <summary>
		/// Resets a reference for a new application session, optionally seeding field values.
		/// </summary>
		public async Task PrepareReferenceForNewApplicationAsync(KycReference Reference, string? Language, IReadOnlyList<KycFieldValue>? SeedFields)
		{
			if (Reference is null)
				return;

			KycFieldValue[] ReusableSeedFields = await this.FilterReusableSeedFieldsAsync(Reference, Language, SeedFields).ConfigureAwait(false);
			AsyncLock Lock = this.GetLockFor(Reference);
			await using (await Lock.LockAsync().ConfigureAwait(false))
			{
				Reference.LastVisitedMode = "Form";
				Reference.LastVisitedPageId = null;
				Reference.ApplicationReview = null;
				Reference.RejectionMessage = null;
				Reference.RejectionCode = null;
				Reference.InvalidClaims = null;
				Reference.InvalidPhotos = null;
				Reference.InvalidClaimDetails = null;
				Reference.InvalidPhotoDetails = null;
				Reference.ReviewedFieldFingerprints = null;
				Reference.ReviewedIdentityId = null;
				Reference.AdoptedIdentityId = null;
				Reference.CreatedIdentityId = null;
				Reference.CreatedIdentityState = null;
				Reference.ReservedPreviewIdentityId = null;
				Reference.PreviewIdentityId = null;
				Reference.PreviewIdentityState = null;
				Reference.FinalIdentityId = null;
				Reference.FinalIdentityState = null;
				Reference.IdentityStage = KycIdentityApplicationStage.None;
				Reference.TravelDocumentMrz = null;
				Reference.TravelDocumentMrzUpdatedUtc = null;
				Reference.ScannedFieldIds = null;
				Reference.TravelDocumentChipSkipped = false;
				Reference.NfcReadoutXml = null;
				Reference.NfcReadoutUpdatedUtc = null;
				Reference.NfcReadoutSeedId = null;
				Reference.NfcVerifiedFieldIds = null;
				Reference.ReservedFieldFingerprints = null;
				Reference.SubmittedKycTemplateId = null;
				Reference.SubmittedVerificationMethod = null;
				if (ReusableSeedFields.Length > 0)
					Reference.Fields = ReusableSeedFields;
				else
					Reference.Fields = null;
				Reference.Version++;
				Reference.UpdatedUtc = DateTime.UtcNow;
				await SaveReferenceAsync(Reference);
			}

			if (ReusableSeedFields.Length > 0 && !string.IsNullOrWhiteSpace(Language))
			{
				try
				{
					await Reference.ApplyFieldsToProcessAsync(Language);
				}
				catch (Exception Exception)
				{
					ServiceRef.LogService.LogException(Exception, this.GetClassAndMethod(MethodBase.GetCurrentMethod()));
				}
			}
		}

		private async Task<KycFieldValue[]> FilterReusableSeedFieldsAsync(
			KycReference Reference,
			string? Language,
			IReadOnlyList<KycFieldValue>? SeedFields)
		{
			if (SeedFields is null || SeedFields.Count == 0)
				return Array.Empty<KycFieldValue>();

			KycProcess? Process = await Reference.GetProcess(Language).ConfigureAwait(false);
			if (Process is null)
				return Array.Empty<KycFieldValue>();

			HashSet<string> ReusableFieldIds = Process.Pages
				.SelectMany(Page => Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields)))
				.Where(Field => Field.FieldType != FieldType.Image && Field.FieldType != FieldType.File)
				.Select(Field => Field.Id)
				.Where(FieldId => !string.IsNullOrWhiteSpace(FieldId))
				.ToHashSet(StringComparer.Ordinal);

			return SeedFields
				.Where(Field => Field is not null && ReusableFieldIds.Contains(Field.FieldId))
				.Select(Field => new KycFieldValue(Field.FieldId, Field.Value))
				.ToArray();
		}

		/// <summary>
		/// Creates an immutable snapshot of current process state and updates the mutable reference for in-process readers.
		/// </summary>
		private static KycReferenceSnapshot CreateSnapshot(KycReference Reference, KycProcess Process, KycNavigationSnapshot Navigation, double Progress, string? CurrentPageId)
		{
			Reference.Version++;
			KycFieldValue[] Fields = KycReference.CreatePersistentFields(Process);
			string? LastVisitedPageId = ResolveLastVisitedPageId(Reference, Process, Navigation, CurrentPageId);
			string Mode = ResolveMode(Navigation);
			DateTime Now = DateTime.UtcNow;
			Reference.UpdatedUtc = Now;
			Reference.Fields = Fields;
			Reference.Progress = Progress;
			Reference.LastVisitedPageId = LastVisitedPageId;
			Reference.LastVisitedMode = Mode;

			ApplicationReview? SnapshotReview = CloneReview(Reference.ApplicationReview);
			KycReferenceSnapshot Snapshot = new KycReferenceSnapshot(
				Reference.ObjectId,
				Reference.Version,
				Fields,
				Reference.CreatedIdentityId,
				Reference.CreatedIdentityState,
				Reference.ReservedPreviewIdentityId,
				Reference.PreviewIdentityId,
				Reference.PreviewIdentityState,
				Reference.FinalIdentityId,
				Reference.FinalIdentityState,
				Reference.IdentityStage,
				Progress,
				LastVisitedPageId,
				Mode,
				SnapshotReview,
				Reference.CreatedUtc,
				Now);

			try
			{
				ServiceRef.LogService.LogDebug("KycSnapshotCreated",
					new KeyValuePair<string, object?>("ReferenceId", Reference.ObjectId ?? string.Empty),
					new KeyValuePair<string, object?>("Version", Snapshot.Version),
					new KeyValuePair<string, object?>("FieldCount", Fields.Length));
			}
			catch { }

			return Snapshot;
		}

		private AsyncLock GetLockFor(KycReference Reference)
		{
			string Key = Reference.ObjectId ?? string.Empty;
			return this.referenceLocks.GetOrAdd(Key, _ => new AsyncLock());
		}

		// Call while holding the reference lock so approval and review writes use the latest saved state.
		private static async Task<KycReference?> LoadSubmissionReferenceAsync(KycReference Reference)
		{
			KycReference? PersistedReference = string.IsNullOrEmpty(Reference.ObjectId)
				? Reference
				: await Database.TryLoadObject<KycReference>(Reference.ObjectId).ConfigureAwait(false);
			if (PersistedReference is not null)
				CopySubmissionState(PersistedReference, Reference);
			return PersistedReference;
		}

		private static void CopySubmissionState(KycReference Source, KycReference Target)
		{
			Target.CreatedIdentityId = Source.CreatedIdentityId;
			Target.CreatedIdentityState = Source.CreatedIdentityState;
			Target.ReservedPreviewIdentityId = Source.ReservedPreviewIdentityId;
			Target.PreviewIdentityId = Source.PreviewIdentityId;
			Target.PreviewIdentityState = Source.PreviewIdentityState;
			Target.FinalIdentityId = Source.FinalIdentityId;
			Target.FinalIdentityState = Source.FinalIdentityState;
			Target.IdentityStage = Source.IdentityStage;
			Target.ApplicationReview = CloneReview(Source.ApplicationReview);
			Target.RejectionMessage = Source.RejectionMessage;
			Target.RejectionCode = Source.RejectionCode;
			Target.InvalidClaims = Source.InvalidClaims;
			Target.InvalidPhotos = Source.InvalidPhotos;
			Target.InvalidClaimDetails = Source.InvalidClaimDetails;
			Target.InvalidPhotoDetails = Source.InvalidPhotoDetails;
			Target.ReviewedFieldFingerprints = Source.ReviewedFieldFingerprints;
			Target.ReviewedIdentityId = Source.ReviewedIdentityId;
			Target.AdoptedIdentityId = Source.AdoptedIdentityId;
			Target.Version = Source.Version;
			Target.UpdatedUtc = Source.UpdatedUtc;
		}

		private static void SetSubmittedTelemetry(KycReference Reference, bool UsedNfc)
		{
			Reference.SubmittedKycTemplateId = KycService.NormalizeTelemetryValue(Reference.KycTemplateId);
			Reference.SubmittedVerificationMethod = UsedNfc ? NfcVerificationMethod : photoVerificationMethod;
		}

		private static void TryLogTerminalIdentityTelemetry(
			KycReference Reference,
			IdentityState State,
			bool AllowApproval)
		{
			if (State == IdentityState.Approved && AllowApproval)
				KycService.TryLogIdentityTelemetry(Constants.LogEventIds.IdApprovedTelemetry, Reference);
			else if (State == IdentityState.Rejected)
				KycService.TryLogIdentityTelemetry(Constants.LogEventIds.IdRejectedTelemetry, Reference);
		}

		private static void TryLogIdentityTelemetry(string EventId, KycReference Reference)
		{
			try
			{
				ServiceRef.LogService.LogTelemetryEvent(
					EventId,
					EventId,
					new KeyValuePair<string, object?>("KycTemplateId", KycService.NormalizeTelemetryValue(Reference.SubmittedKycTemplateId)),
					new KeyValuePair<string, object?>("VerificationMethod", KycService.NormalizeTelemetryValue(Reference.SubmittedVerificationMethod)));
			}
			catch
			{
			}
		}

		private static string NormalizeTelemetryValue(string? Value)
		{
			string Normalized = Value?.Trim() ?? string.Empty;
			return string.IsNullOrWhiteSpace(Normalized) ? unknownTelemetryValue : Normalized;
		}

		private static string ResolveMode(KycNavigationSnapshot Navigation)
		{
			if (Navigation.State == KycFlowState.Summary || Navigation.State == KycFlowState.PendingSummary || Navigation.State == KycFlowState.RejectedSummary)
				return "Summary";
			return "Form";
		}

		private static string? ResolveLastVisitedPageId(KycReference Reference, KycProcess Process, KycNavigationSnapshot Navigation, string? CurrentPageId)
		{
			if (!string.IsNullOrWhiteSpace(CurrentPageId))
				return CurrentPageId;
			if (Navigation.CurrentPageIndex >= 0 && Navigation.CurrentPageIndex < Process.Pages.Count)
				return Process.Pages[Navigation.CurrentPageIndex].Id;
			return Reference.LastVisitedPageId;
		}

		/// <summary>
		/// Persists a snapshot if not stale, updating the mutable reference. Logs timing and hash metrics.
		/// </summary>
		private async Task SaveSnapshotAsync(KycReference Reference, KycReferenceSnapshot Snapshot, bool IsImmediate)
		{
			Stopwatch Sw = Stopwatch.StartNew();
			AsyncLock Lock = this.GetLockFor(Reference);
			try
			{
				await using (await Lock.LockAsync().ConfigureAwait(false))
				{
					ServiceRef.LogService.LogDebug("KycSnapshotPersistAttempt",
						new KeyValuePair<string, object?>("ReferenceId", Reference.ObjectId ?? string.Empty),
						new KeyValuePair<string, object?>("Version", Snapshot.Version),
						new KeyValuePair<string, object?>("IsImmediate", IsImmediate));

					KycReference? PersistedReference = string.IsNullOrEmpty(Reference.ObjectId)
						? Reference
						: await Database.TryLoadObject<KycReference>(Reference.ObjectId).ConfigureAwait(false);
					if (PersistedReference is null)
						return;

					int CurrentVersion = Math.Max(Reference.Version, PersistedReference.Version);
					if (Snapshot.Version < CurrentVersion)
					{
						Interlocked.Increment(ref this.snapshotsSkipped);
						ServiceRef.LogService.LogDebug("KycSnapshotStaleSkipped",
							new KeyValuePair<string, object?>("ReferenceId", Reference.ObjectId ?? string.Empty),
							new KeyValuePair<string, object?>("SnapshotVersion", Snapshot.Version),
							new KeyValuePair<string, object?>("CurrentVersion", CurrentVersion));
						return;
					}

					// Form snapshots must preserve identity and review updates saved by the service.
					PersistedReference.Fields = Snapshot.Fields;
					PersistedReference.Progress = Snapshot.Progress;
					PersistedReference.LastVisitedPageId = Snapshot.LastVisitedPageId;
					PersistedReference.LastVisitedMode = Snapshot.LastVisitedMode;
					PersistedReference.Version = Snapshot.Version;
					PersistedReference.UpdatedUtc = Snapshot.UpdatedUtc;
					await SaveReferenceAsync(PersistedReference).ConfigureAwait(false);

					Interlocked.Increment(ref this.snapshotsPersisted);
					string Hash = ComputeFieldsHash(Snapshot.Fields);
					ServiceRef.LogService.LogInformational("KycSnapshotPersisted",
						new KeyValuePair<string, object?>("ReferenceId", Reference.ObjectId ?? string.Empty),
						new KeyValuePair<string, object?>("Version", Snapshot.Version),
						new KeyValuePair<string, object?>("FieldCount", Snapshot.Fields?.Length ?? 0),
						new KeyValuePair<string, object?>("DurationMs", Sw.ElapsedMilliseconds),
						new KeyValuePair<string, object?>("Hash", Hash));
				}
			}
			finally
			{
				Sw.Stop();
			}
		}

		private static string ComputeFieldsHash(KycFieldValue[]? Fields)
		{
			if (Fields is null || Fields.Length == 0)
				return "0";
			try
			{
				using SHA256 Sha = SHA256.Create();
				foreach (KycFieldValue F in Fields.OrderBy(f => f.FieldId, StringComparer.Ordinal))
				{
					string Line = F.FieldId + "=" + (F.Value ?? string.Empty) + "\n";
					byte[] Bytes = Encoding.UTF8.GetBytes(Line);
					Sha.TransformBlock(Bytes, 0, Bytes.Length, null, 0);
				}
				Sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
				return Convert.ToHexString(Sha.Hash);
			}
			catch
			{
				return "ERR";
			}
		}

		private static ApplicationReview? CloneReview(ApplicationReview? Source)
		{
			if (Source is null)
				return null;

			ApplicationReview Clone = new ApplicationReview
			{
				Message = Source.Message,
				Code = Source.Code,
				ReceivedUtc = Source.ReceivedUtc,
				InvalidClaims = Source.InvalidClaims?.ToArray() ?? Array.Empty<string>(),
				InvalidPhotos = Source.InvalidPhotos?.ToArray() ?? Array.Empty<string>(),
				UnvalidatedClaims = Source.UnvalidatedClaims?.ToArray() ?? Array.Empty<string>(),
				UnvalidatedPhotos = Source.UnvalidatedPhotos?.ToArray() ?? Array.Empty<string>(),
				ApplicationId = Source.ApplicationId,
				ValidatedClaims = Source.ValidatedClaims?.ToArray() ?? Array.Empty<string>(),
				ValidatedPhotos = Source.ValidatedPhotos?.ToArray() ?? Array.Empty<string>(),
				Errors = Source.Errors?
					.Where(Error => Error is not null)
					.Select(Error => new ApplicationReviewError(Error.Type, Error.Message, Error.Code, Error.Service, Error.Language))
					.ToArray() ?? Array.Empty<ApplicationReviewError>()
			};

			Clone.InvalidClaimDetails = Source.InvalidClaimDetails?
				.Select(d =>
				{
					ApplicationReviewClaimDetail Detail = new ApplicationReviewClaimDetail(d.Claim, d.Reason, d.ReasonLanguage, d.ReasonCode, d.Service)
					{
						DisplayName = d.DisplayName
					};
					return Detail;
				})
				.ToArray() ?? Array.Empty<ApplicationReviewClaimDetail>();

			Clone.InvalidPhotoDetails = Source.InvalidPhotoDetails?
				.Select(d => new ApplicationReviewPhotoDetail(d.FileName, d.DisplayName, d.Reason, d.ReasonLanguage, d.ReasonCode, d.Service))
				.ToArray() ?? Array.Empty<ApplicationReviewPhotoDetail>();

			return Clone;
		}

		private void RaiseApplicationReviewUpdated(KycReference Reference, ApplicationReview? Review)
		{
			if (Reference is null)
				return;

			try
			{
				ApplicationReviewEventArgs Args = new ApplicationReviewEventArgs(Reference, Review);
				this.ApplicationReviewUpdated?.Invoke(this, Args);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private static async Task SaveReferenceAsync(KycReference Reference)
		{
			try
			{
				if (string.IsNullOrEmpty(Reference.ObjectId))
				{
					await ServiceRef.StorageService.Insert(Reference);
				}
				else
				{
					await ServiceRef.StorageService.Update(Reference);
				}
			}
			catch (KeyNotFoundException)
			{
				await ServiceRef.StorageService.Insert(Reference);
			}
		}

		private async Task<List<Property>> BuildPropertiesFromFieldAsync(KycProcess Process, ObservableKycField Field, CancellationToken Ct)
		{
			List<Property> Result = new();
			if (Field.Mappings.Count == 0)
				return Result;
			if (Field.Condition is not null && !Field.Condition.Evaluate(Process.Values))
				return Result;
			string BaseValue = Field.StringValue?.Trim() ?? string.Empty;
			if (string.IsNullOrEmpty(BaseValue))
				return Result;
			foreach (KycMapping Map in Field.Mappings)
			{
				if (string.IsNullOrEmpty(Map.Key))
					continue;
				string Current = BaseValue;
				foreach (string Name in Map.TransformNames)
				{
					if (string.IsNullOrWhiteSpace(Name))
						continue;
					if (NeuroAccessMaui.Services.Kyc.Transforms.KycTransformRegistry.TryGet(Name, out NeuroAccessMaui.Services.Kyc.Transforms.IKycTransform Transform))
					{
						try { Current = await Transform.ApplyAsync(Field, Process, Current, Ct); }
						catch (Exception Ex2) { ServiceRef.LogService.LogException(Ex2); }
					}
					if (string.IsNullOrEmpty(Current))
						break;
				}
				if (!string.IsNullOrEmpty(Current))
					Result.Add(new Property(Map.Key, Current));
			}
			return Result;
		}

		private static void AddApplicationRequiredProperties(KycProcess Process, List<Property> Properties)
		{
			string Jid = ServiceRef.TagProfile.LegalIdentity?.Properties.FirstOrDefault(Property => Property.Name == Constants.XmppProperties.Jid)?.Value ??
				ServiceRef.XmppService.BareJid ??
				string.Empty;
			string Phone = ServiceRef.TagProfile.LegalIdentity?.Properties.FirstOrDefault(Property => Property.Name == Constants.XmppProperties.Phone)?.Value ??
				ServiceRef.TagProfile.PhoneNumber ??
				string.Empty;
			string Email = ServiceRef.TagProfile.LegalIdentity?.Properties.FirstOrDefault(Property => Property.Name == Constants.XmppProperties.EMail)?.Value ??
				ServiceRef.TagProfile.EMail ??
				string.Empty;

			Properties.Add(new Property(Constants.XmppProperties.DeviceId, ServiceRef.PlatformSpecific.GetDeviceId()));
			if (!Process.HasMapping(Constants.XmppProperties.Jid))
				Properties.Add(new Property(Constants.XmppProperties.Jid, Jid));
			if (!Process.HasMapping(Constants.XmppProperties.Phone))
				Properties.Add(new Property(Constants.XmppProperties.Phone, Phone));
			if (!Process.HasMapping(Constants.XmppProperties.EMail))
				Properties.Add(new Property(Constants.XmppProperties.EMail, Email));
			if (!Process.HasMapping(Constants.XmppProperties.Country) && !string.IsNullOrEmpty(ServiceRef.TagProfile.SelectedCountry))
				Properties.Add(new Property(Constants.XmppProperties.Country, ServiceRef.TagProfile.SelectedCountry));
		}

		private bool CheckAndHandleFile(KycProcess Process, ObservableKycField Field, List<LegalIdentityAttachment> List)
		{
			if (Field.Condition is not null && (Field.Mappings.Count == 0 || !Field.Condition.Evaluate(Process.Values)))
				return false;
			if (!string.IsNullOrEmpty(Field.StringValue) && Field is ObservableImageField ImageField)
			{
				byte[]? Data = ImageField.StringValue is null
					? null
					: ImageField.PreserveOriginalCapture
						? this.OriginalAsJpeg(Convert.FromBase64String(ImageField.StringValue), ImageField)
						: this.CompressImage(this.Base64ToStream(ImageField.StringValue));
				if (Data is not null)
					List.Add(new LegalIdentityAttachment(ImageField.Mappings.First().Key + ".jpg", Constants.MimeTypes.Jpeg, Data));
				return true;
			}
			return false;
		}

		private MemoryStream Base64ToStream(string Base64)
		{
			byte[] Bytes = Convert.FromBase64String(Base64);
			return new MemoryStream(Bytes);
		}

		/// <summary>
		/// Gets the photo of a field that sends the original capture. The app's camera writes JPEG files, which are sent
		/// unchanged with their metadata. A photo in another format, such as one stored before the app took every identity
		/// photo with its own camera, is converted to a JPEG file at full size, since applications send only JPEG files.
		/// </summary>
		/// <param name="Original">The photo as stored in the field.</param>
		/// <param name="Field">The field, for the log.</param>
		/// <returns>The JPEG file to send, or <c>null</c> when the photo could not be converted.</returns>
		private byte[]? OriginalAsJpeg(byte[] Original, ObservableImageField Field)
		{
			if (KycPhotoRules.IsJpeg(Original))
				return Original;

			ServiceRef.LogService.LogWarning("KycPhotoConvertedToJpeg",
				new KeyValuePair<string, object?>("Field", Field.Id),
				new KeyValuePair<string, object?>("Bytes", Original.LongLength));

			using MemoryStream Input = new MemoryStream(Original);
			return this.CompressImage(Input, null, KycPhotoRules.ConversionJpegQuality);
		}

		private byte[]? CompressImage(Stream InputStream)
		{
			return this.CompressImage(InputStream, compressedMaxSide, compressedJpegQuality);
		}

		/// <summary>
		/// Decodes a photo, turns it upright, scales it down when it is larger than <paramref name="MaxSide"/>, and encodes it
		/// as a JPEG file.
		/// </summary>
		/// <param name="InputStream">The photo.</param>
		/// <param name="MaxSide">The longest side in pixels, or <c>null</c> to keep the full size.</param>
		/// <param name="Quality">The JPEG quality (0-100).</param>
		/// <returns>The JPEG file, or <c>null</c> when the photo could not be decoded.</returns>
		private byte[]? CompressImage(Stream InputStream, int? MaxSide, int Quality)
		{
			try
			{
				using SKManagedStream Ms = new(InputStream);
				using SKData ImgData = SKData.Create(Ms);
				using SKCodec Codec = SKCodec.Create(ImgData);
				SKBitmap Bmp = SKBitmap.Decode(ImgData);
				Bmp = this.HandleOrientation(Bmp, Codec.EncodedOrigin);
				bool Resize = false;
				int H = Bmp.Height; int W = Bmp.Width;
				if (MaxSide is int Max && W >= H && W > Max) { H = (int)(H * ((double)Max / W) + 0.5); W = Max; Resize = true; }
				else if (MaxSide is int Max2 && H > W && H > Max2) { W = (int)(W * ((double)Max2 / H) + 0.5); H = Max2; Resize = true; }
				if (Resize)
				{
					SKImageInfo Info = Bmp.Info;
					SKImageInfo Ni = new(W, H, Info.ColorType, Info.AlphaType, Info.ColorSpace);
					SKSamplingOptions Options = new(SKCubicResampler.Mitchell);   // cf. SKFilterQuality.High
					SKBitmap? Resized = Bmp.Resize(Ni, Options);
					if (Resized is not null) { Bmp.Dispose(); Bmp = Resized; }
				}
				byte[] Bytes2;
				using (SKData Encoded = Bmp.Encode(SKEncodedImageFormat.Jpeg, Quality)) Bytes2 = Encoded.ToArray();
				Bmp.Dispose();
				return Bytes2;
			}
			catch (Exception Ex) { ServiceRef.LogService.LogException(Ex); return null; }
		}

		private SKBitmap HandleOrientation(SKBitmap Bmp, SKEncodedOrigin O)
		{
			SKBitmap Rotated;
			switch (O)
			{
				case SKEncodedOrigin.BottomRight:
					Rotated = new SKBitmap(Bmp.Width, Bmp.Height);
					using (SKCanvas Canvas = new(Rotated)) { Canvas.RotateDegrees(180, Bmp.Width / 2, Bmp.Height / 2); Canvas.DrawBitmap(Bmp, 0, 0, SKSamplingOptions.Default); }
					break;
				case SKEncodedOrigin.RightTop:
					Rotated = new SKBitmap(Bmp.Height, Bmp.Width);
					using (SKCanvas Canvas = new(Rotated)) { Canvas.Translate(Rotated.Width, 0); Canvas.RotateDegrees(90); Canvas.DrawBitmap(Bmp, 0, 0, SKSamplingOptions.Default); }
					break;
				case SKEncodedOrigin.LeftBottom:
					Rotated = new SKBitmap(Bmp.Height, Bmp.Width);
					using (SKCanvas Canvas = new(Rotated)) { Canvas.Translate(0, Rotated.Height); Canvas.RotateDegrees(270); Canvas.DrawBitmap(Bmp, 0, 0, SKSamplingOptions.Default); }
					break;
				default: return Bmp;
			}
			return Rotated;
		}

		#endregion // Data Preparation

		/// <summary>
		/// Flushes any pending coalesced snapshots by forcing immediate persistence.
		/// </summary>
		public async Task FlushAsync(CancellationToken cancellationToken = default)
		{
			foreach (KeyValuePair<string, AutosaveEntry> Pair in this.pendingAutosave.ToArray())
			{
				if (cancellationToken.IsCancellationRequested)
					break;
				if (this.pendingAutosave.TryRemove(Pair.Key, out AutosaveEntry? Entry))
				{
					try { await this.SaveSnapshotAsync(Entry.Reference, Entry.Snapshot, true).ConfigureAwait(false); }
					catch (Exception Ex) { ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.FlushAutosave")); }
				}
			}
		}

		/// <summary>
		/// Performs an orderly shutdown of the service, stopping the worker and flushing snapshots.
		/// </summary>
		public async Task ShutdownAsync(CancellationToken cancellationToken = default)
		{
			try
			{
				this.autosaveCts.Cancel();
				this.autosaveChannel.Writer.TryComplete();
				await Task.WhenAny(this.autosaveWorkerTask, Task.Delay(TimeSpan.FromSeconds(2), cancellationToken)).ConfigureAwait(false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			await this.FlushAsync(cancellationToken).ConfigureAwait(false);
		}

		/// <summary>
		/// Releases resources used by the service.
		/// </summary>
		protected virtual void Dispose(bool disposing)
		{
			if (this.disposedValue)
				return;
			if (disposing)
			{
				try
				{
					this.autosaveCts.Cancel();
					this.autosaveChannel.Writer.TryComplete();
					try
					{
						this.autosaveWorkerTask.Wait(TimeSpan.FromSeconds(2));
					}
					catch (AggregateException ex)
					{
						if (ex.InnerExceptions.Any(e => e is not TaskCanceledException and not OperationCanceledException))
							ServiceRef.LogService.LogException(ex);
					}
					catch (OperationCanceledException)
					{
						// Expected when cancellation is observed; ignore.
					}
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}

				this.heldReviews.Dispose();
			}
			this.disposedValue = true;
		}

		/// <summary>
		/// Disposes the service.
		/// </summary>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Returns current snapshot persistence metrics.
		/// </summary>
		internal (long Persisted, long Skipped) GetSnapshotMetrics() => (Interlocked.Read(ref this.snapshotsPersisted), Interlocked.Read(ref this.snapshotsSkipped));
	}
}
