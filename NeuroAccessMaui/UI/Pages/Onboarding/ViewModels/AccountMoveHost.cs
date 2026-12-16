using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NeuroAccessMaui.Services;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// What <see cref="AccountMoveRunner"/> needs, from the profile, this phone's keys and the XMPP service, to move the account
	/// an old phone's code brings.
	/// </summary>
	/// <param name="Context">What the old phone's code brings: the account, its password, its provider and its keys.</param>
	internal sealed class AccountMoveHost(OnboardingTransferContext Context) : IAccountMoveHost
	{
		private readonly OnboardingTransferContext context = Context;
		private AccountMoveBackup? backup;
		private string? movedBareJid;

		/// <inheritdoc/>
		public bool ProfileHoldsApprovedIdentity => ServiceRef.TagProfile.LegalIdentity?.State == IdentityState.Approved;

		/// <inheritdoc/>
		public bool ProfileHoldsMovedAccount =>
			string.Equals(ServiceRef.TagProfile.Account, this.context.AccountName, StringComparison.OrdinalIgnoreCase) &&
			string.Equals(ServiceRef.TagProfile.Domain, this.context.Domain, StringComparison.OrdinalIgnoreCase);

		/// <inheritdoc/>
		public string? CurrentDomain => ServiceRef.TagProfile.Domain;

		/// <inheritdoc/>
		public string TargetDomain => this.context.Domain;

		/// <inheritdoc/>
		public bool ServicesMissing => ServiceRef.TagProfile.NeedsUpdating();

		/// <inheritdoc/>
		public async Task SaveAsync()
		{
			this.backup = await AccountMoveBackup.SaveAsync();
		}

		/// <inheritdoc/>
		public async Task RestoreAsync()
		{
			if (this.backup is null)
				return;

			ServiceRef.LogService.LogInformational("Account move undone; the earlier state is put back.");
			await this.backup.RestoreAsync(this.movedBareJid);
		}

		/// <inheritdoc/>
		public Task SelectProviderAsync(bool ClearServices)
		{
			return ProviderSelection.SelectAsync(this.context.Domain, this.context.ApiKey, this.context.ApiSecret, ClearServices);
		}

		/// <inheritdoc/>
		public async Task ConnectAsync(Func<IAccountMoveSession, Task> Connected)
		{
			ServiceRef.LogService.LogInformational("Attempting transferred account connection.",
				new KeyValuePair<string, object?>("Account", this.context.AccountName),
				new KeyValuePair<string, object?>("Domain", this.context.Domain));

			string HostName;
			int PortNumber;
			bool IsIp;
			try
			{
				(HostName, PortNumber, IsIp) = await ServiceRef.NetworkService.LookupXmppHostnameAndPort(this.context.Domain);
			}
			catch (Exception Ex)
			{
				// The provider can't be found, so the account isn't reached.
				ServiceRef.LogService.LogException(Ex);
				return;
			}

			(bool Succeeded, string? ErrorMessage, string[]? _) = await ServiceRef.XmppService.TryConnectAndConnectToAccount(
				this.context.Domain,
				IsIp,
				HostName,
				PortNumber,
				this.context.AccountName,
				this.context.Password,
				this.context.PasswordMethod,
				Constants.LanguageCodes.Default,
				typeof(App).Assembly,
				async Client =>
				{
					this.movedBareJid = Client.BareJID;
					using AccountMoveSession Session = new(Client, this.context);
					await Connected(Session);
				});

			ServiceRef.LogService.LogInformational("Transferred account connection finished.",
				new KeyValuePair<string, object?>("Connected", Succeeded));
			if (!Succeeded && !string.IsNullOrEmpty(ErrorMessage))
				ServiceRef.LogService.LogWarning(ErrorMessage);
		}
	}
}
