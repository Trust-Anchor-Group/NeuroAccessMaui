using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Xml;
using NeuroAccessMaui.Services;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The steps of a move of an account from an old phone, on the connection to that account.
	/// </summary>
	/// <remarks>
	/// The provider answers a request it didn't get in time with an error the XMPP library makes up, recipient unavailable;
	/// that and a remote server timeout are passed on as a <see cref="TimeoutException"/>. Forbidden, not allowed and not
	/// authorized answers are passed on as <see cref="AccountMoveRefusedException"/>.
	/// </remarks>
	internal sealed class AccountMoveSession : IAccountMoveSession, IDisposable
	{
		private readonly XmppClient client;
		private readonly OnboardingTransferContext context;
		private readonly List<string> toObsolete = new();
		private ContractsClient? contracts;
		private bool ownsContracts;
		private LegalIdentity[] identities = [];
		private LegalIdentity? selected;

		/// <summary>
		/// Creates the steps of a move.
		/// </summary>
		/// <param name="Client">The connection to the moved account.</param>
		/// <param name="Context">What the old phone's code brings.</param>
		public AccountMoveSession(XmppClient Client, OnboardingTransferContext Context)
		{
			this.client = Client;
			this.context = Context;
		}

		/// <inheritdoc/>
		public IReadOnlyList<string> IdentitiesToObsolete => this.toObsolete;

		/// <inheritdoc/>
		public async Task DiscoverServicesAsync()
		{
			// Discovery reports false when the provider lacks any of the services; the move only needs the legal service.
			await RunAsync(() => ServiceRef.XmppService.DiscoverServices(this.client));

			if (string.IsNullOrWhiteSpace(ServiceRef.TagProfile.LegalJid))
				throw new InvalidOperationException("The provider's legal service was not found.");
		}

		/// <inheritdoc/>
		public async Task ListIdentitiesAsync()
		{
			ContractsClient Contracts = this.GetContracts();
			this.identities = await RunAsync(() => Contracts.GetLegalIdentitiesAsync());
			ServiceRef.LogService.LogInformational("Moved account's identities read.",
				new KeyValuePair<string, object?>("Count", this.identities.Length));
		}

		/// <inheritdoc/>
		public async Task ImportKeysAsync()
		{
			if (this.context.LegalIdDefinition is not XmlElement Keys)
				return;

			ContractsClient Contracts = this.GetContracts();
			bool Imported = await RunAsync(() => Contracts.ImportKeys(Keys));

			if (!Imported)
				throw new InvalidOperationException("The keys from the old phone can't be used.");
		}

		/// <inheritdoc/>
		public async Task SelectIdentityAsync()
		{
			ContractsClient Contracts = this.GetContracts();
			DateTime Now = DateTime.Now;
			LegalIdentity? Approved = null;
			LegalIdentity? Created = null;

			foreach (LegalIdentity Identity in this.identities)
			{
				try
				{
					if (Identity.HasClientSignature && Identity.HasClientPublicKey && Identity.From <= Now && Identity.To >= Now &&
						(Identity.State == IdentityState.Approved || Identity.State == IdentityState.Created) &&
						Identity.ValidateClientSignature() && await Contracts.HasPrivateKey(Identity))
					{
						if (Identity.State == IdentityState.Approved)
						{
							Approved = Identity;
							break;
						}

						Created ??= Identity;
					}
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			this.selected = Approved ?? Created;
			this.toObsolete.Clear();

			foreach (LegalIdentity Identity in this.identities)
			{
				if (this.selected is not null && Identity.Id == this.selected.Id)
					continue;

				if (Identity.State == IdentityState.Approved || Identity.State == IdentityState.Created)
					this.toObsolete.Add(Identity.Id);
			}

			ServiceRef.LogService.LogInformational("Moved account's identity selected.",
				new KeyValuePair<string, object?>("Selected", this.selected is not null),
				new KeyValuePair<string, object?>("State", this.selected?.State.ToString() ?? string.Empty));
		}

		/// <inheritdoc/>
		public async Task WriteAccountAsync()
		{
			// Before the account, so that the login the new account starts already finds it, and both are saved together.
			ServiceRef.TagProfile.SetXmppPasswordNeedsUpdating(true);

			if (this.selected is not null)
			{
				await ServiceRef.TagProfile.SetAccountAndLegalIdentity(this.context.AccountName, this.client.PasswordHash,
					this.client.PasswordHashMethod, this.selected);
			}
			else
				ServiceRef.TagProfile.SetAccount(this.context.AccountName, this.client.PasswordHash, this.client.PasswordHashMethod);
		}

		/// <inheritdoc/>
		public async Task ObsoleteAsync(string IdentityId)
		{
			ContractsClient Contracts = this.GetContracts();
			await RunAsync(() => Contracts.ObsoleteLegalIdentityAsync(IdentityId));
		}

		/// <inheritdoc/>
		public void Dispose()
		{
			if (this.ownsContracts)
				this.contracts?.Dispose();

			this.contracts = null;
		}

		/// <summary>
		/// Gets the contracts client of the connection, made on first use once the legal service is known.
		/// </summary>
		/// <returns>The contracts client.</returns>
		private ContractsClient GetContracts()
		{
			if (this.contracts is not null)
				return this.contracts;

			if (this.client.TryGetExtension(typeof(ContractsClient), out IXmppExtension Extension) && Extension is ContractsClient Existing)
				this.contracts = Existing;
			else
			{
				this.contracts = new ContractsClient(this.client, ServiceRef.TagProfile.LegalJid);
				this.ownsContracts = true;
			}

			return this.contracts;
		}

		/// <summary>
		/// Runs a request to the provider, passing on a refusal or a lost answer so the move can say what happened.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>A task that completes when the request is done.</returns>
		private static async Task RunAsync(Func<Task> Request)
		{
			await RunAsync(async () =>
			{
				await Request();
				return true;
			});
		}

		/// <summary>
		/// Runs a request to the provider, passing on a refusal or a lost answer so the move can say what happened.
		/// </summary>
		/// <typeparam name="T">The type of the answer.</typeparam>
		/// <param name="Request">The request.</param>
		/// <returns>The answer.</returns>
		private static async Task<T> RunAsync<T>(Func<Task<T>> Request)
		{
			try
			{
				return await Request();
			}
			catch (Exception Ex) when (Ex is RecipientUnavailableException or RemoteServerTimeoutException)
			{
				throw new TimeoutException("The provider didn't answer in time.", Ex);
			}
			catch (Exception Ex) when (Ex is ForbiddenException or NotAllowedException or NotAuthorizedException)
			{
				throw new AccountMoveRefusedException("The provider refused the request.", Ex);
			}
		}
	}
}
