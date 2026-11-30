namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// The heading of a level of the details of XML, with its caption under it, such as "Service request" and
	/// "Entry 1 of 5".
	/// </summary>
	/// <param name="Heading">The heading.</param>
	/// <param name="Caption">The caption, or an empty string.</param>
	public sealed class XmlHeadingItem(string Heading, string Caption)
	{
		/// <summary>
		/// The heading.
		/// </summary>
		public string Heading { get; } = Heading;

		/// <summary>
		/// The caption, or an empty string.
		/// </summary>
		public string Caption { get; } = Caption;

		/// <summary>
		/// If there is a caption.
		/// </summary>
		public bool HasCaption => this.Caption.Length > 0;
	}
}
