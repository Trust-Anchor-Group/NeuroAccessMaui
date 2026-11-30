namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A short line in the details of XML, such as how many matches a search found.
	/// </summary>
	/// <param name="Text">The line.</param>
	public sealed class XmlNoteItem(string Text)
	{
		/// <summary>
		/// The line.
		/// </summary>
		public string Text { get; } = Text;
	}
}
