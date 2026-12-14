using Waher.Persistence;
using Waher.Persistence.Attributes;

namespace NeuroAccessMaui.Services.Cache
{
	/// <summary>
	/// Contains information about a file in the local cache.
	/// </summary>
	[CollectionName("FileCache")]
	[TypeName(TypeNameSerialization.FullName)]
	[Index("Expires")]
	[Index("Url")]
	[Index("ParentId")]
	public class CacheEntry
	{
		/// <summary>
		/// Object ID
		/// </summary>
		[ObjectId]
		public string? ObjectId { get; set; }

		/// <summary>
		/// Timestamp of entry
		/// </summary>
		public DateTime Expires { get; set; } = DateTime.MinValue;

		/// <summary>
		/// Associated Legal or Contract ID (Parent ID)
		/// </summary>
		[DefaultValueStringEmpty]
		public CaseInsensitiveString ParentId { get; set; } = string.Empty;

		/// <summary>
		/// Local file name.
		/// </summary>
		[DefaultValueStringEmpty]
		public CaseInsensitiveString LocalFileName { get; set; } = string.Empty;

		/// <summary>
		/// URL used as the cache key.
		/// </summary>
		public CaseInsensitiveString Url { get; set; } = string.Empty;

		/// <summary>
		/// Content-Type
		/// </summary>
		public CaseInsensitiveString ContentType { get; set; } = string.Empty;

		/// <summary>
		/// Cached content, stored in the encrypted database record. Empty for entries from older versions that stored the
		/// content in <see cref="LocalFileName"/>.
		/// </summary>
		[DefaultValueNull]
		public byte[]? Data { get; set; }
	}
}
