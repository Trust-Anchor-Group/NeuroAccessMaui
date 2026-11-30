using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A line of the text of XML: its text, its colours, its long values and if they are open, the parts a search marks,
	/// and the rows it is shown in.
	/// </summary>
	/// <param name="Number">The line's number, from 1.</param>
	/// <param name="Raw">The line as it is written, which Copy line copies.</param>
	/// <param name="Shown">The line as it is shown, with each tab as two spaces.</param>
	/// <param name="Colours">The pieces of the shown line in their colours.</param>
	/// <param name="Folds">The long values of the shown line, which fold.</param>
	public sealed class XmlLineState(int Number, string Raw, string Shown, IReadOnlyList<XmlTextToken> Colours,
		IReadOnlyList<XmlFold> Folds)
	{
		/// <summary>
		/// The line's number, from 1.
		/// </summary>
		public int Number { get; } = Number;

		/// <summary>
		/// The line as it is written, which Copy line copies.
		/// </summary>
		public string Raw { get; } = Raw;

		/// <summary>
		/// The line as it is shown, with each tab as two spaces.
		/// </summary>
		public string Shown { get; } = Shown;

		/// <summary>
		/// The pieces of the shown line in their colours.
		/// </summary>
		public IReadOnlyList<XmlTextToken> Colours { get; } = Colours;

		/// <summary>
		/// The long values of the shown line, which fold.
		/// </summary>
		public IReadOnlyList<XmlFold> Folds { get; } = Folds;

		/// <summary>
		/// If the line has long values to fold and open.
		/// </summary>
		public bool CanFold => this.Folds.Count > 0;

		/// <summary>
		/// If the line's long values are open.
		/// </summary>
		public bool IsOpen { get; set; }

		/// <summary>
		/// If the line shows more text than a row holds, so it is plain text without colours.
		/// </summary>
		public bool IsPlain { get; set; }

		/// <summary>
		/// The parts of the line a search marks, by position in the line, in order.
		/// </summary>
		public IReadOnlyList<XmlTextRange> Marks { get; set; } = [];

		/// <summary>
		/// The rows the line is shown in, in order.
		/// </summary>
		public IReadOnlyList<XmlLineItem> Rows { get; set; } = [];

		/// <summary>
		/// Checks if a search match lies in a long value that is folded, so the line must open to show it.
		/// </summary>
		/// <param name="Match">The match.</param>
		/// <returns>If the match is hidden in a folded value.</returns>
		public bool HidesMatch(XmlTextRange Match)
		{
			return XmlLineRows.Hides(this.Folds, this.IsOpen, Match);
		}

		/// <summary>
		/// Finds the row that shows a place in the line: the row whose text holds it, or the row with the chip of the folded
		/// value it is in.
		/// </summary>
		/// <param name="Position">The place, counted from 0.</param>
		/// <returns>The row, or the line's first row when no row holds the place.</returns>
		public XmlLineItem? RowAt(int Position)
		{
			if (this.Rows.Count == 0)
				return null;

			return this.Rows[XmlLineRows.RowOf([.. this.Rows.Select(Row => Row.Parts)], this.IsOpen, Position)];
		}
	}
}
