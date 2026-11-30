using System.Globalization;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Lays out a row of the text of XML for a monospace font: the line's number in a gutter on its first row, and the
	/// row's pieces, coloured, with each long value as a chip, and marked where a search matches. A line short enough to be
	/// coloured wraps with a hanging indent, so a long line goes on two levels further in than it starts.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Every character of a monospace font is equally wide, so rows
	/// line up when they start with spaces.
	/// </remarks>
	public static class XmlLineLayout
	{
		/// <summary>
		/// The spaces between the line's number and its text.
		/// </summary>
		public const int GutterGap = 2;

		/// <summary>
		/// How much further in than the line a wrapped row starts: two levels of indentation.
		/// </summary>
		public const int Hang = 4;

		/// <summary>
		/// The fewest characters a row keeps for text. A line indented deeper gives up some of its indentation.
		/// </summary>
		public const int MinRowLength = 16;

		/// <summary>
		/// The space that pads a chip at each end and joins its words, so its tint reaches past the words and it isn't
		/// wrapped inside.
		/// </summary>
		public const char ChipSpace = '\u00A0';

		/// <summary>
		/// Gets the width of the gutter for the line numbers of a text: the digits of its last line's number.
		/// </summary>
		/// <param name="LineCount">How many lines the text has.</param>
		/// <returns>The number of characters.</returns>
		public static int NumberWidth(int LineCount)
		{
			return Math.Max(1, LineCount).ToString(CultureInfo.InvariantCulture).Length;
		}

		/// <summary>
		/// Gets the gutter of a row: the line's number, right-aligned, on its first row, and spaces as wide on the rows after
		/// it, so they line up. Both end with <see cref="GutterGap"/> spaces.
		/// </summary>
		/// <param name="Number">The line's number.</param>
		/// <param name="NumberWidth">The width of the numbers, from <see cref="NumberWidth(int)"/>.</param>
		/// <param name="IsFirst">If the row is the line's first.</param>
		/// <returns>The gutter.</returns>
		public static string Gutter(int Number, int NumberWidth, bool IsFirst)
		{
			string Shown = IsFirst ? Number.ToString(CultureInfo.InvariantCulture) : string.Empty;
			return Shown.PadLeft(NumberWidth) + new string(' ', GutterGap);
		}

		/// <summary>
		/// Gets the pieces of a row: the line's text of each part, in its colours or as plain text, and the chip of each long
		/// value, with the parts a search marks split out and marked. A folded chip is marked when a search matches inside
		/// its value.
		/// </summary>
		/// <param name="Line">The line, as it is shown.</param>
		/// <param name="Colours">The line's pieces in their colours.</param>
		/// <param name="Parts">The row's parts.</param>
		/// <param name="IsPlain">If the line is shown as plain text, without colours.</param>
		/// <param name="IsOpen">If the line's long values are open, so their chips fold them again.</param>
		/// <param name="Marks">The parts of the line a search marks, by position in the line, in order.</param>
		/// <param name="ChipText">Gives the words on the chip of a long value.</param>
		/// <returns>The pieces, in order.</returns>
		public static List<XmlTextToken> RowTokens(string Line, IReadOnlyList<XmlTextToken> Colours, IReadOnlyList<XmlLinePart> Parts,
			bool IsPlain, bool IsOpen, IReadOnlyList<XmlTextRange> Marks, Func<XmlFold, string> ChipText)
		{
			List<XmlTextToken> Result = [];

			foreach (XmlLinePart Part in Parts)
			{
				if (Part.Fold is XmlFold Fold)
				{
					XmlMarkKind Mark = IsOpen ? XmlMarkKind.None : ChipMark(Fold, Marks);
					string Words = ChipText(Fold).Replace(' ', ChipSpace);
					Result.Add(new XmlTextToken(XmlTokenKind.Fold, ChipSpace + Words + ChipSpace, Mark));
				}
				else if (IsPlain)
					AddMarked(Result, XmlTokenKind.Text, Line, Part.Start, Part.End, Marks);
				else
				{
					int Position = 0;

					foreach (XmlTextToken Token in Colours)
					{
						int Start = Math.Max(Position, Part.Start);
						int End = Math.Min(Position + Token.Text.Length, Part.End);

						if (Start < End)
							AddMarked(Result, Token.Kind, Line, Start, End, Marks);

						Position += Token.Text.Length;
						if (Position >= Part.End)
							break;
					}
				}
			}

			return Result;
		}

		/// <summary>
		/// Wraps the pieces of a coloured row into rows of at most <paramref name="Columns"/> characters. A row breaks after a
		/// space in its second half, else in the middle of a word, but not inside a chip that fits on a row. Rows after the
		/// first start with spaces up to the line's indentation plus <see cref="Hang"/>.
		/// </summary>
		/// <param name="Tokens">The row's pieces, from <see cref="RowTokens"/>.</param>
		/// <param name="Columns">How many characters fit on a row of text, or 0 or less to keep the row whole. A row longer
		/// than <see cref="XmlLineRows.MaxRowLength"/> is also kept whole.</param>
		/// <returns>The pieces to show, in order. A new row starts with a piece that starts with a line break.</returns>
		public static IReadOnlyList<XmlTextToken> Layout(IReadOnlyList<XmlTextToken> Tokens, int Columns)
		{
			List<XmlTextToken> Pieces = [.. Tokens];
			int Indent = TakeIndent(Pieces);
			List<XmlTextToken> Result = [];

			if (Columns <= 0 || Pieces.Sum(Token => Token.Text.Length) > XmlLineRows.MaxRowLength)
			{
				AddSpaces(Result, Indent);
				Result.AddRange(Pieces);
				return Result;
			}

			Indent = Math.Min(Indent, Math.Max(0, Columns - Hang - MinRowLength));
			int FirstRoom = Math.Max(1, Columns - Indent);
			int NextRoom = Math.Max(1, Columns - Indent - Hang);
			string Text = string.Concat(Pieces.Select(Token => Token.Text));
			List<int> Breaks = BreakPoints(Text, FirstRoom, NextRoom, ChipRanges(Pieces));

			AddSpaces(Result, Indent);

			int Position = 0;
			int TokenIndex = 0;
			int TokenOffset = 0;

			for (int Row = 0; Row <= Breaks.Count; Row++)
			{
				int RowEnd = Row < Breaks.Count ? Breaks[Row] : Text.Length;

				if (Row > 0)
					Result.Add(new XmlTextToken(XmlTokenKind.LineNumber, "\n" + new string(' ', Indent + Hang)));

				while (Position < RowEnd && TokenIndex < Pieces.Count)
				{
					XmlTextToken Token = Pieces[TokenIndex];
					int Take = Math.Min(Token.Text.Length - TokenOffset, RowEnd - Position);

					Result.Add(new XmlTextToken(Token.Kind, Token.Text.Substring(TokenOffset, Take), Token.Mark));
					Position += Take;
					TokenOffset += Take;

					if (TokenOffset >= Token.Text.Length)
					{
						TokenIndex++;
						TokenOffset = 0;
					}
				}
			}

			return Result;
		}

		/// <summary>
		/// Gets how a folded chip is marked: as the current match when the search is at a match in its value, as a match when
		/// the search matches in its value, and not at all otherwise.
		/// </summary>
		/// <param name="Fold">The chip's value.</param>
		/// <param name="Marks">The parts of the line a search marks.</param>
		/// <returns>The mark.</returns>
		private static XmlMarkKind ChipMark(XmlFold Fold, IReadOnlyList<XmlTextRange> Marks)
		{
			XmlMarkKind Result = XmlMarkKind.None;

			foreach (XmlTextRange Mark in Marks)
			{
				if (!Fold.Overlaps(Mark))
					continue;

				if (Mark.Mark == XmlMarkKind.Current)
					return XmlMarkKind.Current;

				Result = XmlMarkKind.Match;
			}

			return Result;
		}

		/// <summary>
		/// Adds a stretch of the line as pieces of one kind, split where a search marks parts of it, and marked.
		/// </summary>
		/// <param name="Result">The pieces to add to.</param>
		/// <param name="Kind">The kind of the pieces.</param>
		/// <param name="Line">The line.</param>
		/// <param name="Start">Where the stretch starts in the line.</param>
		/// <param name="End">Where the stretch ends in the line.</param>
		/// <param name="Marks">The marked parts of the line, in order.</param>
		private static void AddMarked(List<XmlTextToken> Result, XmlTokenKind Kind, string Line, int Start, int End,
			IReadOnlyList<XmlTextRange> Marks)
		{
			int Position = Start;

			foreach (XmlTextRange Mark in Marks)
			{
				if (Mark.End <= Position)
					continue;

				if (Mark.Start >= End)
					break;

				int MarkStart = Math.Max(Mark.Start, Position);
				int MarkEnd = Math.Min(Mark.End, End);

				if (MarkStart > Position)
					Result.Add(new XmlTextToken(Kind, Line[Position..MarkStart]));

				Result.Add(new XmlTextToken(Kind, Line[MarkStart..MarkEnd], Mark.Mark));
				Position = MarkEnd;
			}

			if (Position < End)
				Result.Add(new XmlTextToken(Kind, Line[Position..End]));
		}

		/// <summary>
		/// Finds where the chips are in the text of a row's pieces.
		/// </summary>
		/// <param name="Tokens">The pieces.</param>
		/// <returns>The start and end of each chip.</returns>
		private static List<(int Start, int End)> ChipRanges(IReadOnlyList<XmlTextToken> Tokens)
		{
			List<(int Start, int End)> Ranges = [];
			int Position = 0;

			foreach (XmlTextToken Token in Tokens)
			{
				if (Token.Kind == XmlTokenKind.Fold)
					Ranges.Add((Position, Position + Token.Text.Length));

				Position += Token.Text.Length;
			}

			return Ranges;
		}

		/// <summary>
		/// Finds where the rows of a text break: after a space in the second half of a row, else where the row is full. A
		/// break inside a chip moves to the chip's start, unless the chip starts the row.
		/// </summary>
		/// <param name="Text">The text, without its indentation.</param>
		/// <param name="FirstRoom">How many characters fit on the first row.</param>
		/// <param name="NextRoom">How many characters fit on each row after it.</param>
		/// <param name="Chips">Where the chips are in the text.</param>
		/// <returns>The positions where new rows start.</returns>
		private static List<int> BreakPoints(string Text, int FirstRoom, int NextRoom, List<(int Start, int End)> Chips)
		{
			List<int> Breaks = [];
			int Start = 0;
			int Room = FirstRoom;

			while (Text.Length - Start > Room)
			{
				int Break = Start + Room;
				int Space = Text.LastIndexOf(' ', Break - 1, Room);

				if (Space >= Start + Room / 2)
					Break = Space + 1;

				foreach ((int ChipStart, int ChipEnd) in Chips)
				{
					if (ChipStart < Break && Break < ChipEnd && ChipStart > Start)
						Break = ChipStart;
				}

				Breaks.Add(Break);
				Start = Break;
				Room = NextRoom;
			}

			return Breaks;
		}

		/// <summary>
		/// Takes the spaces at the start of a line off its pieces.
		/// </summary>
		/// <param name="Tokens">The line's pieces, which lose their leading spaces.</param>
		/// <returns>How many spaces were taken.</returns>
		private static int TakeIndent(List<XmlTextToken> Tokens)
		{
			int Indent = 0;

			while (Tokens.Count > 0)
			{
				XmlTextToken First = Tokens[0];
				int Spaces = 0;

				while (Spaces < First.Text.Length && First.Text[Spaces] == ' ' && First.Mark == XmlMarkKind.None &&
					First.Kind != XmlTokenKind.Fold)
				{
					Spaces++;
				}

				Indent += Spaces;

				if (Spaces < First.Text.Length)
				{
					if (Spaces > 0)
						Tokens[0] = new XmlTextToken(First.Kind, First.Text[Spaces..], First.Mark);

					break;
				}

				Tokens.RemoveAt(0);
			}

			return Indent;
		}

		/// <summary>
		/// Adds spaces in front of a line's text.
		/// </summary>
		/// <param name="Tokens">The pieces to add to.</param>
		/// <param name="Count">How many spaces.</param>
		private static void AddSpaces(List<XmlTextToken> Tokens, int Count)
		{
			if (Count > 0)
				Tokens.Add(new XmlTextToken(XmlTokenKind.Text, new string(' ', Count)));
		}
	}
}
