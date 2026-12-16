using System.Text;

namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// Writes the request to release a thing, so someone else can claim it, and says why the server refused it. The app sends
	/// the request itself, as the registry client writes it, since the result then carries the server's reason.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The server refuses with not-allowed when it can't reach the thing or
	/// the thing does not accept being released, and with item-not-found when it does not list the thing as the user's.
	/// </remarks>
	public static class ThingReleaseXml
	{
		/// <summary>
		/// Writes the request to release a thing, or one of its nodes.
		/// </summary>
		/// <param name="ThingJid">The thing's address.</param>
		/// <param name="NodeId">The node, or empty for the whole thing.</param>
		/// <param name="SourceId">The node's source, or empty.</param>
		/// <param name="Partition">The node's partition, or empty.</param>
		/// <param name="Namespace">The namespace of the registry protocol.</param>
		/// <returns>The request, as the content of an IQ set to the registry.</returns>
		public static string Write(string ThingJid, string NodeId, string SourceId, string Partition, string Namespace)
		{
			StringBuilder Xml = new();

			Xml.Append("<disown xmlns='");
			Xml.Append(Encode(Namespace));
			Xml.Append("' jid='");
			Xml.Append(Encode(ThingJid));
			AppendAttribute(Xml, "id", NodeId);
			AppendAttribute(Xml, "src", SourceId);
			AppendAttribute(Xml, "pt", Partition);
			Xml.Append("'/>");

			return Xml.ToString();
		}

		/// <summary>
		/// Gets the text that tells the user why a thing was not released, or that the release is not confirmed, with the thing
		/// as {0}.
		/// </summary>
		/// <remarks>
		/// The server answers only after it has asked the thing, and keeps trying the thing longer than the app waits. When the
		/// app stops waiting, the client says recipient-unavailable, or nothing comes at all. The release may then still go
		/// through, so it is not confirmed rather than failed.
		/// </remarks>
		/// <param name="Condition">The error condition, or null if no answer came in time.</param>
		/// <returns>The name of the text.</returns>
		public static string FailureKey(string? Condition)
		{
			return Condition switch
			{
				"not-allowed" => "ThingReleaseFailedUnreachable",
				"item-not-found" => "ThingReleaseFailedNotFound",
				null or "recipient-unavailable" => "ThingReleaseNotConfirmed",
				_ => "ThingReleaseFailed"
			};
		}

		/// <summary>
		/// Gets if a release whose answer never came in time may still go through, so the app says it is not confirmed.
		/// </summary>
		/// <param name="Condition">The error condition, or null if no answer came in time.</param>
		/// <returns>If the release is not confirmed, rather than refused.</returns>
		public static bool IsUnconfirmed(string? Condition)
		{
			return Condition is null or "recipient-unavailable";
		}

		/// <summary>
		/// Adds an attribute when it has a value. The attribute before it is still open.
		/// </summary>
		/// <param name="Xml">The request so far.</param>
		/// <param name="Name">The attribute's name.</param>
		/// <param name="Value">The attribute's value, or empty to leave it out.</param>
		private static void AppendAttribute(StringBuilder Xml, string Name, string? Value)
		{
			if (string.IsNullOrEmpty(Value))
				return;

			Xml.Append("' ");
			Xml.Append(Name);
			Xml.Append("='");
			Xml.Append(Encode(Value));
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
