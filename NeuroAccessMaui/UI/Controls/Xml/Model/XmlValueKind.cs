namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// What a value in the details of XML is, which decides how it is drawn and what a tap does.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum XmlValueKind
	{
		/// <summary>
		/// Text, a number, a code, or a date, a duration or a yes or no written for people.
		/// </summary>
		Text,

		/// <summary>
		/// A web address, which a tap opens.
		/// </summary>
		Link,

		/// <summary>
		/// A long run of base64, shown as a chip with its size.
		/// </summary>
		Binary,

		/// <summary>
		/// The value of a contract's parameter that the XML refers to, marked as taken from the contract.
		/// </summary>
		Parameter,

		/// <summary>
		/// The people who signed in a role that the XML refers to, which a tap opens.
		/// </summary>
		Role,

		/// <summary>
		/// A role the XML refers to that nobody has signed in yet.
		/// </summary>
		RoleWaiting
	}
}
