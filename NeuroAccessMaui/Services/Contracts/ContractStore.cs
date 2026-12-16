using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Services.Contacts;
using Waher.Events;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Persistence.Filters;
using Waher.Runtime.Settings;

namespace NeuroAccessMaui.Services.Contracts
{
	/// <summary>
	/// The only writer of stored contracts (<see cref="ContractReference"/> rows).
	/// </summary>
	internal class ContractStore : IContractStore
	{
		private readonly ConcurrentDictionary<string, SemaphoreSlim> locks = new(StringComparer.OrdinalIgnoreCase);
		private readonly Lazy<Task> listMigration;

		/// <summary>
		/// The only writer of stored contracts (<see cref="ContractReference"/> rows).
		/// </summary>
		public ContractStore()
		{
			this.listMigration = new(() => Task.Run(this.MigrateListAsync));
		}

		/// <inheritdoc/>
		public event EventHandlerAsync<ContractChangedEventArgs>? ContractChanged;

		/// <inheritdoc/>
		public async Task<ContractReference?> GetAsync(CaseInsensitiveString ContractId)
		{
			if (string.IsNullOrEmpty(ContractId?.Value))
				return null;

			return await Database.FindFirstIgnoreRest<ContractReference>(new FilterFieldEqualTo("ContractId", ContractId));
		}

		/// <inheritdoc/>
		public Task<ContractReference> UpsertAsync(Contract Contract, ContractOrigin Origin)
		{
			return this.UpsertAsync(Contract, Origin, false);
		}

		/// <inheritdoc/>
		public async Task<ContractReference> UpsertAsync(Contract Contract, ContractOrigin Origin, bool IsCreator)
		{
			CaseInsensitiveString ContractId = Contract.ContractId;
			ContractReference? Ref;
			bool IsNew;

			SemaphoreSlim Lock = this.GetLock(ContractId);
			await Lock.WaitAsync();
			try
			{
				Ref = await Database.FindFirstDeleteRest<ContractReference>(new FilterFieldEqualTo("ContractId", ContractId));
				IsNew = Ref is null;
				Ref ??= new ContractReference()
				{
					ContractId = ContractId
				};

				await Ref.SetContract(Contract);

				if (IsCreator || Origin == ContractOrigin.Created)
					Ref.IsCreator = true;

				if (Contract.State != ContractState.Deleted)
					Ref.IsDeletedOnServer = false;

				await ComputeDerivedFieldsAsync(Ref, Contract);

				switch (Origin)
				{
					case ContractOrigin.Created:
					case ContractOrigin.Signed:
					case ContractOrigin.Opened:
						MarkAsViewed(Ref);
						break;

					case ContractOrigin.Synced:
						if (Ref.LastViewed == DateTime.MinValue)
							Ref.LastViewed = Ref.LastChanged;
						break;
				}

				if (IsNew)
					await Database.Insert(Ref);
				else
					await Database.Update(Ref);
			}
			finally
			{
				Lock.Release();
			}

			ServiceRef.TagProfile.CheckContractReference(Ref);
			await this.RaiseAsync(new ContractChangedEventArgs(ContractId, IsNew ? ContractChangeKind.Added : ContractChangeKind.Updated, Ref, Contract));

			return Ref;
		}

