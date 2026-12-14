using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Persistence.Attributes;
using Waher.Persistence.Filters;

namespace NeuroAccessMaui.Services.Nfc
{
	/// <summary>
	/// Stores the name and metadata of an NFC tag.
	/// </summary>
	[CollectionName("NfcTags")]
	[TypeName(TypeNameSerialization.None)]
	[Index("TagId")]
	public class NfcTagReference
	{
		/// <summary>
		/// Object ID
		/// </summary>
		[ObjectId]
		public string? ObjectId { get; set; }

		/// <summary>
		/// Tag identifier.
		/// </summary>
		public CaseInsensitiveString TagId { get; set; } = CaseInsensitiveString.Empty;

		/// <summary>
		/// Friendly name.
		/// </summary>
		[DefaultValueStringEmpty]
		public string FriendlyName { get; set; } = string.Empty;

		/// <summary>
		/// Meta-data related to a thing.
		/// </summary>
		[DefaultValueNull]
		public Property[]? MetaData { get; set; }

		/// <summary>
		/// Finds a stored NFC tag by its identifier.
		/// </summary>
		/// <param name="TagId">Tag ID</param>
		/// <returns>Tag reference, if found.</returns>
		public static Task<NfcTagReference> FindByTagId(CaseInsensitiveString TagId)
		{
			return Database.FindFirstIgnoreRest<NfcTagReference>(new FilterFieldEqualTo("TagId", TagId));
		}

		/// <summary>
		/// Access to meta-data properties.
		/// </summary>
		/// <param name="PropertyName">Name of property</param>
		/// <returns>Property value.</returns>
		public string this[string PropertyName]
		{
			get
			{
				if (this.MetaData is not null)
				{
					foreach (Property P in this.MetaData)
					{
						if (string.Equals(P.Name, PropertyName, StringComparison.OrdinalIgnoreCase))
							return P.Value;
					}
				}

				return string.Empty;
			}

		}
	}
}
