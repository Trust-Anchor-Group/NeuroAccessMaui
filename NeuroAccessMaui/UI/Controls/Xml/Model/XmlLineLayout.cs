using System.Globalization;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Lays out a line of XML for a monospace font: its number in a gutter, its pieces marked where a search matches, and
	/// rows that wrap with a hanging indent, so a long line goes on two levels further in than it starts.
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
		/// The longest line that is wrapped into rows here. A longer line, such as a run of base64 for an image, stays one
		/// piece that the label wraps without the hanging indent, so it isn't drawn as thousands of pieces.
		/// </summary>
		public const int MaxWrappedLength = 2000;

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
		/// Lays out a line: its number, right-aligned in the gutter, then its pieces, marked by the search and wrapped into
		/// rows of at most <paramref name="Columns"/> characters, gutter included. A row breaks after a space in its second
		/// half, else in the middle of a word. Rows after the first start with spaces up to the line's indentation plus
		/// <see cref="Hang"/>.
		/// </summary>
		/// <param name="Tokens">The line's pieces.</param>
		/// <param name="Marks">The parts of the line a search marks, by position in the line, in order.</param>
		/// <param name="Number">The line's number.</param>
		/// <param name="NumberWidth">The width of the gutter, from <see cref="NumberWidth(int)"/>.</param>
		/// <param name="Columns">How many characters fit on a row, or 0 or less to keep the line on one row. A line longer
		/// than <see cref="MaxWrappedLength"/> also keeps one row.</param>
		/// <returns>The pieces to show, in order. A new row starts with a piece that starts with a line break.</returns>
		public static IReadOnlyList<XmlTextToken> Layout(IReadOnlyList<XmlTextToken> Tokens, IReadOnlyList<XmlTextRange> Marks,
			int Number, int NumberWidth, int Columns)
		{
			List<XmlTextToken> Marked = ApplyMarks(Tokens, Marks);
			int Indent = TakeIndent(Marked);
			int Gutter = NumberWidth + GutterGap;
			int TextColumns = Columns - Gutter;

			List<XmlTextToken> Result =
			[
				new XmlTextToken(XmlTokenKind.LineNumber,
					Number.ToString(CultureInfo.InvariantCulture).PadLeft(NumberWidth) + new string(' ', GutterGap))
			];

			if (Columns <= 0 || TextColumns <= 0 || Marked.Sum(Token => Token.Text.Length) > MaxWrappedLength)
			{
				AddSpaces(Result, Indent);
				Result.AddRange(Marked);
				return Result;
			}

			Indent = Math.Min(Indent, Math.Max(0, TextColumns - Hang - MinRowLength));
			int FirstRoom = Math.Max(1, TextColumns - Indent);
			int NextRoom = Math.Max(1, TextColumns - Indent - Hang);
			string Text = string.Concat(Marked.Select(Token => Token.Text));
			List<int> Breaks = BreakPoints(Text, FirstRoom, NextRoom);

			AddSpaces(Result, Indent);

			int Position = 0;
			int TokenIndex = 0;
			int TokenOffset = 0;

			for (int Row = 0; Row <= Breaks.Count; Row++)
			{
				int RowEnd = Row < Breaks.Count ? Breaks[Row] : Text.Length;

				if (Row > 0)
				{
					Result.Add(new XmlTextToken(XmlTokenKind.LineNumber,
						"\n" + new string(' ', Gutter + Indent + Hang)));
				}

				while (Position < RowEnd && TokenIndex < Marked.Count)
				{
					XmlTextToken Token = Marked[TokenIndex];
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
		/// Finds where the rows of a text break: after a space in the second half of a row, else where the row is full.
		/// </summary>
		/// <param name="Text">The text, without its indentation.</param>
		/// <param name="FirstRoom">How many characters fit on the first row.</param>
		/// <param name="NextRoom">How many characters fit on each row after it.</param>
		/// <returns>The positions where new rows start.</returns>
		private static List<int> BreakPoints(string Text, int FirstRoom, int NextRoom)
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

				Breaks.Add(Break);
				Start = Break;
				Room = NextRoom;
			}

			return Breaks;
		}

		/// <summary>
		/// Splits a line's pieces where a search marks parts of it, and marks those parts.
		/// </summary>
		/// <param name="Tokens">The line's pieces.</param>
		/// <param name="Marks">The marked parts, by position in the line, in order.</param>
		/// <returns>The pieces, split and marked.</returns>
		private static List<XmlTextToken> ApplyMarks(IReadOnlyList<XmlTextToken> Tokens, IReadOnlyList<XmlTextRange> Marks)
		{
			if (Marks.Count == 0)
				return [.. Tokens];

			List<XmlTextToken> Result = [];
			int Position = 0;

			foreach (XmlTextToken Token in Tokens)
			{
				int Offset = 0;

				while (Offset < Token.Text.Length)
				{
					int At = Position + Offset;
					XmlTextRange? Mark = Marks.FirstOrDefault(Range => Range.Start <= At && At < Range.End);
					int End;

					if (Mark is not null)
						End = Math.Min(Mark.End, Position + Token.Text.Length);
					else
					{
						XmlTextRange? Next = Marks.FirstOrDefault(Range => Range.Start > At);
						End = Math.Min(Next?.Start ?? int.MaxValue, Position + Token.Text.Length);
					}

					Result.Add(new XmlTextToken(Token.Kind, Token.Text.Substring(Offset, End - At),
						Mark?.Mark ?? XmlMarkKind.None));
					Offset = End - Position;
				}

				Position += Token.Text.Length;
			}

			return Result;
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

				while (Spaces < First.Text.Length && First.Text[Spaces] == ' ' && First.Mark == XmlMarkKind.None)
					Spaces++;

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
