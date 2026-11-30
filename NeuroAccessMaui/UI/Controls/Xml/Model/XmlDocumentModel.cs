namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// XML made ready to show: its text and lines, the colours of each line, and, when it is well-formed, its details.
	/// </summary>
	/// <param name="Text">The text that is shown, copied and shared: the XML indented by two spaces, as it was written when
	/// it was already indented, or as it came when it isn't well-formed.</param>
	/// <param name="Lines">The lines of <paramref name="Text"/>, as they are written.</param>
	/// <param name="ShownLines">The lines as they are shown, with each tab as two spaces.</param>
	/// <param name="Tokens">The pieces of each shown line, in one colour each.</param>
	/// <param name="Root">The details from the root element, or null when the XML isn't well-formed.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlDocumentModel(string Text, IReadOnlyList<string> Lines, IReadOnlyList<string> ShownLines,
		IReadOnlyList<XmlTextToken>[] Tokens, XmlLevel? Root)
	{
		/// <summary>
		/// The text that is shown, copied and shared.
		/// </summary>
		public string Text { get; } = Text;

		/// <summary>
		/// The lines of <see cref="Text"/>, as they are written.
		/// </summary>
		public IReadOnlyList<string> Lines { get; } = Lines;

		/// <summary>
		/// The lines as they are shown, with each tab as two spaces.
		/// </summary>
		public IReadOnlyList<string> ShownLines { get; } = ShownLines;

		/// <summary>
		/// The pieces of each shown line, in one colour each.
		/// </summary>
		public IReadOnlyList<XmlTextToken>[] Tokens { get; } = Tokens;

		/// <summary>
		/// The details from the root element, or null when the XML isn't well-formed.
		/// </summary>
		public XmlLevel? Root { get; } = Root;

		/// <summary>
		/// If the XML is well-formed, so it has details.
		/// </summary>
		public bool IsWellFormed => this.Root is not null;
	}
}
