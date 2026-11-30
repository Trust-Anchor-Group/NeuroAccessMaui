using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A search match as a row of the matches card: the path of its level, then its label and its value, with the term
	/// marked where it is found. A tap opens the level and marks the value or part.
	/// </summary>
	public sealed class XmlMatchItem : XmlCardItem
	{
		/// <summary>
		/// How many characters of a long value are shown before the term.
		/// </summary>
		private const int contextBefore = 32;

		/// <summary>
		/// Creates the row of a search match.
		/// </summary>
		/// <param name="Owner">The state of the XML view.</param>
		/// <param name="Match">The match.</param>
		/// <param name="Term">The term searched for.</param>
		public XmlMatchItem(XmlViewState Owner, XmlSearchMatch Match, string Term)
			: base(Owner)
		{
			this.Match = Match;

			(this.LabelBefore, this.LabelHit, this.LabelAfter) = Split(Match.Label, Term, false);
			(this.TextBefore, this.TextHit, this.TextAfter) = this.LabelHit.Length > 0
				? (Match.Text, string.Empty, string.Empty)
				: Split(Match.Text, Term, true);
		}

		/// <summary>
		/// The match.
		/// </summary>
		public XmlSearchMatch Match { get; }

		/// <summary>
		/// The path of the level the match is in, such as "Entry 1 › Service request".
		/// </summary>
		public string Path => this.Match.Path;

		/// <summary>
		/// The label before the term.
		/// </summary>
		public string LabelBefore { get; }

		/// <summary>
		/// The term as the label writes it, or an empty string when the label doesn't have it.
		/// </summary>
		public string LabelHit { get; }

		/// <summary>
		/// The label after the term, with the space before the value.
		/// </summary>
		public string LabelAfter { get; }

		/// <summary>
		/// The value before the term, from a little before it when the value is long.
		/// </summary>
		public string TextBefore { get; }

		/// <summary>
		/// The term as the value writes it, or an empty string when the value doesn't have it.
		/// </summary>
		public string TextHit { get; }

		/// <summary>
		/// The value after the term.
		/// </summary>
		public string TextAfter { get; }

		/// <summary>
		/// What screen readers read for the row: the path, the label and the value.
		/// </summary>
		public string SpokenText => this.Path + ", " + this.Match.Label + ", " + this.Match.Text;

		/// <summary>
		/// Splits a text where it has the term.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Term">The term.</param>
		/// <param name="Shorten">If the text before the term is shortened when it is long.</param>
		/// <returns>The text before the term, the term as the text writes it, and the text after it. Without the term, the
		/// whole text is before it.</returns>
		private static (string Before, string Hit, string After) Split(string Text, string Term, bool Shorten)
		{
			int Start = Term.Length > 0 ? Text.IndexOf(Term, StringComparison.OrdinalIgnoreCase) : -1;

			if (Start < 0)
				return (Text, string.Empty, string.Empty);

			string Before = Text[..Start];
			if (Shorten && Before.Length > contextBefore)
				Before = "…" + Before[^contextBefore..].TrimStart();

			return (Before, Text.Substring(Start, Term.Length), Text[(Start + Term.Length)..]);
		}
	}
}
