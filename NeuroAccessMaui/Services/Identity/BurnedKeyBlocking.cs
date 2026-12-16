using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Pages.Identity;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Persistence;
using Waher.Runtime.Settings;
using Waher.Security;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// Blocks the user's other approved IDs that were signed with a key burned by a misuse report, such as the basic ID under
	/// a reported Personal ID, and keeps trying, each time the app connects, until the server shows them all blocked.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A burned key is kept in the app's settings (key <c>Identity.BurnedKeysToBlock</c>, by <see cref="BurnedKeyList"/>),
	/// with the account it was reported from, the number of the reported ID, the time of the report and the numbers of the
	/// IDs seen signed with it, as soon as the server has answered the report for that ID. A pass acts only on the keys of the
	/// account in use. When the phone still signs with a kept key, as when the app stopped before it made new keys, the pass
	/// makes new keys first.
	/// </para>
	/// <para>
	/// Each pass reads the user's IDs from the server. The list comes in an answer that is matched by its number alone, so
	/// every copy that matters is checked first (<see cref="BurnedKeyRules.IsTrusted"/>). <see cref="BurnedKeyRules"/> then
	/// decides which IDs to block. When the pass blocked anything, it reads the list again, and a key is let go only on the
	/// evidence of that list (<see cref="BurnedKeyRules.MayDrop"/>), never on the answers to the blocks, which may be forged,
	/// and never before <see cref="BurnedKeyRules.MinimumKeep"/> has passed.
	/// </para>
	/// <para>
	/// The kept list is only changed under its own lock, by reading it, changing it and writing it back, so a key is kept at
	/// once even while a pass runs, and a list that could not be read is never written back.
	/// </para>
	/// <para>
	/// Every request goes through the network service, with its time limit, and never shows an alert: the report itself has
	/// already succeeded. One pass runs at a time.
	/// </para>
	/// <para>
	/// Before the phone starts or sends an application or signs anything, <see cref="EnsureKeysNotBurnedAsync"/> makes new
	/// keys when its keys are still burned, without waiting for the next connect.
	/// </para>
	/// </remarks>
	internal static class BurnedKeyBlocking
	{
		/// <summary>
		/// The key of the setting that keeps the burned keys.
		/// </summary>
		private const string settingKey = "Identity.BurnedKeysToBlock";

		/// <summary>
		/// Lets one pass run at a time. One for the whole app is right, since there is one list. It is never disposed.
		/// </summary>
		private static readonly SemaphoreSlim passLock = new(1, 1);

		/// <summary>
		/// Lets one change of the kept list run at a time: a read, a change and a write, which take no network request, so a
		/// new key is kept at once even while a pass runs. It is never disposed.
		/// </summary>
		private static readonly SemaphoreSlim listLock = new(1, 1);

		/// <summary>
		/// Lets one check of the phone's keys before signing run at a time, so two signings never both make new keys. It is
		/// never disposed.
		/// </summary>
		private static readonly SemaphoreSlim signLock = new(1, 1);

		/// <summary>
		/// Makes sure the phone never signs with a burned key: before an application is started or sent, or anything is
		/// signed, new keys are made when the phone's keys can still sign for a copy it keeps of one of its IDs that is signed
		/// with a key kept as burned for the account in use, as when making new keys failed after a report, or the app stopped
		/// before it. Only a confirmed report counts (<see cref="BurnedKeyEntry.Confirmed"/>), since a report whose answer was
		/// lost may never have reached the server. Unlike a pass, it reads nothing from the server. When the kept list can't
		/// be read, signing goes ahead, as it did before any report.
		/// </summary>
		/// <remarks>
		/// Only the phone's own copies of its ID and its application can show which key the phone holds. A burned key that no
		/// copy the phone keeps is signed with is left to the pass on connect. A signature on behalf of the user's ID, such as
		/// on a contract or a petition, is made with the key of the latest approved ID, which new keys don't change, so it is
		/// refused while the ID in use is signed with a burned key, and while there is no ID in use, since the latest approved
		/// ID may then be one signed with it (<see cref="BurnedKeyRules.RefusesIdSignature"/>).
		/// </remarks>
		/// <param name="SignsForId">If the signature is made on behalf of the user's ID, with its key, rather than with the
		/// phone's current keys alone.</param>
		/// <returns>A task that completes when the phone's keys are not burned.</returns>
		/// <exception cref="InvalidOperationException">When the signature is made on behalf of an ID signed with a burned
		/// key.</exception>
		/// <exception cref="Exception">When the keys are burned and new ones could not be made, or could not be checked, so the
		/// caller signs nothing.</exception>
		public static async Task EnsureKeysNotBurnedAsync(bool SignsForId = false)
		{
			(bool _, IReadOnlyList<BurnedKeyEntry> Stored) = await ReadAsync();
			List<BurnedKeyEntry> Mine = BurnedKeyList.OfAccount(Stored, OwnIdReading.OwnAddress())
				.Where(Entry => Entry.Confirmed)
				.ToList();
			if (Mine.Count == 0)
				return;

			LegalIdentity? InUse = ServiceRef.TagProfile.LegalIdentity;
			LegalIdentity?[] Kept = [InUse, ServiceRef.TagProfile.IdentityApplication];
			IReadOnlyList<LegalIdentity> ToProbe = BurnedKeyRules.WithBurnedKey(Kept.OfType<LegalIdentity>(),
				Copy => OwnIdReading.KeyTextOf(Copy.ClientPubKey), Mine);

			if (ToProbe.Count > 0)
				await RenewBeforeSigningAsync(ToProbe);

			if (SignsForId && BurnedKeyRules.RefusesIdSignature(true, InUse is not null, InUse is not null && ToProbe.Contains(InUse)))
				throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.IdBurnedKeyCantSign)]);
		}

		/// <summary>
		/// Makes new keys when the phone's keys can still sign for one of the copies, under the lock that keeps two from
		/// making new keys at once.
		/// </summary>
		/// <param name="ToProbe">The phone's own copies of its IDs that are signed with a burned key.</param>
		/// <returns>A task that completes when new keys are made, or none were needed.</returns>
		private static async Task RenewBeforeSigningAsync(IReadOnlyList<LegalIdentity> ToProbe)
		{
			await signLock.WaitAsync();

			try
			{
				foreach (LegalIdentity Copy in ToProbe)
				{
					if (!await ServiceRef.XmppService.CanSignWithCurrentKeysAsync(Copy))
						continue;

					ServiceRef.LogService.LogWarning("IdBurnedKeyRenewedBeforeSigning", new KeyValuePair<string, object?>("IdentityId", Copy.Id));
					await ServiceRef.XmppService.GenerateNewKeys();
					return;
				}
			}
			finally
			{
				signLock.Release();
			}
		}

		/// <summary>
		/// Gets the burned keys of the account in use whose report is confirmed, as Base64 text, so they are left out when the
		/// phone's keys are moved to another phone (<see cref="BurnedKeyExport"/>).
		/// </summary>
		/// <returns>The keys, none when the kept list can't be read.</returns>
		public static async Task<IReadOnlyList<string>> ConfirmedKeysAsync()
		{
			(bool _, IReadOnlyList<BurnedKeyEntry> Stored) = await ReadAsync();

			return BurnedKeyList.OfAccount(Stored, OwnIdReading.OwnAddress())
				.Where(Entry => Entry.Confirmed)
				.Select(Entry => Entry.Key)
				.ToList();
		}

		/// <summary>
		/// Keeps a key burned by a misuse report, at once, so its other IDs are blocked even if the app stops before the pass
		/// that blocks them. It waits only for another change of the kept list, never for a pass. When the kept list can't be
		/// read, nothing is written, so no earlier key is lost.
		/// </summary>
		/// <param name="Entry">The burned key.</param>
		/// <returns>A task that completes when the key is kept, or could not be. It never fails.</returns>
		public static Task RememberAsync(BurnedKeyEntry Entry)
		{
			ArgumentNullException.ThrowIfNull(Entry);

			return ChangeListAsync(Entries => BurnedKeyList.Add(Entries, Entry));
		}

		/// <summary>
		/// Lets go of a kept key, as when the answer to the report turned out to be forged. A report the server really carried
		/// out keeps the key again once the server's update of the ID arrives (<see cref="KeepForReportedAsync"/>).
		/// </summary>
		/// <param name="Entry">The burned key.</param>
		/// <returns>A task that completes when the key is let go, or could not be. It never fails.</returns>
		public static Task ForgetAsync(BurnedKeyEntry Entry)
		{
			ArgumentNullException.ThrowIfNull(Entry);

			return ChangeListAsync(Entries => BurnedKeyList.Remove(Entries, [Entry]));
		}

		/// <summary>
		/// Keeps the key of the ID in use as burned when the server's update says the ID is blocked, also when the answer to
		/// the user's report was lost, and starts a pass on its own. The key is read from the phone's own copy of the ID, so
		/// call this before the update is stored. The update is signed and checked by the contracts client, so the report counts
		/// as confirmed: the phone makes new keys before it signs anything (<see cref="EnsureKeysNotBurnedAsync"/>). The pass
		/// still blocks nothing until a list shows the ID reported in a copy that can be trusted. A key kept already is not
		/// kept twice.
		/// </summary>
		/// <param name="PhoneCopy">The phone's own copy of the ID in use.</param>
		/// <returns>A task that completes when the key is kept, or could not be. It never fails.</returns>
		public static async Task KeepForReportedAsync(LegalIdentity PhoneCopy)
		{
			try
			{
				string? Key = OwnIdReading.KeyTextOf(PhoneCopy.ClientPubKey);
				string? Account = OwnIdReading.OwnAddress();

				if (Key is null || Account is null || string.IsNullOrWhiteSpace(PhoneCopy.Id))
					return;

				BurnedKeyEntry Entry = new(Account, PhoneCopy.Id, Key, DateTime.UtcNow,
					[new SeenOwnId(PhoneCopy.Id, IdCardIdentityStatus.Compromised)]);

				await RememberAsync(Entry);
				_ = BlockPendingAsync(Entry);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.KeepReportedKey"));
			}
		}

		/// <summary>
		/// Blocks the approved IDs still signed with a kept burned key, as when the app has connected. A pass without an extra
		/// key is left out while another pass runs, since that pass covers the same keys.
		/// </summary>
		/// <param name="AlsoEntry">A burned key to act on and keep too, such as the one just kept, in case keeping it failed,
		/// or null for none.</param>
		/// <returns>A task that completes when the pass has ended. It never fails.</returns>
		public static async Task BlockPendingAsync(BurnedKeyEntry? AlsoEntry = null)
		{
			if (AlsoEntry is null)
			{
				if (!await passLock.WaitAsync(0))
					return;
			}
			else
				await passLock.WaitAsync();

			try
			{
				await RunPassAsync(AlsoEntry);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.BlockBurnedKeys"));
			}
			finally
			{
				passLock.Release();
			}
		}

		/// <summary>
		/// Runs one pass, under the pass lock. What the pass found is applied to the kept list as it is stored at the end, so a
		/// key kept while the pass ran is never lost.
		/// </summary>
		/// <param name="NewEntry">A burned key to act on and keep too, or null for none.</param>
		/// <returns>A task that completes when the pass has ended.</returns>
		private static async Task RunPassAsync(BurnedKeyEntry? NewEntry)
		{
			if (NewEntry is not null)
				await RememberAsync(NewEntry);

			(bool _, IReadOnlyList<BurnedKeyEntry> Stored) = await ReadAsync();
			IReadOnlyList<BurnedKeyEntry> Mine = BurnedKeyList.OfAccount(BurnedKeyList.Add(Stored, NewEntry), OwnIdReading.OwnAddress());
			if (Mine.Count == 0)
				return;

			IReadOnlyList<string>? ProtectedIds = await ProtectedIdsAsync();
			if (ProtectedIds is null)
				return;

			// Without a list, every key is kept for the next pass.
			IReadOnlyList<(LegalIdentity Identity, CheckedOwnId Checked)>? BeforeCopies = await ListAndCheckAsync(Mine);
			if (BeforeCopies is null)
				return;

			IReadOnlyList<CheckedOwnId> Before = BeforeCopies.Select(Copy => Copy.Checked).ToList();

			await RenewBurnedKeysAsync(Mine, BeforeCopies);

			IReadOnlyList<KeyValuePair<string, string?>> PhoneCopies = PhoneCopiesOf();
			List<BurnedKeyEntry> Seen = [];
			bool TriedAny = false;

			foreach (BurnedKeyEntry Entry in Mine)
			{
				Seen.Add(BurnedKeyRules.SeenIn(Before, Entry));

				foreach (string IdentityId in BurnedKeyRules.ToBlock(Before, Entry, PhoneCopies, ProtectedIds))
				{
					await BlockAsync(IdentityId);
					TriedAny = true;
				}
			}

			// A key is let go only on the evidence of a list read after the blocks.
			IReadOnlyList<CheckedOwnId>? After = TriedAny
				? (await ListAndCheckAsync(Mine))?.Select(Copy => Copy.Checked).ToList()
				: Before;
			List<BurnedKeyEntry> Done = [];

			if (After is not null)
			{
				for (int i = 0; i < Seen.Count; i++)
				{
					BurnedKeyEntry Entry = BurnedKeyRules.SeenIn(After, Seen[i]);
					Seen[i] = Entry;

					bool LongEnough = BurnedKeyRules.KeptLongEnough(Entry.ReportedUtc, DateTime.UtcNow);
					bool MayDrop = BurnedKeyRules.MayDrop(
						BurnedKeyRules.ReportedIsBlocked(After, Entry),
						BurnedKeyRules.ToBlock(After, Entry, PhoneCopies, ProtectedIds).Count,
						BurnedKeyRules.ShownEnded(After, Entry.SeenIds),
						BurnedKeyRules.HasUntrusted(After, Entry),
						LongEnough) || BurnedKeyRules.NeverReported(After, Entry, LongEnough);

					if (MayDrop)
						Done.Add(Entry);
					else
					{
						ServiceRef.LogService.LogInformational("IdBurnedKeyKept",
							new KeyValuePair<string, object?>("ReportedId", Entry.ReportedId),
							new KeyValuePair<string, object?>("SeenIds", Entry.SeenIds.Count));
					}
				}
			}

			await ChangeListAsync(Entries => BurnedKeyList.Apply(Entries, Seen, Done));
		}

		/// <summary>
		/// Changes the kept list under the list lock: reads it, changes it and writes it back. When it can't be read, nothing
		/// is written, so no earlier key is lost.
		/// </summary>
		/// <param name="Change">Makes the new list from the stored one.</param>
		/// <returns>A task that completes when the list is changed, or could not be.</returns>
		private static async Task ChangeListAsync(Func<IReadOnlyList<BurnedKeyEntry>, IReadOnlyList<BurnedKeyEntry>> Change)
		{
			await listLock.WaitAsync();

			try
			{
				(bool Read, IReadOnlyList<BurnedKeyEntry> Entries) = await ReadAsync();
				if (Read)
					await WriteAsync(Change(Entries));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.ChangeBurnedKeys"));
			}
			finally
			{
				listLock.Release();
			}
		}

		/// <summary>
		/// Makes new keys when the phone still signs with a burned key, as when the app stopped between the report and making
		/// new keys, or the answer to the report was lost. Only a key whose reported ID the list shows reported, in a copy that
		/// can be trusted, counts. The phone's keys are tested against any copy signed with that key, the phone's own or a
		/// trusted listed one, so it works whatever ID the profile holds.
		/// </summary>
		/// <param name="Entries">The burned keys of the account in use.</param>
		/// <param name="Listed">The user's IDs, as the server listed them, each with what its check found.</param>
		/// <returns>A task that completes when new keys are made, or none were needed.</returns>
		private static async Task RenewBurnedKeysAsync(IReadOnlyList<BurnedKeyEntry> Entries,
			IReadOnlyList<(LegalIdentity Identity, CheckedOwnId Checked)> Listed)
		{
			try
			{
				List<CheckedOwnId> Checked = Listed.Select(Copy => Copy.Checked).ToList();

				foreach (BurnedKeyEntry Entry in Entries)
				{
					if (!BurnedKeyRules.ReportedIsBlocked(Checked, Entry))
						continue;

					IEnumerable<LegalIdentity> Candidates = new[] { ServiceRef.TagProfile.LegalIdentity, ServiceRef.TagProfile.IdentityApplication }
						.OfType<LegalIdentity>()
						.Concat(Listed.Where(Copy => Copy.Checked.IsTrusted).Select(Copy => Copy.Identity))
						.Where(Copy => string.Equals(OwnIdReading.KeyTextOf(Copy.ClientPubKey), Entry.Key, StringComparison.Ordinal));

					// The same lock as the check before signing, so the two never both make new keys.
					await signLock.WaitAsync();

					try
					{
						foreach (LegalIdentity Candidate in Candidates)
						{
							if (!await ServiceRef.XmppService.CanSignWithCurrentKeysAsync(Candidate))
								continue;

							ServiceRef.LogService.LogWarning("IdBurnedKeyRenewed", new KeyValuePair<string, object?>("IdentityId", Candidate.Id));
							await ServiceRef.XmppService.GenerateNewKeys();
							return;
						}
					}
					finally
					{
						signLock.Release();
					}
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.RenewBurnedKeys"));
			}
		}

		/// <summary>
		/// Reads the user's IDs from the server, and checks the copies that matter to the kept keys.
		/// </summary>
		/// <param name="Entries">The burned keys of the account in use.</param>
		/// <returns>Each listed copy, with what its check found, or null when the list could not be read.</returns>
		private static async Task<IReadOnlyList<(LegalIdentity Identity, CheckedOwnId Checked)>?> ListAndCheckAsync(
			IReadOnlyList<BurnedKeyEntry> Entries)
		{
			(bool Listed, LegalIdentity[]? Identities) = await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.GetLegalIdentities(), displayAlert: false);

			if (!Listed || Identities is null)
				return null;

			IReadOnlySet<string> Duplicates = OwnIdRules.DuplicateIds(Identities.Select(Item => Item.Id));
			string? Address = OwnIdReading.OwnAddress();
			List<(LegalIdentity Identity, CheckedOwnId Checked)> Result = [];

			foreach (LegalIdentity Identity in Identities)
			{
				if (string.IsNullOrWhiteSpace(Identity.Id))
					continue;

				OwnIdFacts Facts = OwnIdReading.FactsOf(Identity);
				bool Matters = BurnedKeyRules.Matters(Facts, Entries);
				bool IsDuplicate = Duplicates.Contains(Facts.Id.Trim());
				bool IsOwnAddress = AttachedIdRules.IsOwnedBy(Identity.GetJid(), Address);
				bool SignaturesChecked = false;

				// The signatures are only checked for a copy that could be trusted otherwise.
				if (BurnedKeyRules.IsTrusted(Matters, IsDuplicate, IsOwnAddress, true))
				{
					(IdCheck Signatures, DateTime _) = await ReceivedIdCheck.CheckAsync(Identity);
					SignaturesChecked = Signatures == IdCheck.Checked;
				}

				Result.Add((Identity, new CheckedOwnId(Facts, BurnedKeyRules.IsTrusted(Matters, IsDuplicate, IsOwnAddress, SignaturesChecked))));
			}

			return Result;
		}

		/// <summary>
		/// Blocks one ID on the server. The answer only tells if the pass tries the ID again; whether the key is let go is
		/// decided on a list read afterwards.
		/// </summary>
		/// <param name="IdentityId">The ID's number.</param>
		/// <returns>A task that completes when the block was asked for.</returns>
		private static async Task BlockAsync(string IdentityId)
		{
			// Blocking is the user's own act, so the server's update is not stored as news. The server blocks an approved ID
			// and turns down one that waits for approval, so both answers are kept quiet.
			IDisposable Quiet = OwnIdNotifications.IgnoreFor(IdentityId, IdentityState.Compromised);
			IDisposable QuietTurnedDown = OwnIdNotifications.IgnoreFor(IdentityId, IdentityState.Rejected);

			(bool Answered, (bool Gone, LegalIdentity? Answer)) = await ServiceRef.NetworkService.TryRequest<(bool Gone, LegalIdentity? Answer)>(
				async () =>
				{
					try
					{
						return (false, await ServiceRef.XmppService.CompromiseLegalIdentity(IdentityId));
					}
					catch (ItemNotFoundException)
					{
						return (true, null);
					}
					catch (ForbiddenException)
					{
						return (true, null);
					}
				}, displayAlert: false);

			bool SignaturesValid = false;
			if (Answered && !Gone && Answer is not null)
			{
				(IdCheck Signatures, DateTime _) = await ReceivedIdCheck.CheckAsync(Answer);
				SignaturesValid = Signatures == IdCheck.Checked;
			}

			IdCardIdentityStatus AnsweredStatus = Answer is null ? IdCardIdentityStatus.None : OwnIdReading.StatusOf(Answer.State);
			bool Done = Answered && BurnedKeyRules.BlockDone(Gone, IdentityId, Answer?.Id, AnsweredStatus, SignaturesValid);

			// The filter stays only while the server's update of a newly blocked ID may still arrive.
			if (!Done || Gone)
			{
				Quiet.Dispose();
				QuietTurnedDown.Dispose();
			}

			if (!Done)
			{
				ServiceRef.LogService.LogWarning("IdBurnedKeyBlockPending",
					new KeyValuePair<string, object?>("IdentityId", IdentityId),
					new KeyValuePair<string, object?>("State", AnsweredStatus.ToString()));
			}
		}

		/// <summary>
		/// Gets the numbers of the IDs the phone keeps as an application: the profile's application, and every reserved
		/// preview ID. They are never blocked.
		/// </summary>
		/// <returns>The numbers, or null when the stored applications can't be read, so nothing is blocked in this pass.</returns>
		private static async Task<IReadOnlyList<string>?> ProtectedIdsAsync()
		{
			List<string> Ids = [];

			string? ApplicationId = ServiceRef.TagProfile.IdentityApplication?.Id;
			if (!string.IsNullOrWhiteSpace(ApplicationId))
				Ids.Add(ApplicationId);

			try
			{
				foreach (KycReference Reference in await Database.Find<KycReference>())
				{
					if (!string.IsNullOrWhiteSpace(Reference.ReservedPreviewIdentityId))
						Ids.Add(Reference.ReservedPreviewIdentityId);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.ReadProtectedIds"));
				return null;
			}

			return Ids;
		}

		/// <summary>
		/// Gets the phone's own copies of the user's IDs, the ID in use and the application, with the key of each.
		/// </summary>
		/// <returns>The numbers of the copies, with their keys as text.</returns>
		private static IReadOnlyList<KeyValuePair<string, string?>> PhoneCopiesOf()
		{
			List<KeyValuePair<string, string?>> Copies = [];

			foreach (LegalIdentity? Copy in new[] { ServiceRef.TagProfile.LegalIdentity, ServiceRef.TagProfile.IdentityApplication })
			{
				if (Copy is not null && !string.IsNullOrWhiteSpace(Copy.Id))
					Copies.Add(new KeyValuePair<string, string?>(Copy.Id, OwnIdReading.KeyTextOf(Copy.ClientPubKey)));
			}

			return Copies;
		}

		/// <summary>
		/// Reads the kept keys.
		/// </summary>
		/// <returns>If they could be read, and the keys.</returns>
		private static async Task<(bool Read, IReadOnlyList<BurnedKeyEntry> Entries)> ReadAsync()
		{
			try
			{
				return (true, BurnedKeyList.Parse(await RuntimeSettings.GetAsync(settingKey, string.Empty)));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.ReadBurnedKeys"));
				return (false, Array.Empty<BurnedKeyEntry>());
			}
		}

		/// <summary>
		/// Keeps the keys.
		/// </summary>
		/// <param name="Entries">The keys.</param>
		/// <returns>A task that completes when the keys are kept, or could not be.</returns>
		private static async Task WriteAsync(IEnumerable<BurnedKeyEntry> Entries)
		{
			try
			{
				await RuntimeSettings.SetAsync(settingKey, BurnedKeyList.Format(Entries));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "Identity.KeepBurnedKeys"));
			}
		}
	}
}
