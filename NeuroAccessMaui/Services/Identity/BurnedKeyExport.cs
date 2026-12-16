using System.Xml;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// Leaves the keys of IDs signed with a burned key out of the keys the phone exports when the user moves to another phone,
	/// since the other phone would not know they are burned and would go on signing with them.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The export holds one <c>State</c> element for each approved ID
	/// the phone keeps a private key for, with the ID's public key in its <c>publicKey</c> attribute as Base64 text.
	/// </remarks>
	public static class BurnedKeyExport
	{
		/// <summary>
		/// Gets the exported keys without the ones of IDs signed with a burned key.
		/// </summary>
		/// <param name="ExportedXml">The exported keys, as one XML element.</param>
		/// <param name="BurnedKeys">The burned public keys, as Base64 text.</param>
		/// <returns>The exported keys, as one XML element, without those IDs.</returns>
		public static string WithoutBurnedKeys(string ExportedXml, IEnumerable<string> BurnedKeys)
		{
			ArgumentNullException.ThrowIfNull(ExportedXml);
			ArgumentNullException.ThrowIfNull(BurnedKeys);

			HashSet<string> Burned = new(BurnedKeys.Where(Key => !string.IsNullOrEmpty(Key)), StringComparer.Ordinal);
			if (Burned.Count == 0)
				return ExportedXml;

			XmlDocument Document = new() { XmlResolver = null };
			Document.LoadXml(ExportedXml);

			XmlElement? Root = Document.DocumentElement;
			if (Root is null)
				return ExportedXml;

			List<XmlElement> Gone = Root.ChildNodes.OfType<XmlElement>()
				.Where(Element => Element.LocalName == "State" && Burned.Contains(Element.GetAttribute("publicKey")))
				.ToList();

			foreach (XmlElement Element in Gone)
				Root.RemoveChild(Element);

			return Root.OuterXml;
		}
	}
}
