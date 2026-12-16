using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Xml.Linq;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Reads the <c>IdentityApplication</c> element of a KYC template: the application mode, and which details and photos go
	/// with the first application and which stay on the final identity.
	/// </summary>
	/// <remarks>
	/// Elements are matched by their local name, so the element can be read with or without the template's namespace. Plain
	/// .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class KycApplicationPolicyParser
	{
		/// <summary>
		/// Reads the application policy.
		/// </summary>
		/// <param name="IdentityApplicationEl">The <c>IdentityApplication</c> element, or null when the template has none.</param>
		/// <returns>The policy. A template without the element uses direct mode and sends everything.</returns>
		/// <exception cref="FormatException">The mode is unknown, or a content entry lacks its key, name or tag.</exception>
		public static KycApplicationPolicy Parse(XElement? IdentityApplicationEl)
		{
			KycApplicationPolicy Policy = new KycApplicationPolicy();

			if (IdentityApplicationEl is null)
				return Policy;

			Policy.Mode = ParseMode(ChildOf(IdentityApplicationEl, "Mode")?.Value);
			Policy.Content = ParseContent(ChildOf(IdentityApplicationEl, "Content"));

			return Policy;
		}

		/// <summary>
		/// Reads the content policy: <c>Include</c>, <c>Keep</c>, <c>IncludeAttachment</c> and <c>KeepAttachment</c> entries.
		/// </summary>
		/// <param name="ContentEl">The <c>Content</c> element, or null when the template has none.</param>
		/// <returns>The content policy.</returns>
		/// <exception cref="FormatException">An entry is unknown, lacks its key, name or tag, or has a flag that is not a boolean.</exception>
		public static KycContentPolicy ParseContent(XElement? ContentEl)
		{
			KycContentPolicy Policy = new KycContentPolicy();

			if (ContentEl is null)
				return Policy;

			foreach (XElement ContentChild in ContentEl.Elements())
			{
				switch (ContentChild.Name.LocalName)
				{
					case "Include":
						AddRequiredStringAttribute(Policy.IncludePropertyKeys, ContentChild, "key");
						break;

					case "Keep":
						AddRequiredStringAttribute(Policy.KeepPropertyKeys, ContentChild, "key");
						if (ReadBooleanAttribute(ContentChild, "optional", false))
						{
							string Key = ReadStringAttribute(ContentChild, "key")!;
							Policy.OptionalKeepDefaults[Key] = ReadBooleanAttribute(ContentChild, "default", true);
						}
						break;

					case "IncludeAttachment":
						AddAttachmentRouting(Policy.IncludeAttachmentNames, Policy.IncludeAttachmentTags, ContentChild);
						break;

					case "KeepAttachment":
						AddAttachmentRouting(Policy.KeepAttachmentNames, Policy.KeepAttachmentTags, ContentChild);
						break;

					default:
						throw new FormatException($"Unsupported identity application content element '{ContentChild.Name.LocalName}'.");
				}
			}

			return Policy;
		}

		private static KycApplicationMode ParseMode(string? ModeText)
		{
			string Mode = ModeText?.Trim() ?? string.Empty;

			if (string.IsNullOrEmpty(Mode))
				return KycApplicationMode.Direct;

			if (Enum.TryParse(Mode, true, out KycApplicationMode ParsedMode) &&
				Enum.IsDefined(typeof(KycApplicationMode), ParsedMode))
			{
				return ParsedMode;
			}

			throw new FormatException($"Unsupported identity application mode '{Mode}'. Supported modes are Direct and Preview.");
		}

		private static XElement? ChildOf(XElement Parent, string LocalName)
		{
			return Parent.Elements().FirstOrDefault(Element => Element.Name.LocalName == LocalName);
		}

		private static void AddRequiredStringAttribute(Collection<string> Values, XElement Element, string AttributeName)
		{
			string? Value = ReadStringAttribute(Element, AttributeName);

			if (Value is null)
				throw new FormatException($"Identity application content element '{Element.Name.LocalName}' requires a non-empty '{AttributeName}' attribute.");

			AddDistinctValue(Values, Value);
		}

		private static void AddAttachmentRouting(Collection<string> Names, Collection<string> Tags, XElement Element)
		{
			string? Name = ReadStringAttribute(Element, "name");
			string? Tag = ReadStringAttribute(Element, "tag");

			if (Name is null && Tag is null)
				throw new FormatException($"Identity application attachment content element '{Element.Name.LocalName}' requires a non-empty 'name' or 'tag' attribute.");

			if (Name is not null)
				AddDistinctValue(Names, Name);

			if (Tag is not null)
				AddDistinctValue(Tags, Tag);
		}

		internal static void AddDistinctValue(Collection<string> Values, string Value)
		{
			if (!Values.Any(Item => string.Equals(Item, Value, StringComparison.OrdinalIgnoreCase)))
				Values.Add(Value);
		}

		internal static bool ReadBooleanAttribute(XElement Element, string AttributeName, bool DefaultValue)
		{
			string? Value = ReadStringAttribute(Element, AttributeName);

			if (Value is null)
				return DefaultValue;

			if (bool.TryParse(Value, out bool ParsedValue))
				return ParsedValue;

			if (Value == "1")
				return true;

			if (Value == "0")
				return false;

			throw new FormatException($"Attribute '{AttributeName}' on '{Element.Name.LocalName}' must be true or false.");
		}

		internal static string? ReadStringAttribute(XElement Element, string AttributeName)
		{
			string? Value = (string?)Element.Attribute(AttributeName);

			return string.IsNullOrWhiteSpace(Value) ? null : Value.Trim();
		}
	}
}
