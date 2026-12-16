using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A row of the text of XML: all of a short line, or a part of a long one. The line's first row shows its number; the
	/// rows after it line up with its text. A row with the chip of a long value opens it, or folds it again, on a tap, and a
	/// long press copies the whole line.
	/// </summary>
	/// <param name="Owner">The state of the XML view.</param>
	/// <param name="Line">The line the row is part of.</param>
	/// <param name="Parts">The row's parts: stretches of the line's text and chips.</param>
	/// <param name="IsFirst">If the row is the line's first, which shows its number.</param>
	/// <param name="NumberWidth">The width of the gutter for the line numbers.</param>
	public sealed partial class XmlLineItem(XmlViewState Owner, XmlLineState Line, IReadOnlyList<XmlLinePart> Parts, bool IsFirst,
		int NumberWidth) : ObservableObject
	{
		/// <summary>
		/// The state of the XML view.
		/// </summary>
		public XmlViewState Owner { get; } = Owner;

		/// <summary>
		/// The line the row is part of.
		/// </summary>
		public XmlLineState Line { get; } = Line;

		/// <summary>
		/// The row's parts: stretches of the line's text and chips.
		/// </summary>
		public IReadOnlyList<XmlLinePart> Parts { get; } = Parts;

		/// <summary>
		/// If the row is the line's first, which shows its number.
		/// </summary>
		public bool IsFirst { get; } = IsFirst;

		/// <summary>
		/// The line's number, from 1.
		/// </summary>
		public int Number => this.Line.Number;

		/// <summary>
		/// The whole line as it is written, which a long press copies.
		/// </summary>
		public string Raw => this.Line.Raw;

		/// <summary>
		/// If the row shows the chip of a long value, so a tap opens the value or folds it again.
		/// </summary>
		public bool HasChip => this.Parts.Any(Part => Part.IsChip);

		/// <summary>
		/// The gutter: the line's number on its first row, and spaces as wide on the rows after it.
		/// </summary>
		public string Gutter => XmlLineLayout.Gutter(this.Number, NumberWidth, this.IsFirst);

		/// <summary>
		/// What screen readers say a tap does on a row with a chip: "Show all" while the value is folded, "Show less" while
		/// it is open.
		/// </summary>
		public string Hint => !this.HasChip
			? string.Empty
			: this.Line.IsOpen
				? ServiceRef.Localizer[nameof(AppResources.ShowLess)]
				: ServiceRef.Localizer[nameof(AppResources.XmlViewShowAll)];

		/// <summary>
		/// If the row is the start of the part that was open in the details, which is tinted with a bar at its start.
		/// </summary>
		[ObservableProperty]
		private bool isHighlighted;

		/// <summary>
		/// The parts of the line a search marks, by position in the line.
		/// </summary>
		[ObservableProperty]
		private IReadOnlyList<XmlTextRange> marks = [];

		/// <summary>
		/// How many characters fit on a row, gutter included, or 0 when it isn't known yet.
		/// </summary>
		[ObservableProperty]
		private int columns;

		/// <summary>
		/// Lays the row out for the monospace font: its pieces, in their colours or as plain text, with its chips and search
		/// marks. A coloured row wraps with a hanging indent.
		/// </summary>
		/// <returns>The pieces to show. A new row starts with a piece that starts with a line break.</returns>
		public IReadOnlyList<XmlTextToken> Layout()
		{
			List<XmlTextToken> Tokens = XmlLineLayout.RowTokens(this.Line.Shown, this.Line.Colours, this.Parts, this.Line.IsPlain,
				this.Line.IsOpen, this.Marks, this.ChipText);

			if (this.Line.IsPlain)
				return Tokens;

			int TextColumns = this.Columns > 0 ? this.Columns - this.Gutter.Length : 0;
			return XmlLineLayout.Layout(Tokens, Math.Max(TextColumns, 0));
		}

		/// <summary>
		/// Gets the words on the chip of a long value: what the value holds while it is folded, such as "Image, 74 KB", and
		/// "Show less" while it is open.
		/// </summary>
		/// <param name="Fold">The value.</param>
		/// <returns>The words.</returns>
		private string ChipText(XmlFold Fold)
		{
			return this.Line.IsOpen ? ServiceRef.Localizer[nameof(AppResources.ShowLess)] : this.Owner.FoldLabel(Fold);
		}
	}
}
