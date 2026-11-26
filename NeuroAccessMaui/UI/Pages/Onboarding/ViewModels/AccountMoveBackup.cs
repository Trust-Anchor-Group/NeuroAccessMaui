using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Tag;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Persistence.Filters;
using Waher.Runtime.Settings;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// Everything a move of an account from an old phone can change on this phone, saved before the move so a failed move
	/// can put it back: the account and its password hash, the ID, the provider and its services, and this phone's keys.
	/// </summary>
	/// <remarks>
	/// It holds the password hash, the provider's key and secret, and this phone's private keys, so it is never logged or
	/// shown. It is a class, not a record, so nothing prints its fields.
	/// </remarks>
	internal sealed class AccountMoveBackup
	{
		/// <summary>
		/// Where the contracts client keeps this phone's keys among the runtime settings. The app gives its contracts clients no
		/// instance name, so the main client and the one a move uses keep them in the same place.
		/// </summary>
		private static readonly string keySettingsPrefix = typeof(ContractsClient).FullName + ".";

		private string? account;
		private string? passwordHash;
		private string? passwordHashMethod;
		private bool passwordNeedsUpdate;
		private string? passwordCandidate;
		private string? domain;
		private bool defaultConnectivity;
		private string? apiKey;
		private string? apiSecret;
		private string? legalJid;
		private string? registryJid;
		private string? provisioningJid;
		private string? httpFileUploadJid;
		private long httpFileUploadMaxSize;
		private string? logJid;
		private string? eDalerJid;
		private string? neuroFeaturesJid;
		private string? pubSubJid;
		private string? trustProviderId;
		private bool supportsPushNotification;
		private LegalIdentity? legalIdentity;
		private Dictionary<string, object> keySettings = new();

		/// <summary>
		/// Saves everything a move can change.
		/// </summary>
		/// <returns>What was saved.</returns>
		public static async Task<AccountMoveBackup> SaveAsync()
		{
			ITagProfile Profile = ServiceRef.TagProfile;
			AccountMoveBackup Backup = new()
			{
				account = Profile.Account,
				passwordHash = Profile.XmppPasswordHash,
				passwordHashMethod = Profile.XmppPasswordHashMethod,
				passwordNeedsUpdate = Profile.GetXmppPasswordNeedsUpdating(),
				passwordCandidate = Profile.XmppPasswordCandidate,
				domain = Profile.Domain,
				defaultConnectivity = Profile.DefaultXmppConnectivity,
				apiKey = Profile.ApiKey,
				apiSecret = Profile.ApiSecret,
				legalJid = Profile.LegalJid,
				registryJid = Profile.RegistryJid,
				provisioningJid = Profile.ProvisioningJid,
				httpFileUploadJid = Profile.HttpFileUploadJid,
				httpFileUploadMaxSize = Profile.HttpFileUploadMaxSize,
				logJid = Profile.LogJid,
				eDalerJid = Profile.EDalerJid,
				neuroFeaturesJid = Profile.NeuroFeaturesJid,
				pubSubJid = Profile.PubSubJid,
				trustProviderId = Profile.TrustProviderId,
				supportsPushNotification = Profile.SupportsPushNotification,
				legalIdentity = Profile.LegalIdentity
			};

			Backup.keySettings = await RuntimeSettings.GetWhereKeyLikeAsync(keySettingsPrefix + "*", "*");
			return Backup;
		}

		/// <summary>
		/// Puts everything saved back, and removes the keys the move stored for the moved account. Each part is put back even
		/// when another fails.
		/// </summary>
		/// <param name="MovedBareJid">The moved account's address, or null when the move never connected to it.</param>
		/// <returns>A task that completes when everything is put back.</returns>
		public async Task RestoreAsync(string? MovedBareJid)
		{
			// The keys first, so nothing signs with the old phone's keys from here on.
			await TryAsync(this.RestoreKeysAsync);
			await TryAsync(() => this.RemoveMovedKeysAsync(MovedBareJid));
			await TryAsync(() =>
			{
				this.RestoreAccountAndProvider();
				return Task.CompletedTask;
			});
			await TryAsync(this.RestoreIdentityAsync);
		}

		/// <summary>
		/// Puts this phone's keys back as they were, and has the app's contracts client load them again.
		/// </summary>
		/// <returns>A task that completes when the keys are back.</returns>
		private async Task RestoreKeysAsync()
		{
			await RuntimeSettings.DeleteWhereKeyLikeAsync(keySettingsPrefix + "*", "*");

			foreach (KeyValuePair<string, object> Setting in this.keySettings)
			{
				switch (Setting.Value)
				{
					case string Text:
						await RuntimeSettings.SetAsync(Setting.Key, Text);
						break;

					case DateTime Time:
						await RuntimeSettings.SetAsync(Setting.Key, Time);
						break;
				}
			}

			try
			{
				await ServiceRef.XmppService.ContractsClient.LoadKeys(false);
			}
			catch (Exception Ex)
			{
				// Without a contracts client, the keys are loaded from the settings when one is made.
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Removes the keys the move stored for the moved account: the keys of its identities and its contracts.
		/// </summary>
		/// <param name="MovedBareJid">The moved account's address, or null.</param>
		/// <returns>A task that completes when they are removed.</returns>
		private async Task RemoveMovedKeysAsync(string? MovedBareJid)
		{
			if (string.IsNullOrEmpty(MovedBareJid))
				return;

			// The keys of the account on this phone are never removed, also not when the old phone's account is the same one.
			string SavedBareJid = string.IsNullOrEmpty(this.account) ? string.Empty : this.account + "@" + this.domain;
			if (string.Equals(MovedBareJid, SavedBareJid, StringComparison.OrdinalIgnoreCase))
				return;

			await Database.FindDelete<LegalIdentityState>(new FilterFieldEqualTo("BareJid", MovedBareJid));
			await Database.FindDelete<ContractSharedSecretState>(new FilterFieldEqualTo("BareJid", MovedBareJid));
		}

		/// <summary>
		/// Puts the account, its password hash and an unconfirmed new password, the provider and its services back in the profile.
		/// </summary>
		private void RestoreAccountAndProvider()
		{
			ITagProfile Profile = ServiceRef.TagProfile;

			if (!string.Equals(Profile.Account, this.account, StringComparison.Ordinal) ||
				!string.Equals(Profile.XmppPasswordHash, this.passwordHash, StringComparison.Ordinal))
			{
				if (string.IsNullOrEmpty(this.account))
					Profile.ClearAccount();
				else
					Profile.SetAccount(this.account, this.passwordHash ?? string.Empty, this.passwordHashMethod ?? string.Empty);
			}

			Profile.SetXmppPasswordNeedsUpdating(this.passwordNeedsUpdate);

			// After the account, since setting another account drops it. The server may already use it.
			Profile.SetXmppPasswordCandidate(this.passwordCandidate);

			// After the account, since setting an account clears the provider's key and secret.
			if (string.IsNullOrEmpty(this.domain))
				Profile.ClearDomain();
			else
				Profile.SetDomain(this.domain, this.defaultConnectivity, this.apiKey ?? string.Empty, this.apiSecret ?? string.Empty);

			Profile.LegalJid = this.legalJid;
			Profile.RegistryJid = this.registryJid;
			Profile.ProvisioningJid = this.provisioningJid;
			Profile.SetFileUploadParameters(this.httpFileUploadJid ?? string.Empty, this.httpFileUploadMaxSize);
			Profile.LogJid = this.logJid;
			Profile.EDalerJid = this.eDalerJid;
			Profile.NeuroFeaturesJid = this.neuroFeaturesJid;
			Profile.PubSubJid = this.pubSubJid;
			Profile.TrustProviderId = this.trustProviderId;
			Profile.SupportsPushNotification = this.supportsPushNotification;
		}

		/// <summary>
		/// Puts the ID back in the profile. When the provider approved the saved application meanwhile and the profile holds
		/// that approved ID, it is kept, so an approved ID is never moved back or removed.
		/// </summary>
		/// <returns>A task that completes when the ID is back.</returns>
		private async Task RestoreIdentityAsync()
		{
			LegalIdentity? Current = ServiceRef.TagProfile.LegalIdentity;

			if (Current is not null && this.legalIdentity is not null &&
				Current.State == IdentityState.Approved &&
				string.Equals(Current.Id, this.legalIdentity.Id, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}

			if (ReferenceEquals(Current, this.legalIdentity))
				return;

			await ServiceRef.TagProfile.SetLegalIdentity(this.legalIdentity, false);
		}

		/// <summary>
		/// Runs one part of putting things back, and logs it if it fails, so the other parts still run.
		/// </summary>
		/// <param name="Part">The part.</param>
		/// <returns>A task that completes when the part has run.</returns>
		private static async Task TryAsync(Func<Task> Part)
		{
			try
			{
				await Part();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
