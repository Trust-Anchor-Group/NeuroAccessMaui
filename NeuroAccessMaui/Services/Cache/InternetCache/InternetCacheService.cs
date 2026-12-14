using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using Waher.Content;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Cache.InternetCache
{
	/// <summary>
	/// Caches arbitrary Internet-fetchable content (images, JSON, blobs, etc.) locally.
	/// </summary>
	[Singleton]
	internal sealed class InternetCacheService : LoadableService, IInternetCacheService
	{
		private readonly FileCacheManager cacheManager = new("InternetCache", Constants.Cache.DefaultImageCache);

		/// <inheritdoc/>
		public override Task Load(bool IsResuming, CancellationToken CancellationToken)
		{
			CancellationToken.ThrowIfCancellationRequested();
			if (this.BeginLoad(IsResuming, CancellationToken))
				this.EndLoad(true);
			return Task.CompletedTask;
		}

		/// <inheritdoc/>
		public Task MigrateLegacyEntriesAsync()
			=> this.cacheManager.MigrateLegacyFilesAsync();

		public async Task<(byte[]? Data, string ContentType)> GetOrFetch(Uri Uri, string ParentId, bool Permanent)
		{
			return await this.GetOrFetch(Uri, ParentId, Permanent, TimeSpan.FromSeconds(60));
		}

		public async Task<(byte[]? Data, string ContentType)> GetOrFetch(Uri Uri, string ParentId, bool Permanent, TimeSpan Timeout)
		{
			// Check cache (allow expired entries as fallback)
			(byte[]? Cached, string CachedType, bool IsExpired) = await this.cacheManager.TryGetWithExpiry(Uri.AbsoluteUri);
			if (Cached is not null && !IsExpired)
				return (Cached, CachedType);

			int TimeoutMs = (int)Math.Clamp(Timeout.TotalMilliseconds, 1d, int.MaxValue);
			ContentResponse Response = await InternetContent.GetAsync(
				Uri,
				null,
				App.ValidateCertificateCallback,
				TimeoutMs);

			if (Response.HasError || Response.Encoded is null || string.IsNullOrEmpty(Response.ContentType))
			{
				if (Cached is not null)
					return (Cached, string.IsNullOrEmpty(CachedType) ? "" : CachedType);

				return (null, string.Empty);
			}

			byte[] Bytes = TryDecompress(Response.Encoded);
			await this.cacheManager.AddOrUpdate(Uri.AbsoluteUri, ParentId, Permanent, Bytes, Response.ContentType);
			return (Bytes, Response.ContentType);
		}

		/// <summary>Removes the cached response for a URL.</summary>
		/// <param name="Uri">The cache key.</param>
		/// <returns>Whether an entry was removed.</returns>
		public Task<bool> Remove(Uri Uri) => this.cacheManager.Remove(Uri.AbsoluteUri);

		/// <summary>Tries gzip for a gzip header and Brotli otherwise, keeping the original bytes on failure.</summary>
		/// <param name="Data">The downloaded content.</param>
		/// <returns>The decoded content, or the input if decoding failed.</returns>
		private static byte[] TryDecompress(byte[] Data)
		{
			try
			{
				using MemoryStream Input = new(Data);
				using Stream Decoder = Data.Length > 2 && Data[0] == 0x1F && Data[1] == 0x8B
					? new GZipStream(Input, CompressionMode.Decompress)
					: new BrotliStream(Input, CompressionMode.Decompress);
				using MemoryStream Output = new();
				Decoder.CopyTo(Output);
				return Output.ToArray();
			}
			catch
			{
				// Responses can also be uncompressed.
				return Data;
			}
		}
	}
}
