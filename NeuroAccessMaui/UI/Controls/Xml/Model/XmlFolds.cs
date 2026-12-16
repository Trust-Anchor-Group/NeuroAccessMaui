using System.Globalization;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Finds the long values in the lines of XML that show folded as chips, and writes the words on their chips: "Image,
	/// 74 KB" for base64 that starts like a picture, "Binary data, 74 KB" for other base64, and "Text, 112,000 characters"
	/// for text.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The sizes are written as in the details.
	/// </remarks>
	public static class XmlFolds
	{
		/// <summary>
		/// The longest value that isn't folded. A longer text of an element, or value of an attribute, shows as a chip.
		/// </summary>
		public const int MaxUnfoldedLength = 1000;

		/// <summary>
		/// Finds the long values of a line from its colours: each run of an element's text, and each attribute value without
		/// its quotes, that is longer than <see cref="MaxUnfoldedLength"/> characters. Space around an element's text stays
		/// outside it.
		/// </summary>
		/// <param name="Line">The line, as it is shown.</param>
		/// <param name="Tokens">The line's pieces in their colours, from <see cref="XmlSyntax.Colour"/>.</param>
		/// <returns>The long values, in the order of the line.</returns>
		public static IReadOnlyList<XmlFold> Find(string Line, IReadOnlyList<XmlTextToken> Tokens)
		{
			List<XmlFold> Folds = [];
			int Position = 0;

			foreach (XmlTextToken Token in Tokens)
			{
				int Start = Position;
				int End = Position + Token.Text.Length;
				Position = End;

				if (Token.Text.Length <= MaxUnfoldedLength)
					continue;

				if (Token.Kind == XmlTokenKind.AttributeValue)
				{
					char Quote = Token.Text[0];

					if (Quote is '"' or '\'')
					{
						Start++;
						if (End > Start && Line[End - 1] == Quote)
							End--;
					}
				}
				else if (Token.Kind == XmlTokenKind.Text)
				{
					while (Start < End && char.IsWhiteSpace(Line[Start]))
						Start++;

					while (End > Start && char.IsWhiteSpace(Line[End - 1]))
						End--;
				}
				else
					continue;

				if (End - Start > MaxUnfoldedLength)
				{
					XmlFoldKind Kind = KindOf(Line.AsSpan(Start, End - Start), out long Size);
					Folds.Add(new XmlFold(Start, End - Start, Kind, Size));
				}
			}

			return Folds;
		}

		/// <summary>
		/// Tells what a long value holds: base64 that starts like a PNG, JPEG, GIF or WebP picture, other base64, or text.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <param name="Size">The decoded bytes of base64, or the characters of text.</param>
		/// <returns>What it holds.</returns>
		public static XmlFoldKind KindOf(ReadOnlySpan<char> Value, out long Size)
		{
			if (XmlValueFormat.IsBase64(Value, out Size))
				return XmlValueFormat.PictureFormat(Value) == LogoFormat.Unknown ? XmlFoldKind.Binary : XmlFoldKind.Picture;

			Size = Value.Length;
			return XmlFoldKind.Text;
		}

		/// <summary>
		/// Writes the words on the chip of a long value, such as "Image, 74 KB".
		/// </summary>
		/// <param name="Fold">The value.</param>
		/// <param name="Wording">The words to use.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <returns>The words.</returns>
		public static string Label(XmlFold Fold, XmlViewWording Wording, CultureInfo Culture)
		{
			return Fold.Kind switch
			{
				XmlFoldKind.Picture => string.Format(Culture, Wording.Picture, ContractFileRules.FormatSize(Fold.Size, Culture)),
				XmlFoldKind.Binary => string.Format(Culture, Wording.BinaryData, ContractFileRules.FormatSize(Fold.Size, Culture)),
				_ => string.Format(Culture, Wording.LongText, Fold.Size.ToString("N0", Culture))
			};
		}
	}
}
