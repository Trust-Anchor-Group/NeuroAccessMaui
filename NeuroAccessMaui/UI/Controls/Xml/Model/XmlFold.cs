namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A long value in a line of the text of XML, the text of an element or the value of an attribute, which shows folded
	/// as a chip until it is opened.
	/// </summary>
	/// <param name="Start">Where the value starts in the line, counted from 0, after an attribute value's quote.</param>
	/// <param name="Length">The value's length, without quotes.</param>
	/// <param name="Kind">What the value holds.</param>
	/// <param name="Size">The size the chip shows: the decoded bytes of base64, or the characters of text.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlFold(int Start, int Length, XmlFoldKind Kind, long Size)
	{
		/// <summary>
		/// Where the value starts in the line, counted from 0.
		/// </summary>
		public int Start { get; } = Start;

		/// <summary>
		/// The value's length.
		/// </summary>
		public int Length { get; } = Length;

		/// <summary>
		/// Where the value ends in the line: the position after its last character.
		/// </summary>
		public int End => this.Start + this.Length;

		/// <summary>
		/// What the value holds.
		/// </summary>
		public XmlFoldKind Kind { get; } = Kind;

		/// <summary>
		/// The size the chip shows: the decoded bytes of base64, or the characters of text.
		/// </summary>
		public long Size { get; } = Size;

		/// <summary>
		/// Checks if a part of the line overlaps the value.
		/// </summary>
		/// <param name="Range">The part, by position in the line.</param>
		/// <returns>If they overlap.</returns>
		public bool Overlaps(XmlTextRange Range)
		{
			return Range.Start < this.End && this.Start < Range.End;
		}
	}
}
