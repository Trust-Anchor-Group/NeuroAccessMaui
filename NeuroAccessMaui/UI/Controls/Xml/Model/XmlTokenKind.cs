namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// What a piece of a line of XML is, which decides its colour.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum XmlTokenKind
	{
		/// <summary>
		/// Text between elements, spaces and equals signs, and every piece of text that isn't valid XML.
		/// </summary>
		Text,

		/// <summary>
		/// An element's name and its brackets, such as <c>&lt;code</c> and <c>/&gt;</c>.
		/// </summary>
		Element,

		/// <summary>
		/// An attribute's name, such as <c>value</c>.
		/// </summary>
		AttributeName,

		/// <summary>
		/// An attribute's value with its quotes, such as <c>"46305-9"</c>.
		/// </summary>
		AttributeValue,

		/// <summary>
		/// A comment, with its <c>&lt;!--</c> and <c>--&gt;</c>.
		/// </summary>
		Comment,

		/// <summary>
		/// The spaces in front of a wrapped row.
		/// </summary>
		LineNumber,

		/// <summary>
		/// The chip of a long value, such as "Image, 74 KB", which opens the value, or the chip in front of an open value,
		/// which folds it again.
		/// </summary>
		Fold
	}
}