		/// <inheritdoc/>
		public async Task<ContractReference> RecordInvitationAsync(ContractInvitation Invitation, Contract? Contract)
		{
			CaseInsensitiveString ContractId = Invitation.ContractId;
			ContractReference? Ref;
			bool IsNew;

			SemaphoreSlim Lock = this.GetLock(ContractId);
			await Lock.WaitAsync();
			try
			{
				Ref = await Database.FindFirstDeleteRest<ContractReference>(new FilterFieldEqualTo("ContractId", ContractId));
				IsNew = Ref is null;
				Ref ??= new ContractReference()
				{
					ContractId = ContractId,
					Created = Invitation.ReceivedAt,
					Updated = Invitation.ReceivedAt
				};

				if (Contract is not null)
					await Ref.SetContract(Contract);

				Ref.InvitedBy = Invitation.FromBareJid;
				Ref.InvitedRole = Invitation.Role;
				Ref.InvitationMessage = Invitation.Message;
				Ref.InvitedAt = Invitation.ReceivedAt;

				if (!Ref.ContractLoaded && !string.IsNullOrEmpty(Invitation.FromBareJid))
					Ref.Name = await ContactInfo.GetFriendlyName(Invitation.FromBareJid);

				await ComputeDerivedFieldsAsync(Ref, Contract ?? await Ref.GetContract());

				if (IsNew)
					await Database.Insert(Ref);
				else
					await Database.Update(Ref);
			}
			finally
			{
				Lock.Release();
			}

			ServiceRef.TagProfile.CheckContractReference(Ref);
			await this.RaiseAsync(new ContractChangedEventArgs(ContractId, IsNew ? ContractChangeKind.Added : ContractChangeKind.Updated, Ref, Contract));

			return Ref;
		}

		/// <inheritdoc/>
		public async Task MarkDeletedAsync(CaseInsensitiveString ContractId)
		{
			ContractReference? Kept = null;

			SemaphoreSlim Lock = this.GetLock(ContractId);
			await Lock.WaitAsync();
			try
			{
				ContractReference? Ref = await Database.FindFirstDeleteRest<ContractReference>(new FilterFieldEqualTo("ContractId", ContractId));

				if (Ref is not null)
				{
					if (Ref.IsDeletedOnServer)
						Kept = Ref;
					else if (await KeepDeletedCopyAsync(Ref))
					{
						Ref.IsDeletedOnServer = true;
						Ref.State = ContractState.Deleted;
						Ref.ListGroup = ContractListGroup.Ended;
						Ref.SearchText ??= BuildSearchText(Ref);
						Ref.LastChanged = Max(Ref.LastChanged, DateTime.UtcNow);
						await Database.Update(Ref);
						Kept = Ref;
					}
					else
						await Database.Delete(Ref);
				}
			}
			finally
			{
				Lock.Release();
			}

			await this.RaiseAsync(new ContractChangedEventArgs(ContractId, ContractChangeKind.Deleted, Kept, null));
		}

		/// <summary>
		/// Older copies have no signature flag. Check their XML under the write lock even if deletion arrives before
		/// the first list query. Keep an unreadable copy without claiming the user signed it.
		/// </summary>
		/// <param name="Ref">The stored row.</param>
		/// <returns>Whether to keep a read-only copy.</returns>
		private static async Task<bool> KeepDeletedCopyAsync(ContractReference Ref)
		{
			if (Ref.HasSigned)
				return true;

			if (!Ref.ContractLoaded && string.IsNullOrEmpty(Ref.ContractXml))
				return false;

			try
			{
				Contract? Saved = await Ref.ReadLocalAsync();
				bool? Signed = StoredContractRules.SignedByUser(
					Saved?.ClientSignatures?.Select(Signature => (Signature.LegalId, Signature.BareJid)),
					ServiceRef.TagProfile.LegalIdentity?.Id, GetMyBareJid());
				Ref.HasSigned = Signed is true;
				return Signed is not false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return true;
			}
		}

		/// <inheritdoc/>
		public async Task RemoveAsync(CaseInsensitiveString ContractId)
		{
			SemaphoreSlim Lock = this.GetLock(ContractId);
			await Lock.WaitAsync();
			try
			{
				await Database.FindDelete<ContractReference>(new FilterFieldEqualTo("ContractId", ContractId));
			}
			finally
			{
				Lock.Release();
			}

			await this.RaiseAsync(new ContractChangedEventArgs(ContractId, ContractChangeKind.Removed, null, null));
		}

