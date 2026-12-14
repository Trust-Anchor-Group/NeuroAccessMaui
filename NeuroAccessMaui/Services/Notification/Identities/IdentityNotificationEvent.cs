using System.Text;
using System.Xml;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.Services.Notification.Identities
{
	/// <summary>
	/// Abstract base class of Identity notification events.
	/// </summary>
	public abstract class IdentityNotificationEvent : NotificationEvent
	{
		private LegalIdentity? identity;

		/// <summary>
		/// Full JID of requestor.
		/// </summary>
		public string? RequestorFullJid { get; }

		/// <summary>
		/// Legal identity of petitioned signatory.
		/// </summary>
		public string? SignatoryIdentityId { get; }

		/// <summary>
		/// Petition ID
		/// </summary>
		public string? PetitionId { get; }

		/// <summary>
		/// Purpose
		/// </summary>
		public string? Purpose { get; }

		/// <summary>
		/// Content to sign.
		/// </summary>
		public byte[]? ContentToSign { get; }

		/// <summary>
		/// XML of identity.
		/// </summary>
		public string? IdentityXml { get; set; }

		/// <summary>
		/// Gets a parsed identity.
		/// </summary>
		/// <returns>Parsed identity</returns>
		public LegalIdentity? Identity
		{
			get
			{
				if (this.identity is null && !string.IsNullOrEmpty(this.IdentityXml))
				{
					XmlDocument Doc = new()
					{
						PreserveWhitespace = true
					};
					Doc.LoadXml(this.IdentityXml);

					this.identity = LegalIdentity.Parse(Doc.DocumentElement);
				}

				return this.identity;
			}

			set
			{
				this.identity = value;

				if (value is null)
					this.IdentityXml = null;
				else
				{
					StringBuilder Xml = new();
					value.Serialize(Xml, true, true, true, true, true, true, true);
					this.IdentityXml = Xml.ToString();
				}
			}
		}
	}
}
