using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A line of the text of XML: its number, its pieces in their colours, the parts a search marks, and if it is the line
	/// of the part that was open in the details. A long press copies the line.
	/// </summary>
	/// <param name="Owner">The state of the XML view.</param>
	/// <param name="Number">The line's number, from 1.</param>
	/// <param name="NumberWidth">The width of the gutter for the line numbers.</param>
	/// <param name="Tokens">The line's pieces in their colours.</param>
	/// <param name="Raw">The line as it is written, which a long press copies.</param>
	public sealed partial class XmlLineItem(XmlViewState Owner, int Number, int NumberWidth, IReadOnlyList<XmlTextToken> Tokens,
		string Raw) : ObservableObject
	{
		/// <summary>
		/// The state of the XML view.
		/// </summary>
		public XmlViewState Owner { get; } = Owner;

		/// <summary>
		/// The line's number, from 1.
		/// </summary>
		public int Number { get; } = Number;

		/// <summary>
		/// The line as it is written, which a long press copies.
		/// </summary>
		public string Raw { get; } = Raw;

		/// <summary>
		/// If the line is the start of the part that was open in the details, which is tinted with a bar at its start.
		/// </summary>
		[ObservableProperty]
		private bool isHighlighted;

		/// <summary>
		/// The parts of the line a search marks.
		/// </summary>
		[ObservableProperty]
		private IReadOnlyList<XmlTextRange> marks = [];

		/// <summary>
		/// How many characters fit on a row, or 0 when it isn't known yet.
		/// </summary>
		[ObservableProperty]
		private int columns;

		/// <summary>
		/// Lays the line out in rows for the monospace font: its number, its pieces, and rows that wrap with a hanging
		/// indent.
		/// </summary>
		/// <returns>The pieces to show. A new row starts with a piece that starts with a line break.</returns>
		public IReadOnlyList<XmlTextToken> Layout()
		{
			return XmlLineLayout.Layout(Tokens, this.Marks, this.Number, NumberWidth, this.Columns);
		}
	}
}
