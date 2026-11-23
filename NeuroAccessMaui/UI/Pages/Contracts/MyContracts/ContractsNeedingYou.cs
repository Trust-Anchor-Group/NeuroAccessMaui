using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts
{
	/// <summary>
	/// Finds and counts what the "Needs you" group of the contracts list holds: contracts the user can sign or is invited to,
	/// and requests from others to see one of the user's contracts. The list and the count on Home's Contracts row both use
	/// it, so they agree.
	/// </summary>
	public static class ContractsNeedingYou
	{
		/// <summary>
		/// Counts the contracts and requests that need the user, up to <see cref="ContractListRules.MaxCounted"/> contracts.
		/// </summary>
		/// <returns>The count.</returns>
		public static async Task<int> CountAsync()
		{
			int Contracts = await CountContractsAsync();
			IReadOnlyList<ContractPetitionModel> Requests = await LoadPetitionsAsync();

			return ContractListRules.NeedsYouCount(Contracts, Requests.Count);
		}

		/// <summary>
		/// Counts the stored contracts that need the user, up to <see cref="ContractListRules.MaxCounted"/>.
		/// </summary>
		/// <returns>The count.</returns>
		public static async Task<int> CountContractsAsync()
		{
			IReadOnlyList<ContractReference> Waiting = await ServiceRef.ContractStore.QueryAsync(new ContractListQuery()
			{
				IsTemplate = false,
				Group = ContractListGroup.NeedsAction,
				MaxCount = ContractListRules.MaxCounted
			});

			return Waiting.Count;
		}

		/// <summary>
		/// Loads the pending requests to see the user's contracts: petition notifications with a contract ID that haven't
		/// been answered. A request that arrived more than once is listed once.
		/// </summary>
		/// <returns>The requests, newest first. Empty if they couldn't be read.</returns>
		public static async Task<IReadOnlyList<ContractPetitionModel>> LoadPetitionsAsync()
		{
			try
			{
				INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				IReadOnlyList<NotificationRecord> Records = await NotificationService.GetAsync(new NotificationQuery()
				{
					Channels = [Constants.PushChannels.Petitions],
					States = [NotificationState.New, NotificationState.Delivered, NotificationState.Read]
				}, CancellationToken.None);

				List<ContractPetitionModel> Result = [];
				HashSet<string> Seen = new(StringComparer.Ordinal);

				foreach (NotificationRecord Record in Records)
				{
					ContractPetitionModel? Model = ContractPetitionModel.TryCreate(Record);
					if (Model is null)
						continue;

					if (!string.IsNullOrEmpty(Model.PetitionId) && !Seen.Add(Model.PetitionId))
						continue;

					Result.Add(Model);
				}

				return Result;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return [];
			}
		}
	}
}
