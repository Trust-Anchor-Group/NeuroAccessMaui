using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Contacts.VCard;

namespace NeuroAccessMaui.Services.Profiles
{
	/// <summary>
	/// What the contacts backup in the account's private storage holds.
	/// </summary>
	/// <param name="Exists">If there is a backup.</param>
	/// <param name="Count">How many contacts the backup holds.</param>
	/// <param name="Updated">When the backup was made, in UTC, or <see cref="DateTime.MinValue"/> if unknown.</param>
	/// <param name="Text">The contacts, as one contact file.</param>
	public sealed record ContactBackupInfo(bool Exists, int Count, DateTime Updated, string Text)
	{
		internal const string Legacy = "urn:neuroaccess:contacts:backup:1";
		internal const string Current = "urn:neuroaccess:contacts:backup:2";
		internal const string Previous = Current + ":previous";
		internal const string Storage = "jabber:iq:private";

		internal string Revision { get; private init; } = string.Empty;
		internal XElement? PreviousCopy { get; private init; }
		internal bool IsPrevious { get; init; }
		internal HashSet<string> Blocked { get; } = [];
		internal HashSet<string> Stopped { get; } = [];
		internal HashSet<string> Automatic { get; } = [];

		/// <summary>
		/// Stores privacy decisions separately from the portable cards, in the same order. Normalize newlines
		/// before hashing because an XML reader translates CRLF to LF.
		/// </summary>
		/// <param name="Account">Owner of this copy.</param>
		/// <param name="Text">Contact cards without photos.</param>
		/// <param name="Flags">One digit per card for blocking, stopped sharing and generated name.</param>
		/// <param name="Updated">Time the copy was made.</param>
		/// <param name="Namespace">Storage slot for the current or previous copy.</param>
		/// <returns>The element to store.</returns>
		internal static XElement Create(string Account, string Text, string Flags, DateTime Updated, string Namespace = Current)
		{
			Text = Text.ReplaceLineEndings("\n");
			return new XElement(XName.Get("contacts", Namespace), new XAttribute("owner", Account),
				new XAttribute("updated", Updated), new XAttribute("count", Flags.Length), new XAttribute("flags", Flags),
				new XAttribute("revision", Digest(Account, Text, Flags)), Text);
		}

		private static string Digest(string Account, string Text, string Flags)
		{
			return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Account + "\n" + Flags + "\n" + Text)));
		}

		/// <summary>
		/// Reads a complete IQ response. An unexpected response must never authorize an initial upload.
		/// </summary>
		/// <param name="Answer">IQ returned by the XMPP client.</param>
		/// <param name="Account">Expected owner.</param>
		/// <param name="Namespace">Requested backup format.</param>
		/// <returns>The validated backup, or an empty result for an empty storage element.</returns>
		internal static ContactBackupInfo Read(XmlElement? Answer, string Account, string Namespace)
		{
			XmlElement Element = Answer?["query", Storage]?["contacts", Namespace] ?? throw new InvalidDataException();
			string Text = Element.InnerText.ReplaceLineEndings("\n");
			if (Text.Length == 0 && !Element.HasAttribute("count") && Element.Attributes.Cast<XmlAttribute>().All(A => A.Name == "xmlns"))
				return None;

			if (!int.TryParse(Element.GetAttribute("count"), NumberStyles.None, CultureInfo.InvariantCulture, out int Count) ||
				!DateTime.TryParse(Element.GetAttribute("updated"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal |
					DateTimeStyles.AssumeUniversal, out DateTime Updated) || Text.Length > ContactCardRules.MaxLength)
				throw new InvalidDataException();

			string Flags = Element.GetAttribute("flags");
			string Hash = Digest(Account, Text, Flags);
			if (Namespace != Legacy && (Element.GetAttribute("owner") != Account || Element.GetAttribute("revision") != Hash ||
				Flags.Length != Count || Flags.Any(Flag => Flag is < '0' or > '7')))
				throw new InvalidDataException();

			IReadOnlyList<VCard> Cards = VCardReader.Parse(Text);
			if (Cards.Count != Count || Text.Split('\n').Count(Line => Line.Equals("END:VCARD", StringComparison.OrdinalIgnoreCase)) != Count ||
				Count > 0 && !Text.TrimEnd().EndsWith("END:VCARD", StringComparison.OrdinalIgnoreCase))
				throw new InvalidDataException();

			ContactBackupInfo Info = new(true, Count, Updated, Text)
			{
				Revision = Hash,
				IsPrevious = Namespace == Previous,
				PreviousCopy = Namespace == Current ? Create(Account, Text, Flags, Updated, Previous) : null
			};
			if (Namespace != Legacy)
			{
				HashSet<string> Seen = [];
				for (int i = 0; i < Count; i++)
				{
					string? Uid = Cards[i].Uid;
					if (string.IsNullOrWhiteSpace(Uid) || !Seen.Add(Uid))
						throw new InvalidDataException();

					int Bits = Flags[i] - '0';
					if ((Bits & 1) != 0)
						Info.Blocked.Add(Uid);
					if ((Bits & 2) != 0)
						Info.Stopped.Add(Uid);
					if ((Bits & 4) != 0)
						Info.Automatic.Add(Uid);
				}
			}

			return Info;
		}

		/// <summary>
		/// No backup.
		/// </summary>
		public static ContactBackupInfo None { get; } = new(false, 0, DateTime.MinValue, string.Empty);
	}
}
