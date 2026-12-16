using System.Security.Cryptography;
using System.Text;
using System.Xml;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Identity.ContactChange;
using NeuroAccessMaui.Services.Profiles;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Contacts.ContactsBackup;
using NeuroAccessMaui.UI.Pages.Identity.ShowId;
using NeuroAccessMaui.UI.Pages.Identity.TransferIdentity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Main;
using NeuroAccessMaui.UI.Pages.Onboarding;
using Waher.Content.Xml;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// The actions on the user's own ID: showing it and sending it to someone, and the ones that move it or can't be undone,
	/// moving it to a new phone, reporting it as misused, stopping a Personal ID to go back to the basic ID, and starting over
	/// with a new ID. Each asks the user, once, to confirm who they are, after the user has chosen and seen what happens.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Every way the app shows or sends the user's ID goes through <see cref="ShareAsync"/>: Show my ID, the share sheet,
	/// contact requests, the ID in a chat, and saying yes to a request for the ID. How it asks is decided by
	/// <see cref="IdShareRules.CheckFor(OwnIdShareAct)"/>. The user's ID, as XML that can be sent, is only made here.
	/// </para>
	/// <para>
	/// Reporting the ID, stopping a Personal ID and starting over are strong purposes (see
	/// <see cref="NeuroAccessMaui.Services.Authentication.Policy.UnlockPolicy.RequiresStrongConfirmation"/>), so they always
	/// need a fresh PIN or a strong fingerprint or face check, and the PIN sheet and the fingerprint prompt show a line that
	/// says what the user confirms. Moving the ID needs the PIN itself, which goes into the transfer. Profile and Your ID both
	/// use these actions, so they behave the same.
	/// </para>
	/// <para>
	/// Reporting the ID and stopping a Personal ID also withdraw the user's running application, through
	/// <see cref="RunningApplicationWithdrawal"/>. What happens to the user's other IDs is decided by
	/// <see cref="OwnIdLifecycleRules"/>. An ID is never removed from the phone unless the server accepted the change.
	/// </para>
	/// </remarks>
	/// <param name="AuthenticationService">Confirms who the user is.</param>
	public sealed class OwnIdActions(IAuthenticationService AuthenticationService)
	{
		/// <summary>
		/// Lets one share run at a time, so a second tap, or a second page, can't open a second sheet or PIN prompt while one
		/// is open. One instance for the whole app is right, since the user can answer only one prompt at a time.
		/// </summary>
		private static readonly SemaphoreSlim shareLock = new(1, 1);

		/// <summary>
		/// How many times the ID to go back to after a stop is read from its provider before the copy checked just before the
		/// stop is used.
		/// </summary>
		private const int freshReadAttempts = 3;

		/// <summary>
		/// The pause between two reads of the ID to go back to.
		/// </summary>
		private static readonly TimeSpan freshReadPause = TimeSpan.FromSeconds(2);

		/// <summary>
		/// How long one read of the ID to go back to may take.
		/// </summary>
		private static readonly TimeSpan freshReadTimeout = TimeSpan.FromSeconds(10);

		/// <summary>
		/// How many times the signatures of the server's answer to a stop or a report are checked before they count as not
		/// checked.
		/// </summary>
		private const int answerCheckAttempts = 3;

		/// <summary>
		/// The pause between two checks of the signatures of the server's answer.
		/// </summary>
		private static readonly TimeSpan answerCheckPause = TimeSpan.FromSeconds(2);

		private readonly IAuthenticationService authenticationService = AuthenticationService;

		/// <summary>
		/// Moves the user's ID to a new phone: after the user has chosen to and entered the PIN, the app makes a one-time code
		/// for the new phone to scan, and shows it.
		/// </summary>
		/// <param name="SetBusy">Tells the page that the code is being made, and when it is done.</param>
		/// <returns>A task that completes when the code is shown, or the user stopped.</returns>
		public async Task MoveToNewPhoneAsync(Action<bool> SetBusy)
		{
			if (ServiceRef.TagProfile.LegalIdentity is null)
				return;

			try
			{
				if (!await IdConfirmSheet.AskAsync(IdConfirmKind.Move))
					return;

				string? Password = await this.authenticationService.InputPasswordAsync(AuthenticationPurpose.TransferIdentity);
				if (Password is null)
					return;

				SetBusy(true);

				try
				{
					if (!await PrepareContactsAsync())
						return;

					string? Url = await CreateTransferLinkAsync(Password);

					if (Url is null)
					{
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertIdMoveFailedTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertIdMoveNoCodeBody)]);
						return;
					}

					await ServiceRef.NavigationService.GoToAsync(nameof(TransferIdentityPage), new TransferIdentityNavigationArgs(Url));
				}
				finally
				{
					SetBusy(false);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdMoveFailedTitle)]);
			}
		}

		private static async Task<bool> PrepareContactsAsync()
		{
			if ((await ContactStore.GetAllAsync()).Count == 0)
				return true;

			string Message = nameof(AppResources.ContactTransferOff);
			if (await ContactBackup.IsEnabledAsync())
			{
				try
				{
					await ContactBackup.BackupAsync();
					return true;
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					Message = nameof(AppResources.ContactTransferFailed);
				}
			}

			if (await ServiceRef.AlertService.AskAsync(ServiceRef.Localizer[nameof(AppResources.ContactBackupTitle)],
				ServiceRef.Localizer[Message], ServiceRef.Localizer[nameof(AppResources.ContactTransferContinue)],
				ServiceRef.Localizer[nameof(AppResources.ContactTransferReview)]))
				return true;

			await ServiceRef.NavigationService.GoToAsync(nameof(BackupPage), BackMethod.Pop);
			return false;
		}

		/// <summary>
		/// Reports the user's ID as misused, after the user has chosen to and confirmed who they are, so nobody can use it any
		/// more, and lets the user get a new ID.
		/// </summary>
		/// <remarks>
		/// <para>
		/// The reported ID is blocked first; the server turns down an ID that still waits for approval instead. Offline, when
		/// the server refuses, or when its answer is not that very ID, ended that way (<see cref="OwnIdRules.AcceptsReportAnswer"/>),
		/// with signatures that check out, nothing changes and the user is told. Only once the answer is accepted, the key the ID
		/// was signed with is kept as burned, the phone stores the blocked ID and makes new keys at once, so the burned keys
		/// are never used again, and then a running application, which was signed with the same keys, is withdrawn, and every
		/// other approved ID signed with that key, such as the basic ID under a Personal ID, is blocked too, by
		/// <see cref="BurnedKeyBlocking"/>, which tries again each time the app connects until the server shows them all
		/// blocked. Then the user gets a new ID.
		/// </para>
		/// </remarks>
		/// <param name="SetBusy">Tells the page that the report is being finished, and when it is done.</param>
		/// <returns>A task that completes when the ID is reported, or the user stopped.</returns>
		public async Task ReportMisusedAsync(Action<bool> SetBusy)
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null)
				return;

			try
			{
				if (!await IdConfirmSheet.AskAsync(IdConfirmKind.Report))
					return;

				string Details = ServiceRef.Localizer[nameof(AppResources.IdReportMisusedDetails)];
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.ReportAsCompromized, true, Details))
					return;

				SetBusy(true);

				try
				{
					await ReportConfirmedAsync(Identity);
				}
				finally
				{
					SetBusy(false);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdReportFailedTitle)]);
			}
		}

		/// <summary>
		/// Reports an ID the user has confirmed reporting.
		/// </summary>
		/// <remarks>
		/// As soon as the server's answer is the reported ID in a state a report leads to, the burned key is kept, not yet
		/// confirmed, before the answer's signatures are checked, so the other IDs signed with it are blocked even if the app
		/// stops now. The report goes on, and is confirmed, when the signatures check out, and also when they could not be
		/// checked after trying again (<see cref="OwnIdRules.ReportProceeds"/>); then new keys are made, but the answer is not
		/// stored as the user's ID. A forged answer lets the key go again. When the answer is lost altogether, the key is kept
		/// all the same, not confirmed, until the server's own update (<see cref="BurnedKeyBlocking.KeepForReportedAsync"/>) or
		/// a list shows the ID reported. Only a confirmed report stops the phone signing with the key.
		/// </remarks>
		/// <param name="Identity">The ID the user confirmed reporting.</param>
		/// <returns>A task that completes when the ID is reported, or nothing was changed.</returns>
		private static async Task ReportConfirmedAsync(LegalIdentity Identity)
		{
			// What runs of a new application is read before anything changes.
			IdCard? Card = await ReadCardAsync();
			RunningApplication Running = RunningApplicationWithdrawal.Find(Card);
			IdCardIdentityStatus ReportedStatus = StatusOf(Identity);

			// Reporting is the user's own act, so the server's update of the reported ID is not stored as news. An ID that waits
			// for approval is turned down rather than blocked.
			IDisposable Quiet = OwnIdNotifications.IgnoreFor(Identity.Id,
				ReportedStatus == IdCardIdentityStatus.Created ? IdentityState.Rejected : IdentityState.Compromised);

			string? BurnedKey = OwnIdReading.KeyTextOf(Identity.ClientPubKey);
			string? Account = OwnIdReading.OwnAddress();
			BurnedKeyEntry? Entry = BurnedKey is null || Account is null
				? null
				: new BurnedKeyEntry(Account, Identity.Id, BurnedKey, DateTime.UtcNow,
					[new SeenOwnId(Identity.Id, IdCardIdentityStatus.Compromised)]);

			(bool Answered, LegalIdentity? Compromised) = await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.CompromiseLegalIdentity(Identity.Id));

			if (!Answered)
			{
				// The server may have reported the ID before the answer was lost, and its update may be lost too. The key is
				// kept, so a later list that shows the ID reported still blocks the other IDs and makes new keys; until one
				// does, nothing is acted on, and a key whose report never happened is let go in time.
				if (Entry is not null)
					await BurnedKeyBlocking.RememberAsync(Entry with { Confirmed = false });

				Quiet.Dispose();
				return;
			}

			bool ShapeMatches = Compromised is not null && OwnIdRules.AcceptsReportAnswer(ReportedStatus, Identity.Id,
				Compromised.Id, StatusOf(Compromised), true);

			if (!ShapeMatches || Compromised is null)
			{
				Quiet.Dispose();
				await TellAnswerRefusedAsync(ServiceRef.Localizer[nameof(AppResources.AlertIdReportFailedTitle)], AnswerCheck.Refused);
				return;
			}

			// The rest never stops the report: a part that fails is logged, or kept and tried again. The burned key is kept
			// first, confirmed once the answer is checked, and the phone makes new keys before anything else is asked of the
			// server.
			if (Entry is not null)
				await BurnedKeyBlocking.RememberAsync(Entry with { Confirmed = false });
			else
				ServiceRef.LogService.LogWarning("IdBurnedKeyMissing", new KeyValuePair<string, object?>("IdentityId", Identity.Id));

			AnswerCheck Check = await CheckAnswerAsync(Compromised);

			if (!OwnIdRules.ReportProceeds(Check))
			{
				// The answer is forged, so the key is let go again and nothing changes, unless the server's own update has said
				// meanwhile that the ID is reported. If the server did report the ID, its update keeps the key again.
				if (Entry is not null && !PhoneHoldsReported(Identity.Id))
					await BurnedKeyBlocking.ForgetAsync(Entry);

				Quiet.Dispose();
				await TellAnswerRefusedAsync(ServiceRef.Localizer[nameof(AppResources.AlertIdReportFailedTitle)], Check);
				return;
			}

			// The report goes on, so it is confirmed: from now on the phone never signs with the burned key.
			if (Entry is not null)
				await BurnedKeyBlocking.RememberAsync(Entry);

			try
			{
				if (Check == AnswerCheck.Accepted)
					await ServiceRef.TagProfile.CompromiseLegalIdentity(Compromised);
				else
				{
					// An answer that could not be checked is never stored as the user's ID; the server's own update stores it.
					// The phone makes new keys all the same.
					ServiceRef.LogService.LogWarning("IdReportAnswerUnverified", new KeyValuePair<string, object?>("IdentityId", Identity.Id));
					await ServiceRef.XmppService.GenerateNewKeys();
				}
			}
			catch (Exception Ex)
			{
				// The ID is reported on the server either way. The new ID the user gets next is applied for with new keys.
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.NewKeysAfterReport"));
			}

			await RunningApplicationWithdrawal.WithdrawAsync(Running, Card?.Reference);

			// The pass may wait for one the server's update started, so the user is not kept waiting for it.
			if (Entry is not null)
				_ = BurnedKeyBlocking.BlockPendingAsync(Entry);

			await GetNewIdAsync();
		}

		/// <summary>
		/// Gets if the phone's own copy of an ID says it is reported, as after the server's update of it.
		/// </summary>
		/// <param name="IdentityId">The ID's number.</param>
		/// <returns>If the phone's copy of the ID is blocked or turned down.</returns>
		private static bool PhoneHoldsReported(string IdentityId)
		{
			LegalIdentity? PhoneCopy = ServiceRef.TagProfile.LegalIdentity;

			return PhoneCopy is not null && OwnIdRules.SameId(PhoneCopy.Id, IdentityId) &&
				OwnIdRules.IsReportedState(StatusOf(PhoneCopy));
		}

		/// <summary>
		/// Stops the user's Personal ID for good and takes the user back to the basic ID, after the user has chosen to on a
		/// sheet that says what happens, also to a running application, and confirmed who they are.
		/// </summary>
		/// <remarks>
		/// <para>
		/// The user's IDs are read from the server first, and the ID to go back to is chosen and checked, before anything
		/// changes. Then the Personal ID is obsoleted on the server, and the answer is accepted only when it is that very ID,
		/// obsoleted, with signatures that check out. Only then is anything on the phone changed: a running application is
		/// withdrawn, and the ID to go back to, read again from its provider, becomes the user's ID. Without one, as when the
		/// basic ID has expired, or when the copy read again can't be used, the user confirms the phone number and email address
		/// to get a new basic ID.
		/// </para>
		/// <para>
		/// Offline, when the server refuses, when its answer is not accepted, or when an ID to go back to could not be checked
		/// now, the Personal ID stays on the phone as it was, and the user is told.
		/// </para>
		/// </remarks>
		/// <param name="SetBusy">Tells the page that the Personal ID is being stopped, and when it is done.</param>
		/// <returns>A task that completes when the user is back on the basic ID, or the user stopped.</returns>
		public async Task StopPersonalIdAsync(Action<bool> SetBusy)
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null)
				return;

			try
			{
				IdCard? Card = await ReadCardAsync();
				if (Card is null ||
					!IdentityViewRules.ShowsStopPersonalId(StatusOf(Identity), IdCardStateMapper.IsPersonalId(Card.State)))
				{
					return;
				}

				RunningApplication Running = RunningApplicationWithdrawal.Find(Card);
				StopApplicationNote Note = OwnIdLifecycleRules.NoteFor(Running, IdApplicationRowMapper.Map(Card.Application));

				if (!await IdConfirmSheet.AskAsync(IdConfirmKind.StopPersonal, NoteTextOf(Note)))
					return;

				string Details = ServiceRef.Localizer[nameof(AppResources.IdStopPersonalDetails)];
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.RevokeIdentity, true, Details))
					return;

				SetBusy(true);

				try
				{
					await StopConfirmedAsync(Identity);
				}
				finally
				{
					SetBusy(false);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdStopFailedTitle)]);
			}
		}

		/// <summary>
		/// Stops a Personal ID the user has confirmed stopping, if it is still the user's ID and approved.
		/// </summary>
		/// <param name="Confirmed">The Personal ID the user confirmed stopping.</param>
		/// <returns>A task that completes when the user is back on the basic ID, or nothing was changed.</returns>
		private static async Task StopConfirmedAsync(LegalIdentity Confirmed)
		{
			// The ID may have changed while the user confirmed, for example when a new Personal ID was approved meanwhile.
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null || !OwnIdRules.SameId(Identity.Id, Confirmed.Id) || Identity.State != IdentityState.Approved)
			{
				ServiceRef.LogService.LogInformational("IdStopSkippedChanged",
					new KeyValuePair<string, object?>("IdentityId", Confirmed.Id ?? string.Empty));
				return;
			}

			// What runs of a new application is read again, since it may have changed while the user confirmed.
			IdCard? Card = await ReadCardAsync();
			RunningApplication Running = RunningApplicationWithdrawal.Find(Card);

			(bool Listed, LegalIdentity[]? Identities) = await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.GetLegalIdentities());

			if (!Listed || Identities is null)
				return;

			(FallbackOutcome Outcome, LegalIdentity? Fallback) = await FallbackOfAsync(Identities, Identity.Id);

			// An ID that is not known to be usable may be the one to go back to, so nothing is changed, and the user tries again.
			if (Outcome == FallbackOutcome.Unknown)
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertIdStopFailedTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertIdStopEarlierIdUncheckedBody)]);
				return;
			}

			// Stopping is the user's own act, so the server's update of the stopped ID is not stored as news.
			IDisposable Quiet = OwnIdNotifications.IgnoreFor(Identity.Id, IdentityState.Obsoleted);

			(bool Answered, LegalIdentity? Stopped) = await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.ObsoleteLegalIdentity(Identity.Id));

			bool ShapeMatches = Answered && Stopped is not null &&
				OwnIdRules.AcceptsAnswer(Identity.Id, Stopped.Id, StatusOf(Stopped), IdCardIdentityStatus.Obsoleted, true);
			AnswerCheck Check = ShapeMatches && Stopped is not null ? await CheckAnswerAsync(Stopped) : AnswerCheck.Refused;

			if (!OwnIdRules.StopProceeds(Check) || Stopped is null)
			{
				Quiet.Dispose();

				if (Answered)
					await TellAnswerRefusedAsync(ServiceRef.Localizer[nameof(AppResources.AlertIdStopFailedTitle)], Check);

				return;
			}

			await RunningApplicationWithdrawal.WithdrawAsync(Running, Card?.Reference);

			// The ID to go back to is read again from its provider right before it is taken into use, so an ID the server has
			// ended meanwhile, or an old copy, is never used.
			LegalIdentity? Fresh = Fallback is null ? null : await FreshFallbackAsync(Fallback);

			if (Fresh is null)
			{
				await ServiceRef.TagProfile.RevokeLegalIdentity(Stopped);
				await GetNewIdAsync();
				return;
			}

			await ServiceRef.TagProfile.SetLegalIdentity(Fresh, true);
			await ServiceRef.NavigationService.SetRootAsync(nameof(MainPage),
				new MainNavigationArgs() { TargetTabKey = MainTabKeys.Home });

			string Done = OwnIdReading.HasPersonName(Fresh)
				? ServiceRef.Localizer[nameof(AppResources.IdStopPersonalBackOnEarlier)]
				: ServiceRef.Localizer[nameof(AppResources.IdStopPersonalBackOnBasic)];

			await ServiceRef.ToastService.ShowTextAsync(Done);
		}

		/// <summary>
		/// Finds the ID the user goes back to after stopping a Personal ID. The user's IDs that are approved and valid now are
		/// checked newest first, each as the very copy it was listed as, by
		/// <see cref="OwnIdLifecycleRules.FallbackCandidates{T}"/>. The list comes in an answer that is matched by its number
		/// alone, so an ID is used only when it holds the user's own address, its signatures check out now with its provider,
		/// the copy is approved and valid now, and the phone can sign with it (<see cref="OwnIdLifecycleRules.CheckOf"/>). An ID
		/// refused for a real reason gives way to the next older one, and one not known to be usable stops the search
		/// (<see cref="OwnIdLifecycleRules.FallbackFrom"/>).
		/// </summary>
		/// <param name="Identities">The user's IDs, as the server listed them.</param>
		/// <param name="StoppedId">The number of the Personal ID that is stopped.</param>
		/// <returns>The outcome, and the ID to go back to when it is usable.</returns>
		private static async Task<(FallbackOutcome Outcome, LegalIdentity? Fallback)> FallbackOfAsync(LegalIdentity[] Identities,
			string StoppedId)
		{
			IReadOnlyList<LegalIdentity> Candidates = OwnIdLifecycleRules.FallbackCandidates(Identities, OwnIdReading.FactsOf,
				StoppedId, DateTime.UtcNow);
			List<FallbackCheck> Checks = [];
			string? Address = OwnIdReading.OwnAddress();

			foreach (LegalIdentity Candidate in Candidates)
			{
				bool IsOwnAddress = AttachedIdRules.IsOwnedBy(Candidate.GetJid(), Address);
				(IdCheck Signatures, DateTime _) = await ReceivedIdCheck.CheckAsync(Candidate);
				bool IsCurrent = ReceivedIdCheck.IsCurrent(Candidate);
				bool HasUsableKey = Signatures == IdCheck.Checked && IsCurrent && await ServiceRef.XmppService.HasUsableKeyAsync(Candidate);
				FallbackCheck Check = OwnIdLifecycleRules.CheckOf(IsOwnAddress, Signatures, IsCurrent, HasUsableKey);

				ServiceRef.LogService.LogInformational("IdStopFallbackChecked",
					new KeyValuePair<string, object?>("IdentityId", Candidate.Id),
					new KeyValuePair<string, object?>("Check", Check.ToString()));

				Checks.Add(Check);

				if (OwnIdLifecycleRules.StopsAt(Check))
					break;
			}

			(FallbackOutcome Outcome, int Index) = OwnIdLifecycleRules.FallbackFrom(Checks);

			if (Outcome == FallbackOutcome.Usable)
				return (Outcome, Candidates[Index]);

			return (Outcome, null);
		}

		/// <summary>
		/// Reads the ID to go back to again from its provider, right before it is taken into use, by
		/// <see cref="OwnIdLifecycleRules.FreshReadOf"/>. A read that fails, as on a short loss of the connection, is tried
		/// again a few times. When it still can't be read, the copy checked just before the stop is used, since the user should
		/// not have to confirm the phone number and email address again for a network problem. Only a read the provider
		/// answered, that the ID is gone or ended, sends the user to get a new basic ID.
		/// </summary>
		/// <param name="Checked">The copy that was checked before the stop, by <see cref="OwnIdLifecycleRules.CheckOf"/>.</param>
		/// <returns>The copy to take into use, or null when the provider refused it.</returns>
		private static async Task<LegalIdentity?> FreshFallbackAsync(LegalIdentity Checked)
		{
			for (int i = 0; i < freshReadAttempts; i++)
			{
				if (i > 0)
					await Task.Delay(freshReadPause);

				(FreshFallbackRead Read, LegalIdentity? Fresh) = await ReadFreshFallbackAsync(Checked.Id);

				if (Read == FreshFallbackRead.Usable && Fresh is not null)
					return Fresh;

				if (Read == FreshFallbackRead.Refused)
				{
					ServiceRef.LogService.LogWarning("IdStopFallbackRefusedOnRead",
						new KeyValuePair<string, object?>("IdentityId", Checked.Id));
					return null;
				}
			}

			// The copy checked before the stop is used only while it is still approved and valid now.
			if (!ReceivedIdCheck.IsCurrent(Checked))
			{
				ServiceRef.LogService.LogWarning("IdStopFallbackNoLongerCurrent", new KeyValuePair<string, object?>("IdentityId", Checked.Id));
				return null;
			}

			ServiceRef.LogService.LogWarning("IdStopFallbackNotRead", new KeyValuePair<string, object?>("IdentityId", Checked.Id));
			return Checked;
		}

		/// <summary>
		/// Reads the ID to go back to once from its provider, and decides what the read found.
		/// </summary>
		/// <param name="FallbackId">The number of the ID to go back to.</param>
		/// <returns>What the read found, and the provider's copy when it is usable.</returns>
		private static async Task<(FreshFallbackRead Read, LegalIdentity? Fresh)> ReadFreshFallbackAsync(string FallbackId)
		{
			bool Answered = false;
			bool IsGone = false;
			LegalIdentity? Copy = null;

			if (ServiceRef.XmppService.IsOnline)
			{
				try
				{
					Copy = await ServiceRef.XmppService.GetLegalIdentityFromProvider(FallbackId).WaitAsync(freshReadTimeout);
					Answered = true;
				}
				catch (Exception Ex) when (Ex is ItemNotFoundException or ForbiddenException)
				{
					Answered = true;
					IsGone = true;
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.ReadFallback"));
				}
			}

			bool IsProviderCopy = false;
			IdCheck Signatures = IdCheck.CouldNotCheck;

			if (ReceivedIdCheck.IsProviderCopy(FallbackId, Copy))
			{
				IsProviderCopy = true;
				(Signatures, _) = await ReceivedIdCheck.CheckAsync(Copy);
			}

			FreshFallbackRead Read = OwnIdLifecycleRules.FreshReadOf(
				Answered,
				IsGone,
				IsProviderCopy,
				Signatures,
				Copy is not null && AttachedIdRules.IsOwnedBy(Copy.GetJid(), OwnIdReading.OwnAddress()),
				Copy?.State == IdentityState.Approved,
				Copy is null ? DateTime.MaxValue : IdCardStateMapper.ToUtc(Copy.From),
				Copy is null ? DateTime.MinValue : IdCardStateMapper.ToUtc(Copy.To),
				DateTime.UtcNow);

			return (Read, Read == FreshFallbackRead.Usable ? Copy : null);
		}

		/// <summary>
		/// Checks the signatures of the server's answer to a change of one of the user's IDs, whose number and state are those
		/// asked for. A check that can't run, as when the provider does not answer in time, is tried again a few times. What
		/// the check found is decided by <see cref="OwnIdRules.AnswerCheckOf"/>.
		/// </summary>
		/// <param name="Answer">The server's answer, which is the ID asked about, in a state the change leads to.</param>
		/// <returns>What the check found.</returns>
		private static async Task<AnswerCheck> CheckAnswerAsync(LegalIdentity Answer)
		{
			IdCheck Signatures = IdCheck.CouldNotCheck;

			for (int i = 0; i < answerCheckAttempts; i++)
			{
				if (i > 0)
					await Task.Delay(answerCheckPause);

				(Signatures, _) = await ReceivedIdCheck.CheckAsync(Answer);

				if (Signatures is IdCheck.Checked or IdCheck.NotAuthentic)
					break;
			}

			bool? SignaturesValid = Signatures switch
			{
				IdCheck.Checked => true,
				IdCheck.NotAuthentic => false,
				_ => null
			};

			AnswerCheck Check = OwnIdRules.AnswerCheckOf(true, SignaturesValid);

			if (Check != AnswerCheck.Accepted)
			{
				ServiceRef.LogService.LogWarning("IdChangeAnswerNotAccepted",
					new KeyValuePair<string, object?>("IdentityId", Answer.Id),
					new KeyValuePair<string, object?>("Signatures", Signatures.ToString()));
			}

			return Check;
		}

		/// <summary>
		/// Tells the user that the server's answer to a change of one of the user's IDs was not taken: to try again when its
		/// signatures could not be checked, and that the answer was unexpected otherwise.
		/// </summary>
		/// <param name="Title">What failed, such as reporting the ID.</param>
		/// <param name="Check">What the check of the answer found.</param>
		/// <returns>A task that completes when the user has been told.</returns>
		private static async Task TellAnswerRefusedAsync(string Title, AnswerCheck Check)
		{
			string Message = Check == AnswerCheck.Unverified
				? ServiceRef.Localizer[nameof(AppResources.AlertIdAnswerUncheckedBody)]
				: ServiceRef.Localizer[nameof(AppResources.AlertIdAnswerUnexpectedBody)];

			await ServiceRef.AlertService.ShowErrorAsync(Title, Message);
		}

		/// <summary>
		/// Starts over with a new ID, after the user has chosen to and confirmed who they are: the ID is removed from the app,
		/// and the user applies again. An approved Personal ID is never started over: it is stopped instead, with
		/// <see cref="StopPersonalIdAsync"/>, which takes the user back to the basic ID.
		/// </summary>
		/// <returns>A task that completes when the ID is removed, or the user stopped.</returns>
		public async Task StartOverAsync()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null || IsApprovedPersonalId(Identity))
				return;

			try
			{
				if (!await IdConfirmSheet.AskAsync(IdConfirmKind.StartOver))
					return;

				string Details = ServiceRef.Localizer[nameof(AppResources.IdStartOverDetails)];
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.RevokeIdentity, true, Details))
					return;

				// A change of the phone number or email address that waits is withdrawn first, so its new ID is never taken into
				// use after the user started over. A new ID approved meanwhile is taken into use, and the check below sees it.
				await ContactChangeService.StopAsync();

				// The ID may have changed while the user confirmed, for example when a Personal ID was approved meanwhile.
				LegalIdentity? Current = ServiceRef.TagProfile.LegalIdentity;
				if (Current is null || !OwnIdRules.SameId(Current.Id, Identity.Id) || IsApprovedPersonalId(Current))
				{
					ServiceRef.LogService.LogInformational("IdStartOverSkippedChanged",
						new KeyValuePair<string, object?>("IdentityId", Identity.Id ?? string.Empty));
					return;
				}

				(bool Succeeded, LegalIdentity? RevokedIdentity) = await ServiceRef.NetworkService.TryRequest(async () =>
				{
					try
					{
						return await ServiceRef.XmppService.ObsoleteLegalIdentity(Identity.Id);
					}
					catch (ForbiddenException)
					{
						// The server no longer lets this ID be changed, so it is only removed from the app.
						return null;
					}
				});

				if (Succeeded)
				{
					if (RevokedIdentity is not null)
						await ServiceRef.TagProfile.RevokeLegalIdentity(RevokedIdentity);
					else
						await ServiceRef.TagProfile.ClearLegalIdentity();

					await GetNewIdAsync();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdStartOverFailedTitle)]);
			}
		}

		/// <summary>
		/// Starts over on this phone after it lost access to its account, the way Start over does: the user chooses to on a
		/// sheet and confirms who they are. The server no longer takes this phone's password, so nothing can be changed on
		/// the server; the account and its ID are removed from the app, and sign-up opens from the start.
		/// </summary>
		/// <returns>A task that completes when sign-up is shown, or the user stopped.</returns>
		public static async Task StartOverWithoutAccessAsync()
		{
			try
			{
				if (!await IdConfirmSheet.AskAsync(IdConfirmKind.StartOver))
					return;

				string Details = ServiceRef.Localizer[nameof(AppResources.IdStartOverDetails)];
				if (!await ServiceRef.AuthenticationService.AuthenticateUserAsync(AuthenticationPurpose.RevokeIdentity, true, Details))
					return;

				ServiceRef.LogService.LogInformational("Starting over on this phone, after it lost access to its account.");
				await ServiceRef.XmppService.ForgetAccountAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdStartOverFailedTitle)]);
			}
		}

		#region Showing and sending the ID

		/// <summary>
		/// Shows or sends the user's ID one way, once the user has agreed: every way the app does so goes through here. As
		/// <see cref="IdShareRules.CheckFor(OwnIdShareAct)"/> decides, a sheet first lists what the other person gets when no
		/// page has, and then the user confirms who they are, with a line on the PIN sheet that says what they confirm. Only
		/// then is the ID shown or sent.
		/// </summary>
		/// <param name="Act">The way the ID is shown or sent.</param>
		/// <param name="RecipientName">The name of the one who gets the ID, from their checked ID or the user's own contact, if
		/// known. It is cleaned and shortened before it is shown.</param>
		/// <param name="Send">Shows or sends the ID, once the user has agreed. Returns if it did.</param>
		/// <param name="RecipientAddress">The chat address of the one who gets the ID, if known. Without a name, it is shown in
		/// full, so a name someone chose for themselves never stands in for who they are.</param>
		/// <param name="WaitsForTurn">If the share waits while another one is open, as one that runs in the background does,
		/// such as asking back after a request. A share the user just tapped is refused instead, and the user is told to
		/// finish the one that is open.</param>
		/// <returns>If the ID was shown or sent. False when the user stopped, when another share was open, and when nothing was
		/// shown or sent.</returns>
		public static async Task<bool> ShareAsync(OwnIdShareAct Act, string? RecipientName, Func<Task<bool>> Send,
			string? RecipientAddress = null, bool WaitsForTurn = false)
		{
			ArgumentNullException.ThrowIfNull(Send);

			// Only one share at a time, so only one sheet or prompt about the user's ID is ever open.
			if (WaitsForTurn)
				await shareLock.WaitAsync();
			else if (!await shareLock.WaitAsync(0))
			{
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.IdShareBusy)]);
				return false;
			}

			try
			{
				OwnIdShareCheck Check = IdShareRules.CheckFor(Act);
				string? Name = IdShareRules.RecipientLabel(RecipientName, RecipientAddress);

				if (Check.AsksWhatTheyGet && !await IdSendSheet.AskAsync(Act, Name, ServiceRef.TagProfile.LegalIdentity))
					return false;

				string? Details = DetailsOf(Act, Check.NamesRecipient ? Name : null);
				if (!await ServiceRef.AuthenticationService.AuthenticateUserAsync(Check.Purpose, Check.Force, Details))
					return false;

				return await Send();
			}
			finally
			{
				shareLock.Release();
			}
		}

		/// <summary>
		/// Opens Show my ID, the user's ID for a person in front of them, with the code of the ID to scan, once the user has
		/// confirmed who they are. The user is asked every time, even right after confirming for something else.
		/// </summary>
		/// <param name="FromYourId">If Your ID opens it, so its "See all details" goes back to Your ID.</param>
		/// <returns>If the page was opened.</returns>
		public static Task<bool> ShowMyIdAsync(bool FromYourId = false)
		{
			return ShareAsync(OwnIdShareAct.ShowCode, null, async () =>
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ShowIdPage), new ShowIdNavigationArgs(FromYourId));
				return true;
			});
		}

		/// <summary>
		/// Opens Your ID, the page where the user looks after their ID, once the user has confirmed who they are, as Profile
		/// does.
		/// </summary>
		/// <returns>If the page was opened.</returns>
		public static async Task<bool> OpenYourIdAsync()
		{
			if (!await ServiceRef.AuthenticationService.AuthenticateUserAsync(AuthenticationPurpose.ViewId))
				return false;

			await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage));
			return true;
		}

		/// <summary>
		/// Sends someone a contact request, which carries the user's whole ID, once the user has seen what they get and
		/// confirmed who they are. A user without an ID sends a request without one, and is not asked. A request that can't
		/// be sent, such as while the app is offline, is reported to the user.
		/// </summary>
		/// <param name="Address">The chat address the request goes to.</param>
		/// <param name="VerifiedName">The name in the checked ID of the one who gets it, or the user's own name for them, if
		/// any. Without one, the sheet and the PIN sheet show the whole address.</param>
		/// <param name="Prepare">Runs once the user has agreed, before the request is sent, such as saving the contact. Not
		/// run when the user stops.</param>
		/// <param name="WaitsForTurn">If the request waits while another share is open, as a request sent back in the
		/// background does, instead of being refused.</param>
		/// <returns>If the request was sent.</returns>
		public static async Task<bool> SendContactRequestAsync(string Address, string? VerifiedName, Func<Task>? Prepare = null,
			bool WaitsForTurn = false)
		{
			ArgumentException.ThrowIfNullOrEmpty(Address);

			if (!ServiceRef.XmppService.IsOnline)
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertIdContactRequestNotSentTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertIdContactRequestOfflineBody)]);
				return false;
			}

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;

			if (Identity is null)
			{
				// The request carries nothing about the user, so nothing is shared and nothing is asked.
				if (Prepare is not null)
					await Prepare();

				return await SendRequestAsync(Address, string.Empty);
			}

			return await ShareAsync(OwnIdShareAct.ContactRequest, VerifiedName, async () =>
			{
				if (Prepare is not null)
					await Prepare();

				return await SendRequestAsync(Address, IdentityXml(Identity));
			}, Address, WaitsForTurn);
		}

		/// <summary>
		/// Sends a contact request, without asking, to someone the user has already shown their ID in the same exchange, when
		/// asking for their ID or answering their request for it, after confirming who they are. The request carries the
		/// user's whole ID, so it goes only while the user still has the ID they showed, as it then shares nothing new.
		/// Otherwise nothing is sent, as this runs in the background, and the user can send a request later with the switch on
		/// the contact card.
		/// </summary>
		/// <param name="Address">The chat address the request goes to: the one of the checked ID of the one who was shown the
		/// user's ID.</param>
		/// <param name="SharedId">The ID number of the user's ID they were shown.</param>
		/// <returns>If the request was sent.</returns>
		public static async Task<bool> SendContactRequestAfterShareAsync(string Address, string SharedId)
		{
			ArgumentException.ThrowIfNullOrEmpty(Address);

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null || !ContactPairingRules.SendsWithoutAsking(SharedId, Identity.Id))
				return false;

			return await SendRequestAsync(Address, IdentityXml(Identity));
		}

		/// <summary>
		/// Sends a contact request, and tells the user if it could not be sent: when writing it fails, or when the connection
		/// was lost meanwhile, so it may never have left the phone. Only a request that was written while connected counts as
		/// sent.
		/// </summary>
		/// <param name="Address">The chat address the request goes to.</param>
		/// <param name="IdXml">The user's ID as XML, or an empty text for none.</param>
		/// <returns>If the request was sent.</returns>
		private static async Task<bool> SendRequestAsync(string Address, string IdXml)
		{
			try
			{
				await ServiceRef.XmppService.RequestPresenceSubscription(Address, IdXml);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertIdContactRequestNotSentTitle)]);
				return false;
			}

			if (ServiceRef.XmppService.IsOnline)
				return true;

			await ServiceRef.AlertService.ShowErrorAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertIdContactRequestNotSentTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertIdContactRequestConnectionLostBody)]);
			return false;
		}

		/// <summary>
		/// Sends the user's whole ID in a chat message, once the user has seen what the other person gets and confirmed who
		/// they are.
		/// </summary>
		/// <param name="VerifiedName">The name in the checked ID of the one the chat is with, or the group's name, if any.
		/// Without one, the sheet and the PIN sheet show the whole chat address.</param>
		/// <param name="Address">The chat address of the one the chat is with, or of the group.</param>
		/// <param name="Send">Sends the message, given the user's ID as XML.</param>
		/// <param name="ToGroup">If the chat is a group, so the sheet says that every member gets the ID.</param>
		/// <returns>If the ID was sent.</returns>
		public static Task<bool> SendInChatAsync(string? VerifiedName, string? Address, Func<string, Task> Send, bool ToGroup = false)
		{
			ArgumentNullException.ThrowIfNull(Send);

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null)
				return Task.FromResult(false);

			return ShareAsync(ToGroup ? OwnIdShareAct.GroupMessage : OwnIdShareAct.ChatMessage, VerifiedName, async () =>
			{
				await Send(IdentityXml(Identity));
				return true;
			}, Address);
		}

		/// <summary>
		/// Gets the name the sheets may use for someone, from an ID the app has stored for them: only when the ID's own chat
		/// address is theirs. Otherwise, or without an ID, the sheets show their whole address.
		/// </summary>
		/// <param name="Identity">The ID stored for them, if any.</param>
		/// <param name="ChatAddress">Their chat address.</param>
		/// <returns>The name in the ID, or null.</returns>
		public static string? CheckedNameOf(LegalIdentity? Identity, string? ChatAddress)
		{
			if (Identity is null || !AttachedIdRules.IsOwnedBy(Identity.GetJid(), ChatAddress))
				return null;

			return ContactInfo.GetFriendlyName(Identity);
		}

		/// <summary>
		/// Asks the user before the app asks someone, or several people, to show their ID: a sheet says that the request
		/// carries the user's whole ID, with a link to what that holds, and then the user confirms who they are, with a line
		/// that names who is asked. This is a different act from sharing the user's ID with <see cref="ShareAsync"/>, with its own
		/// purpose, but the one asked gets the user's ID by design.
		/// </summary>
		/// <param name="Authentication">Confirms who the user is.</param>
		/// <param name="ForPayment">If the ID is needed to encrypt a payment's message, which the sheet then says.</param>
		/// <param name="Name">The name of the one asked, if the app has one. It is cleaned and shortened before it is shown.</param>
		/// <param name="Count">How many people are asked at once.</param>
		/// <param name="Address">What the app has instead of a name, such as the ID's number, shown in full when there is no
		/// name.</param>
		/// <param name="AddsContact">If the request also asks to add the one asked as a contact, which the sheet and the line
		/// then say. Only for one person, and not for a payment.</param>
		/// <returns>If the user went on and confirmed who they are. Nothing is asked of anyone otherwise.</returns>
		public static async Task<bool> ConfirmIdRequestAsync(IAuthenticationService Authentication, bool ForPayment, string? Name,
			int Count = 1, string? Address = null, bool AddsContact = false)
		{
			ArgumentNullException.ThrowIfNull(Authentication);

			string? Cleaned = Count > 1 ? null : IdShareRules.RecipientLabel(Name, Address);
			IdRequestWording Wording = IdRequestRules.WordingFor(ForPayment, Count, Cleaned is not null);
			bool WithContact = AddsContact && !ForPayment && Count == 1;

			if (!await IdRequestSheet.AskAsync(ForPayment, Wording, Cleaned, Count, ServiceRef.TagProfile.LegalIdentity, WithContact))
				return false;

			string Details = Wording switch
			{
				IdRequestWording.Named when WithContact =>
					ServiceRef.Localizer[nameof(AppResources.IdRequestAddContactDetails), Cleaned ?? string.Empty].Value,
				IdRequestWording.Unnamed when WithContact => ServiceRef.Localizer[nameof(AppResources.IdRequestAddContactDetailsUnnamed)].Value,
				IdRequestWording.Named => ServiceRef.Localizer[nameof(AppResources.IdRequestDetails), Cleaned ?? string.Empty].Value,
				IdRequestWording.Payment => Cleaned is null
					? ServiceRef.Localizer[nameof(AppResources.IdRequestPaymentDetailsUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdRequestPaymentDetails), Cleaned].Value,
				IdRequestWording.Many => ServiceRef.Localizer[nameof(AppResources.IdRequestDetailsMany), Count].Value,
				_ => ServiceRef.Localizer[nameof(AppResources.IdRequestDetailsUnnamed)].Value
			};

			return await Authentication.AuthenticateUserAsync(AuthenticationPurpose.PetitionIdentity, true, Details);
		}

		/// <summary>
		/// Gets the ID card's view of an identity's state, by <see cref="OwnIdReading.StatusOf"/>.
		/// </summary>
		/// <param name="Identity">The identity, if any.</param>
		/// <returns>The state, or <see cref="IdCardIdentityStatus.None"/> without an identity.</returns>
		public static IdCardIdentityStatus StatusOf(LegalIdentity? Identity)
		{
			return Identity is null ? IdCardIdentityStatus.None : OwnIdReading.StatusOf(Identity.State);
		}

		/// <summary>
		/// Gets the line the PIN sheet and the fingerprint prompt show for a way of showing or sending the ID.
		/// </summary>
		/// <param name="Act">The way the ID is shown or sent.</param>
		/// <param name="Name">The cleaned name of the one who gets it, when the line names them.</param>
		/// <returns>The line, or null for none.</returns>
		private static string? DetailsOf(OwnIdShareAct Act, string? Name)
		{
			// The code and the link give nothing without the user's later yes, so they keep the plain check with no line.
			if (Act is OwnIdShareAct.ShowCode or OwnIdShareAct.ShareCode or OwnIdShareAct.CopyLink)
				return null;

			if (Act == OwnIdShareAct.GroupMessage)
			{
				return Name is null
					? ServiceRef.Localizer[nameof(AppResources.IdSendGroupDetailsUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdSendGroupDetails), Name].Value;
			}

			if (Name is null)
				return ServiceRef.Localizer[nameof(AppResources.IdShareDetails)].Value;

			return Act == OwnIdShareAct.AnswerRequest
				? ServiceRef.Localizer[nameof(AppResources.PetitionShareIdDetails), Name].Value
				: ServiceRef.Localizer[nameof(AppResources.IdSendDetails), Name].Value;
		}

		/// <summary>
		/// The user's whole ID as XML, as a contact request or a chat message carries it.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <returns>The XML.</returns>
		private static string IdentityXml(LegalIdentity Identity)
		{
			StringBuilder Xml = new();
			Identity.Serialize(Xml, true, true, true, true, true, true, true);
			return Xml.ToString();
		}

		#endregion

		/// <summary>
		/// Gets if an ID is an approved Personal ID, which is stopped rather than started over, by the same rule as Your ID
		/// (<see cref="IdentityViewRules.ShowsStopPersonalId"/>).
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>If the ID is an approved Personal ID.</returns>
		private static bool IsApprovedPersonalId(LegalIdentity Identity)
		{
			return IdentityViewRules.ShowsStopPersonalId(StatusOf(Identity), OwnIdReading.HasPersonName(Identity));
		}

		/// <summary>
		/// Takes the user to get a new ID, after the old one was reported or removed.
		/// </summary>
		/// <returns>A task that completes when the user has been taken there.</returns>
		private static Task GetNewIdAsync()
		{
			return ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage),
				new OnboardingNavigationArgs() { Scenario = OnboardingScenario.ReverifyIdentity });
		}

		/// <summary>
		/// Reads the user's ID card, with the latest application on the phone.
		/// </summary>
		/// <returns>The card, or null if it could not be read.</returns>
		private static async Task<IdCard?> ReadCardAsync()
		{
			try
			{
				return await ServiceRef.Provider.GetRequiredService<IIdCardService>().GetAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Gets the second paragraph of the sheet that asks before a Personal ID is stopped, about the new application that is
		/// withdrawn too.
		/// </summary>
		/// <param name="Note">What the sheet says about the application.</param>
		/// <returns>The paragraph, or null for none.</returns>
		private static string? NoteTextOf(StopApplicationNote Note)
		{
			return Note switch
			{
				StopApplicationNote.InReview => ServiceRef.Localizer[nameof(AppResources.IdStopPersonalInReview)].Value,
				StopApplicationNote.Checking => ServiceRef.Localizer[nameof(AppResources.IdStopPersonalChecking)].Value,
				StopApplicationNote.Other => ServiceRef.Localizer[nameof(AppResources.IdStopPersonalApplication)].Value,
				_ => null
			};
		}

		/// <summary>
		/// Makes the one-time link the new phone scans to take over the ID: the signing keys, the PIN and the account are
		/// encrypted with a new key, the server keeps the encrypted part for a minute, and the link holds the server's code
		/// and the key.
		/// </summary>
		/// <param name="Password">The user's PIN, which the new phone takes over.</param>
		/// <returns>The link, or null if the server did not answer with a code.</returns>
		private static async Task<string?> CreateTransferLinkAsync(string Password)
		{
			StringBuilder Xml = new();
			XmlWriterSettings Settings = XML.WriterSettings(false, true);

			using (XmlWriter Output = XmlWriter.Create(Xml, Settings))
			{
				Output.WriteStartElement("Transfer", ContractsClient.NamespaceOnboarding);

				await ServiceRef.XmppService.ExportSigningKeys(Output);

				Output.WriteStartElement("Pin");
				Output.WriteAttributeString("pin", Password);
				Output.WriteEndElement();

				Output.WriteStartElement("Account", ContractsClient.NamespaceOnboarding);
				Output.WriteAttributeString("domain", ServiceRef.TagProfile.Domain);
				Output.WriteAttributeString("userName", ServiceRef.TagProfile.Account);
				Output.WriteAttributeString("password", ServiceRef.TagProfile.XmppPasswordHash);

				if (!string.IsNullOrEmpty(ServiceRef.TagProfile.XmppPasswordHashMethod))
					Output.WriteAttributeString("passwordMethod", ServiceRef.TagProfile.XmppPasswordHashMethod);

				Output.WriteEndElement();
				Output.WriteEndElement();
			}

			using RandomNumberGenerator Rnd = RandomNumberGenerator.Create();
			byte[] Data = Encoding.UTF8.GetBytes(Xml.ToString());
			byte[] Key = new byte[16];
			byte[] IV = new byte[16];

			Rnd.GetBytes(Key);
			Rnd.GetBytes(IV);

			using Aes Aes = Aes.Create();
			Aes.BlockSize = 128;
			Aes.KeySize = 256;
			Aes.Mode = CipherMode.CBC;
			Aes.Padding = PaddingMode.PKCS7;

			using ICryptoTransform Transform = Aes.CreateEncryptor(Key, IV);
			byte[] Encrypted = Transform.TransformFinalBlock(Data, 0, Data.Length);

			Xml.Clear();

			using (XmlWriter Output = XmlWriter.Create(Xml, Settings))
			{
				Output.WriteStartElement("Info", ContractsClient.NamespaceOnboarding);
				Output.WriteAttributeString("base64", Convert.ToBase64String(Encrypted));
				Output.WriteAttributeString("once", "true");
				Output.WriteAttributeString("expires", XML.Encode(DateTime.UtcNow.AddMinutes(1)));
				Output.WriteEndElement();
			}

			XmlElement Response = await ServiceRef.XmppService.IqSetAsync(Constants.Domains.OnboardingDomain, Xml.ToString());

			foreach (XmlNode N in Response.ChildNodes)
			{
				if (N is XmlElement Info && Info.LocalName == "Code" && Info.NamespaceURI == ContractsClient.NamespaceOnboarding)
				{
					string Code = XML.Attribute(Info, "code");
					string Url = "obinfo:" + Constants.Domains.IdDomain + ":" + Code + ":" +
						Convert.ToBase64String(Key) + ":" + Convert.ToBase64String(IV);

					await ServiceRef.XmppService.AddTransferCode(Code);
					return Url;
				}
			}

			return null;
		}
	}
}
