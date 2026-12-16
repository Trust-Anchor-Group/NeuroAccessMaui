namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A match of a search in the details of XML: a value or a part row whose label or text has the term.
	/// </summary>
	/// <param name="Level">The level the value or row is in.</param>
	/// <param name="Label">The label of the value, or the name of the part.</param>
	/// <param name="Text">The value, or the part's preview.</param>
	/// <param name="Value">The value, or null for a part.</param>
	/// <param name="Part">The part, or null for a value.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlSearchMatch(XmlLevel Level, string Label, string Text, XmlValue? Value, XmlPart? Part)
	{
		/// <summary>
		/// The level the value or row is in.
		/// </summary>
		public XmlLevel Level { get; } = Level;

		/// <summary>
		/// The path of the level, such as "Entry 1 › Service request › Reason 1".
		/// </summary>
		public string Path => this.Level.Path;

		/// <summary>
		/// The label of the value, or the name of the part.
		/// </summary>
		public string Label { get; } = Label;

		/// <summary>
		/// The value, or the part's preview.
		/// </summary>
		public string Text { get; } = Text;

		/// <summary>
		/// The value, or null for a part.
		/// </summary>
		public XmlValue? Value { get; } = Value;

		/// <summary>
		/// The part, or null for a value.
		/// </summary>
		public XmlPart? Part { get; } = Part;
	}
}
