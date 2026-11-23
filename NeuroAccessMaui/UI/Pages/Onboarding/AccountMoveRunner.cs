using System;
using System.Threading.Tasks;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Moves an account from an old phone to this one, so that it either ends with the moved account in the profile, or with
	/// everything on this phone as it was before.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can run it with fakes.</para>
	/// <para>The move never replaces an approved ID: the profile is checked when the move starts, after the account's
	/// identities are read, and just before the account is written. Before anything is changed, everything a move can change
	/// is saved: the account, its password hash, the ID, the provider and its services, and this phone's keys. A move to
	/// another provider clears the earlier provider's service addresses, so they are found again on the new provider. The
	/// account's identities are read before the old phone's keys are stored on this phone, since reading them needs no key.
	/// Writing the account into the profile is the last step that can fail the move; closing the account's other IDs after
	/// it can't. A move that ends any other way, or that leaves the profile without the moved account, is undone: everything
	/// saved is put back and the keys stored for the moved account are removed.</para>
	/// </remarks>
	public sealed class AccountMoveRunner
	{
		private bool providerChanged;
		private bool reached;
		private bool committed;
		private bool cleanupFailed;
		private AccountMoveOutcome? failure;

		/// <summary>
		/// What went wrong last in the latest move, as the error's type and message, or an empty string.
		/// </summary>
		public string LastError { get; private set; } = string.Empty;

		/// <summary>
		/// Moves the account.
		/// </summary>
		/// <param name="Host">The profile, this phone's keys, and the connection.</param>
		/// <returns>How the move ended.</returns>
		public async Task<AccountMoveOutcome> MoveAsync(IAccountMoveHost Host)
		{
			this.reached = false;
			this.committed = false;
			this.cleanupFailed = false;
			this.failure = null;
			this.LastError = string.Empty;

			// The profile may have changed since the user agreed: an approved ID that arrived meanwhile is never replaced.
			if (Host.ProfileHoldsApprovedIdentity)
				return AccountMoveOutcome.ApprovedIdKept;

			try
			{
				await Host.SaveAsync();
			}
			catch (Exception Ex)
			{
				// Nothing has been changed yet.
				this.Fail(Ex);
				return this.failure ?? AccountMoveOutcome.Failed;
			}

			this.providerChanged = !string.Equals(Host.CurrentDomain ?? string.Empty, Host.TargetDomain, StringComparison.OrdinalIgnoreCase);

			try
			{
				await Host.SelectProviderAsync(this.providerChanged);
				await Host.ConnectAsync(Session => this.ConnectedAsync(Host, Session));
			}
			catch (Exception Ex)
			{
				this.Fail(Ex);
			}

			if (this.committed && Host.ProfileHoldsMovedAccount)
				return this.cleanupFailed ? AccountMoveOutcome.MovedCleanupFailed : AccountMoveOutcome.Moved;

			try
			{
				await Host.RestoreAsync();
			}
			catch (Exception Ex)
			{
				this.LastError = Describe(Ex);
			}

			if (this.failure.HasValue)
				return this.failure.Value;

			return this.reached ? AccountMoveOutcome.Failed : AccountMoveOutcome.NotReached;
		}

		/// <summary>
		/// The steps of the move while connected to the moved account.
		/// </summary>
		/// <param name="Host">The profile, this phone's keys, and the connection.</param>
		/// <param name="Session">The steps, given the connection.</param>
		/// <returns>A task that completes when the steps are done. It never fails; how they ended is kept.</returns>
		private async Task ConnectedAsync(IAccountMoveHost Host, IAccountMoveSession Session)
		{
			this.reached = true;

			try
			{
				if (this.providerChanged || Host.ServicesMissing)
					await Session.DiscoverServicesAsync();

				await Session.ListIdentitiesAsync();
				if (this.StopsForApprovedId(Host))
					return;

				await Session.ImportKeysAsync();
				await Session.SelectIdentityAsync();
				if (this.StopsForApprovedId(Host))
					return;

				await Session.WriteAccountAsync();
				this.committed = true;
			}
			catch (Exception Ex)
			{
				this.Fail(Ex);
				return;
			}

			// The account is moved. Closing its other IDs is tidying up, and doesn't undo the move when it fails.
			foreach (string IdentityId in Session.IdentitiesToObsolete)
			{
				try
				{
					await Session.ObsoleteAsync(IdentityId);
				}
				catch (Exception Ex)
				{
					this.cleanupFailed = true;
					this.LastError = Describe(Ex);
				}
			}
		}

		/// <summary>
		/// Stops the move when the profile has got an approved ID, which a move never replaces.
		/// </summary>
		/// <param name="Host">The profile.</param>
		/// <returns>If the move stops.</returns>
		private bool StopsForApprovedId(IAccountMoveHost Host)
		{
			if (!Host.ProfileHoldsApprovedIdentity)
				return false;

			this.failure ??= AccountMoveOutcome.ApprovedIdKept;
			return true;
		}

		/// <summary>
		/// Keeps how the move failed, the first failure counting.
		/// </summary>
		/// <param name="Ex">What went wrong.</param>
		private void Fail(Exception Ex)
		{
			this.LastError = Describe(Ex);
			this.failure ??= Ex switch
			{
				AccountMoveRefusedException => AccountMoveOutcome.Refused,
				TimeoutException or OperationCanceledException => AccountMoveOutcome.TimedOut,
				_ => AccountMoveOutcome.Failed
			};
		}

		/// <summary>
		/// Describes an error by its type and message, for the log.
		/// </summary>
		/// <param name="Ex">The error.</param>
		/// <returns>The description.</returns>
		private static string Describe(Exception Ex)
		{
			return Ex.GetType().Name + ": " + Ex.Message;
		}
	}
}
