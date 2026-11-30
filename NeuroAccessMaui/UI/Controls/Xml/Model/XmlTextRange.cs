namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A part of a line of XML that a search marks.
	/// </summary>
	/// <param name="Start">Where the part starts in the line, counted from 0.</param>
	/// <param name="Length">The part's length.</param>
	/// <param name="Mark">How the part is marked.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlTextRange(int Start, int Length, XmlMarkKind Mark)
	{
		/// <summary>
		/// Where the part starts in the line, counted from 0.
		/// </summary>
		public int Start { get; } = Start;

		/// <summary>
		/// The part's length.
		/// </summary>
		public int Length { get; } = Length;

		/// <summary>
		/// Where the part ends in the line: the position after its last character.
		/// </summary>
		public int End => this.Start + this.Length;

		/// <summary>
		/// How the part is marked.
		/// </summary>
		public XmlMarkKind Mark { get; } = Mark;
	}
}
