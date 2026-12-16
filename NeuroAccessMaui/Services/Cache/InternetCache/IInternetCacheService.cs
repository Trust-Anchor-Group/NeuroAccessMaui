using System;
using System.Threading.Tasks;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Cache.InternetCache
{

	/// <summary>
	/// Defines operations for caching arbitrary internet-fetchable content.
	/// </summary>
	[DefaultImplementation(typeof(InternetCacheService))]
	public interface IInternetCacheService : ILoadableService
	{
		/// <summary>
		/// Moves entries that older versions stored as plain files into the encrypted database.
		/// </summary>
		Task MigrateLegacyEntriesAsync();

		/// <summary>
		/// Retrieves content for the specified URI from cache or fetches and caches it if missing.
		/// </summary>
		/// <param name="Uri">The URI key of the content.</param>
		/// <param name="ParentId">An optional parent ID to group related cache entries.</param>
		/// <param name="Permanent">If true, store with Expires = DateTime.MaxValue; if false, temporary expiry.</param>
		/// <returns>A tuple containing the file bytes and content type.</returns>
		Task<(byte[]? Data, string ContentType)> GetOrFetch(Uri Uri, string ParentId, bool Permanent);

		/// <summary>
		/// Retrieves content for the specified URI from cache or fetches and caches it if missing, using a custom timeout.
		/// </summary>
		/// <param name="Uri">The URI key of the content.</param>
		/// <param name="ParentId">An optional parent ID to group related cache entries.</param>
		/// <param name="Permanent">If true, store with Expires = DateTime.MaxValue; if false, temporary expiry.</param>
		/// <param name="Timeout">The maximum time allowed for the network fetch.</param>
		/// <returns>A tuple containing the file bytes and content type.</returns>
		Task<(byte[]? Data, string ContentType)> GetOrFetch(Uri Uri, string ParentId, bool Permanent, TimeSpan Timeout);

		/// <summary>
		/// Removes the cached entry for the specified URI, if it exists.
		/// </summary>
		/// <param name="Uri">The URI key of the content.</param>
		/// <returns>True if the entry was found and removed; otherwise false.</returns>
		Task<bool> Remove(Uri Uri);
	}
}
