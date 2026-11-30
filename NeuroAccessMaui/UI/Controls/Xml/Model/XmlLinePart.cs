namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A part of a row of the text of XML: a stretch of the line's text, or the chip of a long value.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlLinePart
	{
		/// <summary>
		/// Creates a part.
		/// </summary>
		/// <param name="Start">Where the text starts in the line, or the value's start for a chip.</param>
		/// <param name="Length">The text's length, or 0 for a chip.</param>
		/// <param name="Fold">The long value of a chip, or null for text.</param>
		private XmlLinePart(int Start, int Length, XmlFold? Fold)
		{
			this.Start = Start;
			this.Length = Length;
			this.Fold = Fold;
		}

		/// <summary>
		/// Where the text starts in the line, counted from 0, or where a chip's value starts.
		/// </summary>
		public int Start { get; }

		/// <summary>
		/// The text's length, or 0 for a chip.
		/// </summary>
		public int Length { get; }

		/// <summary>
		/// Where the text ends in the line: the position after its last character.
		/// </summary>
		public int End => this.Start + this.Length;

		/// <summary>
		/// The long value of a chip, or null for text.
		/// </summary>
		public XmlFold? Fold { get; }

		/// <summary>
		/// If the part is the chip of a long value.
		/// </summary>
		public bool IsChip => this.Fold is not null;

		/// <summary>
		/// Makes a part of the line's text.
		/// </summary>
		/// <param name="Start">Where the text starts in the line, counted from 0.</param>
		/// <param name="Length">The text's length.</param>
		/// <returns>The part.</returns>
		public static XmlLinePart Text(int Start, int Length)
		{
			return new XmlLinePart(Start, Length, null);
		}

		/// <summary>
		/// Makes the chip of a long value.
		/// </summary>
		/// <param name="Fold">The value.</param>
		/// <returns>The part.</returns>
		public static XmlLinePart Chip(XmlFold Fold)
		{
			return new XmlLinePart(Fold.Start, 0, Fold);
		}
	}
}
