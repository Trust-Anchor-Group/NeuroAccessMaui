using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Notification;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// What <see cref="IdentitySetupRunner"/> needs, from the profile, the step and the XMPP service, for one attempt to set
	/// up the basic ID.
	/// </summary>
	/// <param name="Properties">The properties of the application: the confirmed phone number, email address and country.</param>
	/// <param name="IsStepShownCheck">Tells if the step still shows.</param>
	/// <param name="Restarted">Tells the step that a new application is sent instead of the one sent before.</param>
	internal sealed class IdentitySetupHost(Property[] Properties, Func<bool> IsStepShownCheck, Action Restarted) : IIdentitySetupHost
	{
		private readonly Property[] properties = Properties;
		private readonly Func<bool> isStepShown = IsStepShownCheck;
		private readonly Action restarted = Restarted;
		private readonly Dictionary<string, LegalIdentity> seen = new(StringComparer.OrdinalIgnoreCase);

		/// <inheritdoc/>
		public bool ProfileHoldsIdentity => ServiceRef.TagProfile.LegalIdentity is not null;

		/// <inheritdoc/>
		public bool IsStepShown => this.isStepShown();

		/// <inheritdoc/>
		public async Task<string> ApplyAsync(bool MakeNewKeys)
		{
			(bool _, LegalIdentity? Applied) = await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.ApplyLegalIdentity(this.properties, MakeNewKeys), true, false);

			if (Applied is null)
				throw new InvalidOperationException("The provider sent no application back.");

			this.seen[Applied.Id] = Applied;
			return Applied.Id;
		}

		/// <inheritdoc/>
		public async Task ReadyAsync(string ApplicationId)
		{
			await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.ReadyLegalIdentityForApproval(ApplicationId), true, false);
		}

		/// <inheritdoc/>
		public async Task<WaitingApplication?> ReadAsync(string ApplicationId)
		{
			LegalIdentity Read;
			try
			{
				Read = await ServiceRef.XmppService.GetLegalIdentity(ApplicationId);
			}
			catch (Waher.Networking.XMPP.StanzaErrors.ItemNotFoundException)
			{
				return null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				throw;
			}

			if (Read is null)
				return null;

			this.seen[Read.Id] = Read;

			KycReference? Owner = await ServiceRef.KycService.FindReferenceForIdentityAsync(Read);
			bool CanSign = await CanSignForAsync(Read);

			return new WaitingApplication(
				Read.Id,
				Read.State == IdentityState.Created,
				Read.State == IdentityState.Approved,
				Owner is not null,
				!string.IsNullOrWhiteSpace(Read[Constants.XmppProperties.Preview]),
				CanSign,
				new ApplicationDetails(
					Read[Constants.XmppProperties.Phone] ?? string.Empty,
					Read[Constants.XmppProperties.EMail] ?? string.Empty,
					Read[Constants.XmppProperties.Country] ?? string.Empty));
		}

		/// <inheritdoc/>
		public async Task<bool> KeepAsync(string ApplicationId)
		{
			// The provider's answer may have put the identity in the profile meanwhile. It is never replaced, so an approved
			// identity can't be moved back to waiting.
			if (ServiceRef.TagProfile.LegalIdentity is not null)
				return false;

			if (!this.seen.TryGetValue(ApplicationId, out LegalIdentity? Identity))
				throw new InvalidOperationException("The application to keep was not read.");

			await ServiceRef.TagProfile.SetLegalIdentity(Identity, true);
			RegisterIdentityNotificationIgnoreFilter(Identity.Id);
			return true;
		}

		/// <inheritdoc/>
		public void OnRestarted()
		{
			ServiceRef.LogService.LogInformational("Identity application can't be continued; applying again with new keys.");
			this.restarted();
		}

		/// <summary>
		/// Gets if the phone's keys can sign for an identity. When that can't be told, they can't.
		/// </summary>
		/// <param name="Identity">The identity.</param>
		/// <returns>If the phone can sign for it.</returns>
		private static async Task<bool> CanSignForAsync(LegalIdentity Identity)
		{
			try
			{
				return await ServiceRef.XmppService.CanSignWithCurrentKeysAsync(Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Keeps the user from being notified about the identity the step applied for, since the step shows what becomes of it.
		/// </summary>
		/// <param name="IdentityId">The identity's identifier.</param>
		private static void RegisterIdentityNotificationIgnoreFilter(string IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return;

			INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			string IgnoredIdentityId = IdentityId;
			NotificationService.AddIgnoreFilter((NotificationIntent Intent) =>
			{
				if (!string.Equals(Intent.Channel, NeuroAccessMaui.Constants.PushChannels.Identities, StringComparison.OrdinalIgnoreCase))
					return NotificationFilterDecision.None;

				if (!string.Equals(Intent.EntityId, IgnoredIdentityId, StringComparison.OrdinalIgnoreCase))
					return NotificationFilterDecision.None;

				return new NotificationFilterDecision(true, true, true);
			});
		}
	}
}
