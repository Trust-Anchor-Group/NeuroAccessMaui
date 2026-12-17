using System.Xml;
using System.Xml.Schema;
using Waher.Content.Xsl;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Xml
{
	/// <summary>
	/// Default implementation of <see cref="IXmlSchemaValidationService"/>.
	/// </summary>
	[Singleton]
	public sealed class XmlSchemaValidationService : IXmlSchemaValidationService
	{
		private readonly Dictionary<string, Lazy<Task<XmlSchema[]>>> schemas = new(StringComparer.OrdinalIgnoreCase);
		private readonly object gate = new();

		/// <inheritdoc/>
		public void RegisterSchema(string Key, string RelativePath, params string[] ExtensionPaths)
		{
			ArgumentException.ThrowIfNullOrWhiteSpace(Key);
			ArgumentException.ThrowIfNullOrWhiteSpace(RelativePath);
			string[] Paths = [RelativePath, .. ExtensionPaths];

			lock (this.gate)
			{
				this.schemas[Key] = new(() => LoadSchemasAsync(Key, Paths));
			}
			ServiceRef.LogService.LogDebug("XmlSchemaRegistered", new KeyValuePair<string, object?>("Key", Key), new KeyValuePair<string, object?>("Path", RelativePath));
		}

		/// <inheritdoc/>
		public bool IsRegistered(string Key)
		{
			lock (this.gate)
				return this.schemas.ContainsKey(Key);
		}

		/// <inheritdoc/>
		public async Task<bool> ValidateAsync(string Key, string Xml, CancellationToken CancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(Xml);
			Lazy<Task<XmlSchema[]>>? Entry;
			lock (this.gate)
				this.schemas.TryGetValue(Key, out Entry);

			if (Entry is null)
			{
				ServiceRef.LogService.LogWarning("XmlSchemaKeyNotRegistered", new KeyValuePair<string, object?>("Key", Key));
				return true;
			}

			// A cancelled caller must not interrupt another caller loading the same schemas.
			XmlSchema[] Schemas = await Entry.Value.WaitAsync(CancellationToken).ConfigureAwait(false);
			if (Schemas.Length == 0)
				return true;

			try
			{
				XmlDocument Doc = new() { XmlResolver = null };
				using StringReader StringReader = new(Xml);
				using XmlReader Reader = XmlReader.Create(StringReader, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
				Doc.Load(Reader);
				XSL.Validate(Key, Doc, Schemas);
				return true;
			}
			catch (XmlSchemaException Ex)
			{
				ServiceRef.LogService.LogWarning("XmlValidationFailed",
					new KeyValuePair<string, object?>("Key", Key),
					new KeyValuePair<string, object?>("Line", Ex.LineNumber),
					new KeyValuePair<string, object?>("Pos", Ex.LinePosition),
					new KeyValuePair<string, object?>("Message", Ex.Message));
				return false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "XmlValidationUnexpected"),
					new KeyValuePair<string, object?>("Key", Key));
				return false;
			}
		}

		/// <summary>Loads the document schema first. An unavailable extension leaves the document schema in effect.</summary>
		/// <param name="Key">Registration key for diagnostics.</param>
		/// <param name="Paths">Packaged document and extension schema paths.</param>
		/// <returns>The schemas available for validation, or an empty array if the document schema is unavailable.</returns>
		private static async Task<XmlSchema[]> LoadSchemasAsync(string Key, string[] Paths)
		{
			List<XmlSchema> Schemas = new(Paths.Length);
			foreach (string Path in Paths)
			{
				try
				{
					using Stream Stream = await FileSystem.OpenAppPackageFileAsync(Path).ConfigureAwait(false);
					using MemoryStream Clone = new();
					await Stream.CopyToAsync(Clone).ConfigureAwait(false);
					Clone.Position = 0;
					Schemas.Add(XSL.LoadSchema(Clone, Path));
					ServiceRef.LogService.LogDebug("XmlSchemaLoaded",
						new KeyValuePair<string, object?>("Key", Key),
						new KeyValuePair<string, object?>("Path", Path));
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex,
						new KeyValuePair<string, object?>("Operation", "XmlSchemaLoad"),
						new KeyValuePair<string, object?>("Key", Key),
						new KeyValuePair<string, object?>("Path", Path));
					if (Schemas.Count == 0)
						break;
				}
			}

			return [.. Schemas];
		}
	}
}
