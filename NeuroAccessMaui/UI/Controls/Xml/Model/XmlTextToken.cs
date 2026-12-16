namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A piece of a line of XML in one colour, and how a search marks it.
	/// </summary>
	/// <param name="Kind">What the piece is, which decides its colour.</param>
	/// <param name="Text">The text.</param>
	/// <param name="Mark">How a search marks the piece.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlTextToken(XmlTokenKind Kind, string Text, XmlMarkKind Mark = XmlMarkKind.None)
	{
		/// <summary>
		/// What the piece is, which decides its colour.
		/// </summary>
		public XmlTokenKind Kind { get; } = Kind;

		/// <summary>
		/// The text.
		/// </summary>
		public string Text { get; } = Text;

		/// <summary>
		/// How a search marks the piece.
		/// </summary>
		public XmlMarkKind Mark { get; } = Mark;
	}
}
