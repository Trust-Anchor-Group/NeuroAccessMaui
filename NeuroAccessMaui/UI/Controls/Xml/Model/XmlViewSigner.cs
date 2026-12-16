namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Someone who signed a contract in a role, as the XML of the contract shows them where it refers to the role.
	/// </summary>
	/// <param name="Name">The name to show, such as "Elin Berg", or "You".</param>
	/// <param name="LegalId">The ID they signed with, which a tap on their name opens.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlViewSigner(string Name, string LegalId)
	{
		/// <summary>
		/// The name to show, such as "Elin Berg", or "You".
		/// </summary>
		public string Name { get; } = Name;

		/// <summary>
		/// The ID they signed with, which a tap on their name opens.
		/// </summary>
		public string LegalId { get; } = LegalId;
	}
}
