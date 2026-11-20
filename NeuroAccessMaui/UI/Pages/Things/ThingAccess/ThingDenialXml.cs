using System.Text;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// Writes the answer no to a request to read or control a node behind another thing. The library leaves the node out of a
	/// no, and the server then refuses the answer, because the key belongs to the node's rule. This writes the same answer the
	/// library writes for a yes, with the node, but with no in place of yes and no part of the values or settings.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The element and attribute names are those of the provisioning
	/// protocol, as the library writes them.
	/// </remarks>
	public static class ThingDenialXml
	{
		/// <summary>
		/// Writes the answer no to a request to read or control a node.
		/// </summary>
		/// <param name="Request">The request. It must be about reading or controlling.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="Namespace">The namespace of the owner's part of the provisioning protocol.</param>
		/// <returns>The answer, as the content of an IQ set to the server that asked.</returns>
		/// <exception cref="ArgumentException">If the request is about connecting.</exception>
		public static string Write(ThingAccessRequest Request, ThingAccessScope Scope, string Namespace)
		{
			return Write(Request, Scope, Namespace, null);
		}

		/// <summary>
		/// Writes the answer no to a request to read or control a node, for whom it applies to, as the library writes the
		/// range: the one who asked, their domain, anyone, or anyone who shows a token.
		/// </summary>
		/// <param name="Request">The request. It must be about reading or controlling.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="Namespace">The namespace of the owner's part of the provisioning protocol.</param>
		/// <param name="Token">The token, for a token scope.</param>
		/// <returns>The answer, as the content of an IQ set to the server that asked.</returns>
		/// <exception cref="ArgumentException">If the request is about connecting, or a token scope has no token.</exception>
		public static string Write(ThingAccessRequest Request, ThingAccessScope Scope, string Namespace, string? Token)
		{
			if (ThingAccessRules.IsTokenScope(Scope) && string.IsNullOrEmpty(Token))
				throw new ArgumentException("A token scope needs its token.", nameof(Token));

			string Element = Request.Kind switch
			{
				ThingAccessKind.Read => "canReadRule",
				ThingAccessKind.Control => "canControlRule",
				_ => throw new ArgumentException("Only requests to read or control have rules per node.", nameof(Request))
			};

			StringBuilder Xml = new();

			Xml.Append('<');
			Xml.Append(Element);
			Xml.Append(" xmlns='");
			Xml.Append(Encode(Namespace));
			Xml.Append("' jid='");
			Xml.Append(Encode(Request.ThingJid));
			Xml.Append("' remoteJid='");
			Xml.Append(Encode(Request.RemoteJid));
			Xml.Append("' key='");
			Xml.Append(Encode(Request.Key));
			Xml.Append("' result='false'>");

			if (Request.IsNode)
			{
				Xml.Append("<nd id='");
				Xml.Append(Encode(Request.NodeId));

				if (Request.SourceId.Length > 0)
				{
					Xml.Append("' src='");
					Xml.Append(Encode(Request.SourceId));
				}

				if (Request.Partition.Length > 0)
				{
					Xml.Append("' pt='");
					Xml.Append(Encode(Request.Partition));
				}

				Xml.Append("'/>");
			}

			Xml.Append(Scope switch
			{
				ThingAccessScope.Domain => "<fromDomain/>",
				ThingAccessScope.Anyone => "<all/>",
				ThingAccessScope.User => "<fromUser token='" + Encode(Token ?? string.Empty) + "'/>",
				ThingAccessScope.Service => "<fromService token='" + Encode(Token ?? string.Empty) + "'/>",
				ThingAccessScope.Device => "<fromDevice token='" + Encode(Token ?? string.Empty) + "'/>",
				_ => "<fromJid/>"
			});

			Xml.Append("</");
			Xml.Append(Element);
			Xml.Append('>');

			return Xml.ToString();
		}

		/// <summary>
		/// Encodes a text for an XML attribute in single quotes.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The encoded text.</returns>
		private static string Encode(string Text)
		{
			return Text
				.Replace("&", "&amp;", StringComparison.Ordinal)
				.Replace("<", "&lt;", StringComparison.Ordinal)
				.Replace(">", "&gt;", StringComparison.Ordinal)
				.Replace("'", "&apos;", StringComparison.Ordinal)
				.Replace("\"", "&quot;", StringComparison.Ordinal);
		}
	}
}