		/// <inheritdoc/>
		public async Task MarkViewedAsync(CaseInsensitiveString ContractId)
		{
			ContractReference? Ref;

			SemaphoreSlim Lock = this.GetLock(ContractId);
			await Lock.WaitAsync();
			try
			{
				Ref = await Database.FindFirstDeleteRest<ContractReference>(new FilterFieldEqualTo("ContractId", ContractId));
				if (Ref is null || !Ref.IsUnread)
					return;

				MarkAsViewed(Ref);
				await Database.Update(Ref);
			}
			finally
			{
				Lock.Release();
			}

			await this.RaiseAsync(new ContractChangedEventArgs(ContractId, ContractChangeKind.Viewed, Ref, null));
		}

		/// <inheritdoc/>
		public Task<bool> RecomputeAsync(CaseInsensitiveString ContractId, bool IsCreator)
		{
			return this.RecomputeAsync(ContractId, IsCreator, false);
		}

		private async Task<bool> RecomputeAsync(CaseInsensitiveString ContractId, bool IsCreator, bool Migrating)
		{
			ContractReference? Ref;

			SemaphoreSlim Lock = this.GetLock(ContractId);
			await Lock.WaitAsync();
			try
			{
				Ref = Migrating ? await this.GetAsync(ContractId) :
					await Database.FindFirstDeleteRest<ContractReference>(new FilterFieldEqualTo("ContractId", ContractId));
				if (Ref is null || (Migrating && !NeedsListFields(Ref)))
					return false;

				Contract? Saved;
				try
				{
					Saved = await Ref.ReadLocalAsync();
					if (Saved is null && Ref.ContractLoaded)
						throw new InvalidDataException("Unable to read the stored contract.");
				}
				catch (Exception Ex) when (!Migrating)
				{
					ServiceRef.LogService.LogException(Ex);
					return false;
				}

				string Before = DerivedFieldsSnapshot(Ref);

				if (IsCreator)
					Ref.IsCreator = true;

				await ComputeDerivedFieldsAsync(Ref, Saved, Migrating);

				if (Ref.LastViewed == DateTime.MinValue)
					Ref.LastViewed = Ref.LastChanged;

				if (DerivedFieldsSnapshot(Ref) == Before)
					return false;

				await Database.Update(Ref);
			}
			finally
			{
				Lock.Release();
			}

			// List queries wait for the migration. A change handler querying the list here would wait for itself.
			if (!Migrating)
				await this.RaiseAsync(new ContractChangedEventArgs(ContractId, ContractChangeKind.Updated, Ref, null));

			return true;
		}

		// Every indexed row includes at least the contract ID in its search text.
		private static bool NeedsListFields(ContractReference Ref)
		{
			return Ref.ContractLoaded && !Ref.IsDeletedOnServer && string.IsNullOrEmpty(Ref.SearchText);
		}

		/// <summary>
		/// Walks the contract ID index in small batches so saved XML does not accumulate in memory. The cursor stays
		/// valid when a concurrent sync adds or removes a row or changes its list group.
		/// </summary>
		/// <returns>The IDs of copies that still need list fields.</returns>
		private static async System.Collections.Generic.IAsyncEnumerable<CaseInsensitiveString> GetUnindexedIdsAsync()
		{
			const int BatchSize = 32;
			CaseInsensitiveString LastId = CaseInsensitiveString.Empty;
			while (true)
			{
				IEnumerable<ContractReference> Rows = await Database.Find<ContractReference>(0, BatchSize,
					new FilterFieldGreaterThan(nameof(ContractReference.ContractId), LastId), nameof(ContractReference.ContractId));
				int Count = 0;
				foreach (ContractReference Row in Rows)
				{
					if (Row.ContractId is null)
						continue;

					LastId = Row.ContractId;
					Count++;
					if (NeedsListFields(Row))
						yield return LastId;
				}

				if (Count < BatchSize)
					yield break;
			}
		}

