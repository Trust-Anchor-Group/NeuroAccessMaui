using NeuroAccessMaui.Models;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Pages.Contracts.NewContract;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Persistence;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Links
{
	/// <summary>
	/// Opens Smart Contract links.
	/// </summary>
	public class SmartContractLink : ILinkOpener
	{
		/// <summary>
		/// Opens Smart Contract links.
		/// </summary>
		public SmartContractLink()
		{
		}

		/// <summary>
		/// How well the link opener supports a given link
		/// </summary>
		/// <param name="Link">Link that will be opened.</param>
		/// <returns>Support grade of opener for the given link.</returns>
		public Grade Supports(Uri Link)
		{
			return string.Compare(Link.Scheme, Constants.UriSchemes.IotSc, StringComparison.OrdinalIgnoreCase) == 0 ? Grade.Ok : Grade.NotAtAll;
		}

		/// <inheritdoc/>
		public bool RequiresXmppConnection => true;

		/// <inheritdoc/>
		public async Task<PreparedLink?> PrepareAsync(Uri Link, CancellationToken CancellationToken)
		{
			ContractLinkData? Data = await this.ReadAsync(Link, CancellationToken);
			if (Data is null)
				return null;

			// The contract read during preparation is opened as it is, so it is not downloaded again. A protected contract
			// could not be read, so it is opened by ID: a saved copy is shown if there is one, and otherwise the user is
			// asked whether to request access.
			ContractOpenOptions Options = new()
			{
				ParameterValues = Data.Parameters
			};

			return new PreparedLink(Link, () => Data.Contract is not null
				? ServiceRef.ContractOrchestratorService.OpenContractAsync(Data.Contract, Options)
				: ServiceRef.ContractOrchestratorService.OpenContractAsync(Data.Identifier, Options));
		}

		/// <summary>
		/// Reads a smart contract link without opening it or requesting access.
		/// </summary>
		/// <param name="Link">The link to read.</param>
		/// <param name="CancellationToken">Cancellation for the lookup.</param>
		/// <returns>The contract data, or <c>null</c> when the link is malformed.</returns>
		public async Task<ContractLinkData?> ReadAsync(Uri Link, CancellationToken CancellationToken)
		{
			string Payload = Constants.UriSchemes.RemoveScheme(Link.OriginalString.Replace("%40", "@")) ?? string.Empty; // Android has problems with URIs containg @
			int QueryStart = Payload.IndexOf('?');
			string Identifier = QueryStart < 0 ? Payload : Payload[..QueryStart];
			if (string.IsNullOrWhiteSpace(Identifier) || Identifier.Any(char.IsWhiteSpace))
				return null;

			// A name given more than once keeps all its values, so the contract stops on it instead of joining them into one.
			// Names the contract would read as the same, though the link writes them differently, are put together too.
			Dictionary<CaseInsensitiveString, object> Parameters = [];
			if (QueryStart > 0)
			{
				foreach (KeyValuePair<string, object> Value in ContractPresetRules.ReadLinkQuery(Payload[QueryStart..]))
				{
					Parameters[Value.Key] = Parameters.TryGetValue(Value.Key, out object? Earlier)
						? ContractPresetRules.JoinValues(Earlier, Value.Value)
						: Value.Value;
				}
			}

			Contract? Contract;
			try
			{
				Contract = await ServiceRef.XmppService.GetContract(Identifier).WaitAsync(CancellationToken);
			}
			catch (ForbiddenException)
			{
				// Protected contracts are opened through an access petition by the open action.
				Contract = null;
			}

			return new ContractLinkData(Identifier, Contract, Parameters);
		}
	}
}
