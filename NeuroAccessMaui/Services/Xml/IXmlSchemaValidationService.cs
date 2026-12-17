using System.Threading;
using System.Threading.Tasks;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Xml
{
	/// <summary>
	/// Contract for validating XML instances against pre-registered XML Schemas (XSD).
	/// Schemas are lazily loaded the first time they are needed.
	/// </summary>
	[DefaultImplementation(typeof(XmlSchemaValidationService))]
	public interface IXmlSchemaValidationService
	{
		/// <summary>
		/// Registers a document schema and any extension schemas to validate together.
		/// </summary>
		/// <param name="Key">Logical key of the document schema.</param>
		/// <param name="RelativePath">Document schema path inside the app package.</param>
		/// <param name="ExtensionPaths">Packaged schemas for additional namespaces in the document.</param>
		void RegisterSchema(string Key, string RelativePath, params string[] ExtensionPaths);

		/// <summary>
		/// Validates an XML string against the schema identified by Key.
		/// Returns true if valid or schema missing (non-fatal); false if schema explicitly invalidates the XML.
		/// </summary>
		/// <param name="Key">Schema Key.</param>
		/// <param name="Xml">XML content.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task<bool> ValidateAsync(string Key, string Xml, CancellationToken CancellationToken = default);

		/// <summary>
		/// Checks if a schema Key has been registered.
		/// </summary>
		bool IsRegistered(string Key);
	}
}
