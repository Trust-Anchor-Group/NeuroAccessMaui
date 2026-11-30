using System.Globalization;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Splits a line of the text of XML into the rows it is shown in. Its long values show as chips while they are folded;
	/// once they are open, each is shown between two chips that fold it again, so one is near wherever the value is read
	/// from. A line whose text is longer than
	/// <see cref="MaxRowLength"/> characters is cut into rows of at most that many, so a long value or minified XML stays
	/// quick to draw and scroll.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Rows are cut by characters, not by width, so they stay the same
	/// when the width changes. A cut never falls inside a surrogate pair or a sequence of combining characters, such as an
	/// emoji with a skin tone, unless one sequence alone is longer than a row. The text itself is never changed.
	/// </remarks>
	public static class XmlLineRows
	{
		/// <summary>
		/// The most characters of text a row holds. A line with more text than this is shown as plain text, without
		/// colours.
		/// </summary>
		public const int MaxRowLength = 2000;

		/// <summary>
		/// Gets the parts a line is shown as, in order, before it is cut into rows: its text, with each long value replaced
		/// by its chip while folded, or between two of its chips while open.
		/// </summary>
		/// <param name="Length">The line's length.</param>
		/// <param name="Folds">The line's long values, in order.</param>
		/// <param name="IsOpen">If the long values are open.</param>
		/// <returns>The parts.</returns>
		public static List<XmlLinePart> Parts(int Length, IReadOnlyList<XmlFold> Folds, bool IsOpen)
		{
			List<XmlLinePart> Parts = [];
			int Position = 0;

			foreach (XmlFold Fold in Folds)
			{
				if (Fold.Start > Position)
					Parts.Add(XmlLinePart.Text(Position, Fold.Start - Position));

				Parts.Add(XmlLinePart.Chip(Fold));

				if (IsOpen)
				{
					Parts.Add(XmlLinePart.Text(Fold.Start, Fold.Length));
					Parts.Add(XmlLinePart.Chip(Fold));
				}

				Position = Fold.End;
			}

			if (Length > Position)
				Parts.Add(XmlLinePart.Text(Position, Length - Position));

			return Parts;
		}

		/// <summary>
		/// Gets how many characters of the line's text are shown.
		/// </summary>
		/// <param name="Parts">The parts the line is shown as.</param>
		/// <returns>The characters, without the chips.</returns>
		public static int ShownLength(IReadOnlyList<XmlLinePart> Parts)
		{
			int Length = 0;

			foreach (XmlLinePart Part in Parts)
				Length += Part.Length;

			return Length;
		}

		/// <summary>
		/// Checks if a line is shown as plain text, without colours: more than <see cref="MaxRowLength"/> characters of its
		/// text are shown.
		/// </summary>
		/// <param name="Parts">The parts the line is shown as.</param>
		/// <returns>If it is plain.</returns>
		public static bool IsPlain(IReadOnlyList<XmlLinePart> Parts)
		{
			return ShownLength(Parts) > MaxRowLength;
		}

		/// <summary>
		/// Cuts the parts of a line into rows of at most <see cref="MaxRowLength"/> characters of text each. Chips take no
		/// room, and stay whole.
		/// </summary>
		/// <param name="Line">The line, as it is shown.</param>
		/// <param name="Parts">The parts the line is shown as.</param>
		/// <returns>The rows, each with its parts, at least one.</returns>
		public static List<List<XmlLinePart>> Split(string Line, IReadOnlyList<XmlLinePart> Parts)
		{
			List<List<XmlLinePart>> Rows = [[]];
			int Room = MaxRowLength;

			foreach (XmlLinePart Part in Parts)
			{
				if (Part.IsChip)
				{
					Rows[^1].Add(Part);
					continue;
				}

				int Position = Part.Start;

				while (Position < Part.End)
				{
					if (Room == 0)
					{
						Rows.Add([]);
						Room = MaxRowLength;
					}

					int Cut = Part.End - Position <= Room ? Part.End : CutAt(Line, Position, Part.End, Room);

					if (Cut == Position)
					{
						// Not even one sequence fits in what is left of the row: it starts the next row, and a sequence longer
						// than a whole row is cut where a row is full.
						if (Room < MaxRowLength)
						{
							Room = 0;
							continue;
						}

						Cut = ForcedCut(Line, Position + Room);
					}

					Rows[^1].Add(XmlLinePart.Text(Position, Cut - Position));
					Room -= Cut - Position;
					Position = Cut;
				}
			}

			return Rows;
		}

		/// <summary>
		/// Checks if a part of a line lies in a long value that is folded, so the line must open to show it.
		/// </summary>
		/// <param name="Folds">The line's long values.</param>
		/// <param name="IsOpen">If the long values are open.</param>
		/// <param name="Range">The part, by position in the line.</param>
		/// <returns>If the part is hidden in a folded value.</returns>
		public static bool Hides(IReadOnlyList<XmlFold> Folds, bool IsOpen, XmlTextRange Range)
		{
			return !IsOpen && Folds.Any(Fold => Fold.Overlaps(Range));
		}

		/// <summary>
		/// Finds the row that shows a place in a line: the row whose text holds it, or, while the values are folded, the row
		/// with the chip of the value it is in.
		/// </summary>
		/// <param name="Rows">The line's rows, each with its parts.</param>
		/// <param name="IsOpen">If the line's long values are open.</param>
		/// <param name="Position">The place, counted from 0.</param>
		/// <returns>The row's index, or 0 when no row holds the place.</returns>
		public static int RowOf(IReadOnlyList<IReadOnlyList<XmlLinePart>> Rows, bool IsOpen, int Position)
		{
			for (int i = 0; i < Rows.Count; i++)
			{
				foreach (XmlLinePart Part in Rows[i])
				{
					if (Part.Fold is XmlFold Fold)
					{
						if (!IsOpen && Fold.Start <= Position && Position < Fold.End)
							return i;
					}
					else if (Part.Start <= Position && Position < Part.End)
						return i;
				}
			}

			return 0;
		}

		/// <summary>
		/// Tells how far into a row's text a place in the line is, so a tall row can be scrolled to the part that shows it.
		/// </summary>
		/// <param name="Row">The row's parts.</param>
		/// <param name="Position">The place, counted from 0.</param>
		/// <returns>The share of the row's text before the place, from 0 to 1, or 0 when the row doesn't hold it.</returns>
		public static double PlaceInRow(IReadOnlyList<XmlLinePart> Row, int Position)
		{
			int Length = ShownLength(Row);
			int Before = 0;

			if (Length == 0)
				return 0;

			foreach (XmlLinePart Part in Row)
			{
				if (Part.IsChip)
					continue;

				if (Part.Start <= Position && Position < Part.End)
					return (double)(Before + Position - Part.Start) / Length;

				Before += Part.Length;
			}

			return 0;
		}

		/// <summary>
		/// Finds the furthest place a stretch of text can be cut within some room: after the last whole sequence of
		/// characters that fits.
		/// </summary>
		/// <param name="Line">The line.</param>
		/// <param name="Start">Where the stretch starts, which is the start of a sequence.</param>
		/// <param name="End">Where the stretch ends.</param>
		/// <param name="Room">How many characters fit, fewer than the stretch has.</param>
		/// <returns>Where to cut, or <paramref name="Start"/> when not even the first sequence fits.</returns>
		public static int CutAt(string Line, int Start, int End, int Room)
		{
			int Limit = Start + Room;

			// Between two ASCII characters there is always a place to cut, which keeps base64 and most XML quick.
			if (IsAscii(Line[Limit - 1]) && IsAscii(Line[Limit]))
				return Limit;

			int Position = Start;

			while (Position < End)
			{
				int Next = StringInfo.GetNextTextElementLength(Line.AsSpan(Position, End - Position));
				if (Next <= 0 || Position + Next > Limit)
					break;

				Position += Next;
			}

			return Position;
		}

		/// <summary>
		/// Cuts a sequence of characters that is longer than a row where the row is full, but never inside a surrogate pair.
		/// </summary>
		/// <param name="Line">The line.</param>
		/// <param name="Limit">Where the row is full.</param>
		/// <returns>Where to cut.</returns>
		private static int ForcedCut(string Line, int Limit)
		{
			return char.IsLowSurrogate(Line[Limit]) && char.IsHighSurrogate(Line[Limit - 1]) ? Limit - 1 : Limit;
		}

		/// <summary>
		/// Checks if a character is printable ASCII, which never joins the characters around it into a sequence.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If it is printable ASCII.</returns>
		private static bool IsAscii(char Character)
		{
			return Character is >= ' ' and <= '~';
		}
	}
}
