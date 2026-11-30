using System.Text;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Splits the lines of XML into pieces of one colour each: element names and brackets, attribute names, attribute
	/// values, comments and text. A comment or a value that spans lines keeps its colour on every line.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. It reads the text as it is written and never fails: text that
	/// isn't valid XML still gets colours where they fit.
	/// </remarks>
	public static class XmlSyntax
	{
		/// <summary>
		/// Where the reader is in the XML.
		/// </summary>
		private enum Place
		{
			Content,
			TagName,
			InTag,
			AttributeName,
			AttributeValue,
			Comment,
			CData,
			Declaration
		}

		/// <summary>
		/// Splits each line into pieces of one colour.
		/// </summary>
		/// <param name="Lines">The lines of the XML.</param>
		/// <returns>The pieces of each line, in the same order as the lines.</returns>
		public static IReadOnlyList<XmlTextToken>[] Colour(IReadOnlyList<string> Lines)
		{
			IReadOnlyList<XmlTextToken>[] Result = new IReadOnlyList<XmlTextToken>[Lines.Count];
			Place At = Place.Content;
			char Quote = '"';

			for (int i = 0; i < Lines.Count; i++)
				Result[i] = ColourLine(Lines[i], ref At, ref Quote);

			return Result;
		}

		/// <summary>
		/// Makes each line one piece of plain text, for text that isn't XML.
		/// </summary>
		/// <param name="Lines">The lines.</param>
		/// <returns>One piece for each line.</returns>
		public static IReadOnlyList<XmlTextToken>[] Plain(IReadOnlyList<string> Lines)
		{
			IReadOnlyList<XmlTextToken>[] Result = new IReadOnlyList<XmlTextToken>[Lines.Count];

			for (int i = 0; i < Lines.Count; i++)
				Result[i] = Lines[i].Length > 0 ? [new XmlTextToken(XmlTokenKind.Text, Lines[i])] : [];

			return Result;
		}

		/// <summary>
		/// Splits one line into pieces of one colour, going on from where the line before ended.
		/// </summary>
		/// <param name="Line">The line.</param>
		/// <param name="At">Where the reader is, before and after the line.</param>
		/// <param name="Quote">The quote of the attribute value being read.</param>
		/// <returns>The pieces.</returns>
		private static List<XmlTextToken> ColourLine(string Line, ref Place At, ref char Quote)
		{
			List<XmlTextToken> Tokens = [];
			StringBuilder Piece = new();
			XmlTokenKind PieceKind = XmlTokenKind.Text;
			int i = 0;

			// Adds characters of the line to the piece being built, which starts a new piece when the colour changes.
			void Emit(XmlTokenKind Kind, int Length)
			{
				if (Piece.Length > 0 && Kind != PieceKind)
				{
					Tokens.Add(new XmlTextToken(PieceKind, Piece.ToString()));
					Piece.Clear();
				}

				PieceKind = Kind;
				Piece.Append(Line, i, Length);
				i += Length;
			}

			while (i < Line.Length)
			{
				char Ch = Line[i];

				switch (At)
				{
					case Place.Content:
						if (Ch != '<')
						{
							Emit(XmlTokenKind.Text, 1);
						}
						else if (StartsAt(Line, i, "<!--"))
						{
							Emit(XmlTokenKind.Comment, 4);
							At = Place.Comment;
						}
						else if (StartsAt(Line, i, "<![CDATA["))
						{
							Emit(XmlTokenKind.Element, 9);
							At = Place.CData;
						}
						else if (StartsAt(Line, i, "<!"))
						{
							Emit(XmlTokenKind.Element, 2);
							At = Place.Declaration;
						}
						else
						{
							Emit(XmlTokenKind.Element, StartsAt(Line, i, "</") || StartsAt(Line, i, "<?") ? 2 : 1);
							At = Place.TagName;
						}
						break;

					case Place.TagName:
						if (char.IsWhiteSpace(Ch))
							At = Place.InTag;
						else
						{
							Emit(XmlTokenKind.Element, 1);
							if (Ch == '>')
								At = Place.Content;
						}
						break;

					case Place.InTag:
					case Place.AttributeName:
						if (char.IsWhiteSpace(Ch) || Ch == '=')
						{
							Emit(XmlTokenKind.Text, 1);
							At = Place.InTag;
						}
						else if (Ch is '"' or '\'')
						{
							Quote = Ch;
							Emit(XmlTokenKind.AttributeValue, 1);
							At = Place.AttributeValue;
						}
						else if (Ch is '/' or '?' or '>')
						{
							Emit(XmlTokenKind.Element, 1);
							At = Ch == '>' ? Place.Content : Place.InTag;
						}
						else
						{
							Emit(XmlTokenKind.AttributeName, 1);
							At = Place.AttributeName;
						}
						break;

					case Place.AttributeValue:
						Emit(XmlTokenKind.AttributeValue, 1);
						if (Ch == Quote)
							At = Place.InTag;
						break;

					case Place.Comment:
						if (StartsAt(Line, i, "-->"))
						{
							Emit(XmlTokenKind.Comment, 3);
							At = Place.Content;
						}
						else
						{
							Emit(XmlTokenKind.Comment, 1);
						}
						break;

					case Place.CData:
						if (StartsAt(Line, i, "]]>"))
						{
							Emit(XmlTokenKind.Element, 3);
							At = Place.Content;
						}
						else
						{
							Emit(XmlTokenKind.Text, 1);
						}
						break;

					default:
						Emit(XmlTokenKind.Element, 1);
						if (Ch == '>')
							At = Place.Content;
						break;
				}
			}

			if (Piece.Length > 0)
				Tokens.Add(new XmlTextToken(PieceKind, Piece.ToString()));

			return Tokens;
		}

		/// <summary>
		/// Checks if a text starts at a position of a line.
		/// </summary>
		/// <param name="Line">The line.</param>
		/// <param name="Index">The position.</param>
		/// <param name="Text">The text.</param>
		/// <returns>If the line has the text at the position.</returns>
		private static bool StartsAt(string Line, int Index, string Text)
		{
			return string.CompareOrdinal(Line, Index, Text, 0, Text.Length) == 0 && Index + Text.Length <= Line.Length;
		}
	}
}
