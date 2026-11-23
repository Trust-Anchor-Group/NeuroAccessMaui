using System.Collections.Generic;
using System.Threading.Tasks;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// The steps of a move of an account from an old phone, while connected to that account. A request the provider refuses
	/// throws <see cref="AccountMoveRefusedException"/>, and one that gets no answer in time throws a
	/// <see cref="System.TimeoutException"/>.
	/// </summary>
	public interface IAccountMoveSession
	{
		/// <summary>
		/// The identities of the moved account to close once the move is done: those still in use that this phone doesn't
		/// take over. Known once an identity is selected.
		/// </summary>
		IReadOnlyList<string> IdentitiesToObsolete { get; }

		/// <summary>
		/// Finds the addresses of the provider's services.
		/// </summary>
		/// <returns>A task that completes when they are in the profile.</returns>
		/// <exception cref="System.Exception">If the provider's legal service can't be found.</exception>
		Task DiscoverServicesAsync();

		/// <summary>
		/// Reads the moved account's identities. No key is needed for it.
		/// </summary>
		/// <returns>A task that completes when they are read.</returns>
		Task ListIdentitiesAsync();

		/// <summary>
		/// Stores the old phone's keys on this phone, if the move brings any.
		/// </summary>
		/// <returns>A task that completes when they are stored.</returns>
		/// <exception cref="System.Exception">If the keys can't be used.</exception>
		Task ImportKeysAsync();

		/// <summary>
		/// Selects the identity this phone takes over: an approved one it can sign for, otherwise a waiting one, otherwise none.
		/// </summary>
		/// <returns>A task that completes when it is selected.</returns>
		Task SelectIdentityAsync();

		/// <summary>
		/// Writes the moved account, and the selected identity, into the profile.
		/// </summary>
		/// <returns>A task that completes when they are written.</returns>
		Task WriteAccountAsync();

		/// <summary>
		/// Closes one of the moved account's identities that this phone doesn't take over.
		/// </summary>
		/// <param name="IdentityId">The identity's identifier.</param>
		/// <returns>A task that completes when it is closed.</returns>
		Task ObsoleteAsync(string IdentityId);
	}
}
