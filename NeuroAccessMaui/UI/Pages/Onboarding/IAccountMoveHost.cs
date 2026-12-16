using System;
using System.Threading.Tasks;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// What <see cref="AccountMoveRunner"/> needs from the app to move an account from an old phone: the profile, this phone's
	/// keys, and the connection. The app implements it with the profile and the XMPP service; unit tests with fakes.
	/// </summary>
	public interface IAccountMoveHost
	{
		/// <summary>
		/// If the profile holds an approved ID now.
		/// </summary>
		bool ProfileHoldsApprovedIdentity { get; }

		/// <summary>
		/// If the profile holds the moved account now.
		/// </summary>
		bool ProfileHoldsMovedAccount { get; }

		/// <summary>
		/// The provider the profile uses now, or null.
		/// </summary>
		string? CurrentDomain { get; }

		/// <summary>
		/// The provider of the moved account.
		/// </summary>
		string TargetDomain { get; }

		/// <summary>
		/// If the profile lacks the addresses of the provider's services, so they must be found first.
		/// </summary>
		bool ServicesMissing { get; }

		/// <summary>
		/// Saves everything a move can change: the account, its password hash, the ID, the provider and its services, and
		/// this phone's keys.
		/// </summary>
		/// <returns>A task that completes when it is saved.</returns>
		Task SaveAsync();

		/// <summary>
		/// Puts everything saved back, and removes the keys the move stored for the moved account. An approved ID that the
		/// profile got meanwhile for the account on this phone is kept.
		/// </summary>
		/// <returns>A task that completes when it is put back.</returns>
		Task RestoreAsync();

		/// <summary>
		/// Selects the moved account's provider in the profile.
		/// </summary>
		/// <param name="ClearServices">If the addresses of the earlier provider's services are cleared, so they are found again.</param>
		/// <returns>A task that completes when the provider is selected.</returns>
		Task SelectProviderAsync(bool ClearServices);

		/// <summary>
		/// Connects to the moved account, and runs the steps of the move while connected.
		/// </summary>
		/// <param name="Connected">The steps of the move, given the connection.</param>
		/// <returns>A task that completes when the connection is closed again.</returns>
		Task ConnectAsync(Func<IAccountMoveSession, Task> Connected);
	}
}
