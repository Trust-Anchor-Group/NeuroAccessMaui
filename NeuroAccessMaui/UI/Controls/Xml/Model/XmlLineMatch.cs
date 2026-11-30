namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A match of a search in the text of XML.
	/// </summary>
	/// <param name="Line">The line, counted from 1.</param>
	/// <param name="Start">Where the match starts in the line, counted from 0.</param>
	/// <param name="Length">The match's length.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlLineMatch(int Line, int Start, int Length)
	{
		/// <summary>
		/// The line, counted from 1.
		/// </summary>
		public int Line { get; } = Line;

		/// <summary>
		/// Where the match starts in the line, counted from 0.
		/// </summary>
		public int Start { get; } = Start;

		/// <summary>
		/// The match's length.
		/// </summary>
		public int Length { get; } = Length;
	}
}