		/// <summary>
		/// Backfills older copies once, before the first filtered query. Recheck each row under its write lock in case
		/// a sync has already updated it. A damaged copy can be retried on the next launch without hiding other rows.
		/// </summary>
		/// <returns>A task that completes when the stored copies have been checked.</returns>
		private async Task MigrateListAsync()
		{
			const string CompletedKey = "Contracts.ListFieldsPopulated";
			try
			{
				if (await RuntimeSettings.GetAsync(CompletedKey, false))
					return;

				bool Completed = true;
				await foreach (CaseInsensitiveString ContractId in GetUnindexedIdsAsync())
				{
					try
					{
						await this.RecomputeAsync(ContractId, false, true);
					}
					catch (Exception Ex)
					{
						Completed = false;
						ServiceRef.LogService.LogException(Ex);
					}
				}

				if (Completed)
					await RuntimeSettings.SetAsync(CompletedKey, true);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		public async Task<IReadOnlyList<ContractReference>> QueryAsync(ContractListQuery Query)
		{
			if (ServiceRef.TagProfile.LegalIdentity is not null)
				await this.listMigration.Value;

			List<Filter> Filters =
			[
				new FilterFieldEqualTo("IsTemplate", Query.IsTemplate)
			];

			if (Query.Group.HasValue)
				Filters.Add(new FilterFieldEqualTo("ListGroup", Query.Group.Value));

			if (Query.IsTokenCreationTemplate.HasValue)
				Filters.Add(new FilterFieldEqualTo("IsTokenCreationTemplate", Query.IsTokenCreationTemplate.Value));

			if (Query.IsTemplate)
				Filters.Add(new FilterFieldEqualTo("ContractLoaded", true));

			string? SearchText = Query.SearchText?.Trim();
			if (!string.IsNullOrEmpty(SearchText))
				Filters.Add(new FilterFieldLikeRegEx("SearchText", ".*" + Regex.Escape(SearchText.ToLowerInvariant()) + ".*"));

			Filter Filter = Filters.Count == 1 ? Filters[0] : new FilterAnd([.. Filters]);

			IEnumerable<ContractReference> Rows = await Database.Find<ContractReference>(Query.Offset, Query.MaxCount, Filter, "-LastChanged");
			return [.. Rows];
		}

		/// <inheritdoc/>
		public async Task<IReadOnlyList<ContractReference>> GetAllContractsAsync()
		{
			IEnumerable<ContractReference> Rows = await Database.Find<ContractReference>(new FilterFieldEqualTo("IsTemplate", false));
			return [.. Rows];
		}

		/// <inheritdoc/>
		public Task RaiseSyncCompletedAsync()
		{
			return this.RaiseAsync(new ContractChangedEventArgs(null, ContractChangeKind.SyncCompleted, null, null));
		}

		private SemaphoreSlim GetLock(CaseInsensitiveString ContractId)
		{
			return this.locks.GetOrAdd(ContractId?.Value ?? string.Empty, _ => new SemaphoreSlim(1, 1));
		}

		private async Task RaiseAsync(ContractChangedEventArgs e)
		{
			try
			{
				await this.ContractChanged.Raise(this, e);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private static void MarkAsViewed(ContractReference Ref)
		{
			DateTime UtcNow = DateTime.UtcNow;
			Ref.LastViewed = Ref.LastChanged > UtcNow ? Ref.LastChanged : UtcNow;
		}

		private static string? GetMyBareJid()
		{
			string Address = ServiceRef.XmppService.BareJid;
			return string.IsNullOrEmpty(Address) ? ServiceRef.TagProfile.LegalIdentity?.GetJid() : Address;
		}

		/// <summary>
		/// Computes the fields that are derived from the contract and the user's identity.
		/// </summary>
		/// <param name="Ref">The row to update.</param>
		/// <param name="Contract">The contract, if the row has one.</param>
		/// <param name="LocalOnly">Use only saved names when rebuilding the list offline.</param>
		/// <returns>A task that completes when the row has been populated.</returns>
		private static async Task ComputeDerivedFieldsAsync(ContractReference Ref, Contract? Contract, bool LocalOnly = false)
		{
			string? MyLegalId = ServiceRef.TagProfile.LegalIdentity?.Id;
			string? MyBareJid = GetMyBareJid();
			SortedSet<string> MyLegalIds = new(StringComparer.OrdinalIgnoreCase);
			SortedSet<string> MyRoles = new(StringComparer.OrdinalIgnoreCase);
			bool HasSigned = false;
			DateTime LastChanged = Max(ToUtc(Ref.Created), ToUtc(Ref.Updated));

			if (Contract is not null)
			{
				Ref.SignBefore = Contract.SignBefore;
				Ref.CanActAsTemplate = Contract.CanActAsTemplate;

				if (Contract.ClientSignatures is not null)
				{
					foreach (ClientSignature Signature in Contract.ClientSignatures)
					{
						if (StoredContractRules.IsMySignature(Signature.LegalId, Signature.BareJid, MyLegalId, MyBareJid))
						{
							HasSigned = true;
							MyLegalIds.Add(Signature.LegalId);
							MyRoles.Add(Signature.Role);
						}

						LastChanged = Max(LastChanged, ToUtc(Signature.Timestamp));
					}
				}

				if (!string.IsNullOrEmpty(MyLegalId))
					MyLegalIds.Add(MyLegalId);

				if (Contract.Parts is not null)
				{
					foreach (Part Part in Contract.Parts)
					{
						if (MyLegalIds.Contains(Part.LegalId))
							MyRoles.Add(Part.Role);
					}
				}

				MyLegalIds.RemoveWhere(Id => !IsListed(Contract, Id));
			}

			if (Ref.InvitedAt.HasValue)
				LastChanged = Max(LastChanged, ToUtc(Ref.InvitedAt.Value));

			Ref.MyLegalIds = [.. MyLegalIds];
			Ref.MyRoles = [.. MyRoles];
			Ref.HasSigned = HasSigned;
			Ref.LastChanged = LastChanged;
			Ref.PartyNames = Contract is null ? Ref.Name : await GetPartyNamesAsync(Contract, MyLegalId, MyBareJid, LocalOnly);
			Ref.SearchText = BuildSearchText(Ref);
			Ref.ListGroup = GetListGroup(Ref, Contract, MyLegalId, DateTime.UtcNow);
		}

		private static bool IsListed(Contract Contract, string LegalId)
		{
			if (Contract.ClientSignatures?.Any(Signature => string.Equals(Signature.LegalId, LegalId, StringComparison.OrdinalIgnoreCase)) == true)
				return true;

			return Contract.Parts?.Any(Part => string.Equals(Part.LegalId, LegalId, StringComparison.OrdinalIgnoreCase)) == true;
		}

		/// <summary>
		/// Gets the display names of the other parties: listed parts and signatories that aren't the user.
		/// </summary>
		private static async Task<string> GetPartyNamesAsync(Contract Contract, string? MyLegalId, string? MyBareJid, bool LocalOnly)
		{
			List<string> LegalIds = [];

			if (Contract.Parts is not null)
			{
				foreach (Part Part in Contract.Parts)
					LegalIds.Add(Part.LegalId);
			}

			if (Contract.ClientSignatures is not null)
			{
				foreach (ClientSignature Signature in Contract.ClientSignatures)
				{
					if (!string.IsNullOrEmpty(MyBareJid) && string.Equals(Signature.BareJid, MyBareJid, StringComparison.OrdinalIgnoreCase))
						LegalIds.RemoveAll(Id => string.Equals(Id, Signature.LegalId, StringComparison.OrdinalIgnoreCase));
					else if (!LegalIds.Contains(Signature.LegalId, StringComparer.OrdinalIgnoreCase))
						LegalIds.Add(Signature.LegalId);
				}
			}

			StringBuilder? Names = null;
			HashSet<string> Seen = new(StringComparer.OrdinalIgnoreCase);

			foreach (string LegalId in LegalIds)
			{
				if (string.IsNullOrEmpty(LegalId) || string.Equals(LegalId, MyLegalId, StringComparison.OrdinalIgnoreCase))
					continue;

				string Name = LocalOnly
					? await ContactStore.TryGetNameAsync(LegalId) ?? (await ContactInfo.FindByLegalId(LegalId))?.FriendlyName ?? LegalId
					: await ContactInfo.GetFriendlyName(LegalId);
				if (!Seen.Add(Name))
					continue;

				if (Names is null)
					Names = new StringBuilder(Name);
				else
				{
					Names.Append(", ");
					Names.Append(Name);
				}
			}

			return Names?.ToString() ?? string.Empty;
		}

		private static string BuildSearchText(ContractReference Ref)
		{
			StringBuilder Text = new();

			foreach (string? Value in new string?[] { Ref.Category, Ref.Name, Ref.PartyNames, Ref.ContractId?.Value })
			{
				if (string.IsNullOrEmpty(Value))
					continue;

				if (Text.Length > 0)
					Text.Append(' ');

				Text.Append(Value);
			}

			return Text.ToString().ToLowerInvariant();
		}

		/// <summary>
		/// Decides the group a contract is listed under. The rules are applied in order: Ended, NeedsAction, Signed, InProgress.
		/// </summary>
		private static ContractListGroup GetListGroup(ContractReference Ref, Contract? Contract, string? MyLegalId, DateTime UtcNow)
		{
			if (Ref.IsDeletedOnServer)
				return ContractListGroup.Ended;

			if (!Ref.ContractLoaded || Contract is null)
				return Ref.HasOpenInvitation ? ContractListGroup.NeedsAction : ContractListGroup.InProgress;

			switch (Ref.State)
			{
				case ContractState.Obsoleted:
				case ContractState.Failed:
				case ContractState.Rejected:
				case ContractState.Deleted:
					return ContractListGroup.Ended;

				case ContractState.Signed:
					if (Contract.To != DateTime.MaxValue && ToUtc(Contract.To) < UtcNow)
						return ContractListGroup.Ended;
					break;

				default:
					if (Ref.SignBefore.HasValue && ToUtc(Ref.SignBefore.Value) < UtcNow)
						return ContractListGroup.Ended;
					break;
			}

			if (Ref.HasOpenInvitation)
				return ContractListGroup.NeedsAction;

			if (!Ref.HasSigned &&
				(Ref.State is ContractState.Approved or ContractState.BeingSigned) &&
				ContractActionRules.CanSign(Contract, MyLegalId, UtcNow))
			{
				return ContractListGroup.NeedsAction;
			}

			if (Ref.State == ContractState.Signed)
				return ContractListGroup.Signed;

			return ContractListGroup.InProgress;
		}

		private static string DerivedFieldsSnapshot(ContractReference Ref)
		{
			return string.Join('\u001f',
				Ref.IsCreator,
				Ref.HasSigned,
				Ref.SignBefore?.Ticks,
				Ref.CanActAsTemplate,
				Ref.ListGroup,
				Ref.LastChanged.Ticks,
				Ref.LastViewed.Ticks,
				Ref.PartyNames,
				Ref.SearchText,
				string.Join(',', Ref.MyLegalIds ?? []),
				string.Join(',', Ref.MyRoles ?? []));
		}

		private static DateTime ToUtc(DateTime Value)
		{
			return Value.Kind switch
			{
				DateTimeKind.Utc => Value,
				DateTimeKind.Local => Value.ToUniversalTime(),
				_ => DateTime.SpecifyKind(Value, DateTimeKind.Utc)
			};
		}

		private static DateTime Max(DateTime A, DateTime B)
		{
			return A > B ? A : B;
		}
	}
}
