using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// Reads the markers of a contract's details out of the text of a render: text, and the starts and ends of details. Only
	/// markers with the render's token count. Any other marker, such as one a template's text or a typed value holds, is
	/// read as the text it is, so it can neither start nor end a detail, nor hide text.
	/// </summary>
	/// <remarks>
	/// <para>A marker may be split over two pieces of text: what was read of it is kept until the next text. When the text
	/// ends, such as at the end of a paragraph, <see cref="TakePending"/> gives what was read of it back as text.</para>
	/// <para>Plain .NET without MAUI, so unit tests can link it. See <see cref="MdDetailMarkers"/> for the markers.</para>
	/// </remarks>
	public sealed class MdDetailMarkerReader
	{
		/// <summary>
		/// The most digits the number of a detail has.
		/// </summary>
		private const int maxNumberLength = 9;

		/// <summary>
		/// What the reader is reading.
		/// </summary>
		private enum Part
		{
			/// <summary>Text.</summary>
			Text,

			/// <summary>The token of a start.</summary>
			StartToken,

			/// <summary>The number of a start.</summary>
			StartNumber,

			/// <summary>The token of an end.</summary>
			EndToken
		}

		private readonly string token;
		private readonly StringBuilder text = new();
		private readonly StringBuilder marker = new();
		private readonly StringBuilder value = new();
		private Part reading = Part.Text;

		/// <summary>
		/// Creates a reader for the markers of a render.
		/// </summary>
		/// <param name="Token">The render's token, from <see cref="MdDetailMarkers.NewToken"/>.</param>
		public MdDetailMarkerReader(string Token)
		{
			if (string.IsNullOrEmpty(Token))
				throw new ArgumentException("A render needs a token.", nameof(Token));

			this.token = Token;
		}

		/// <summary>
		/// The render's token.
		/// </summary>
		public string Token => this.token;

		/// <summary>
		/// Reads text, and adds its pieces: text, and the starts and ends of details.
		/// </summary>
		/// <param name="Input">The text.</param>
		/// <param name="Pieces">The list the pieces are added to.</param>
		public void Read(string Input, List<MdDetailMarkerPiece> Pieces)
		{
			foreach (char Character in Input)
				this.ReadCharacter(Character, Pieces);

			this.AddText(Pieces);
		}

		/// <summary>
		/// Gives back what was read of a marker that the text ended in, as text, and starts over.
		/// </summary>
		/// <returns>The characters of the marker, or an empty string when no marker was being read.</returns>
		public string TakePending()
		{
			string Pending = this.marker.ToString();
			this.StartOver();
			return Pending;
		}

		/// <summary>
		/// Reads a character.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <param name="Pieces">The list pieces are added to.</param>
		private void ReadCharacter(char Character, List<MdDetailMarkerPiece> Pieces)
		{
			switch (this.reading)
			{
				case Part.Text:
					if (Character == MdDetailMarkers.Start || Character == MdDetailMarkers.End)
					{
						this.marker.Append(Character);
						this.reading = Character == MdDetailMarkers.Start ? Part.StartToken : Part.EndToken;
					}
					else
						this.text.Append(Character);
					break;

				case Part.StartToken:
				case Part.EndToken:
					if (Character == MdDetailMarkers.Separator)
					{
						this.marker.Append(Character);

						if (!string.Equals(this.value.ToString(), this.token, StringComparison.Ordinal))
							this.ReadAsText();
						else if (this.reading == Part.EndToken)
						{
							this.AddText(Pieces);
							Pieces.Add(MdDetailMarkerPiece.EndPiece);
							this.StartOver();
						}
						else
						{
							this.value.Clear();
							this.reading = Part.StartNumber;
						}
					}
					else if (char.IsAsciiHexDigit(Character) && this.value.Length < this.token.Length)
					{
						this.marker.Append(Character);
						this.value.Append(Character);
					}
					else
					{
						this.ReadAsText();
						this.ReadCharacter(Character, Pieces);
					}
					break;

				case Part.StartNumber:
					if (Character == MdDetailMarkers.Separator)
					{
						this.marker.Append(Character);

						if (this.value.Length > 0 &&
							int.TryParse(this.value.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int Index))
						{
							this.AddText(Pieces);
							Pieces.Add(MdDetailMarkerPiece.ForStart(Index));
							this.StartOver();
						}
						else
							this.ReadAsText();
					}
					else if (char.IsAsciiDigit(Character) && this.value.Length < maxNumberLength)
					{
						this.marker.Append(Character);
						this.value.Append(Character);
					}
					else
					{
						this.ReadAsText();
						this.ReadCharacter(Character, Pieces);
					}
					break;
			}
		}

		/// <summary>
		/// Takes what was read of a marker that turned out not to be one as text.
		/// </summary>
		private void ReadAsText()
		{
			this.text.Append(this.marker);
			this.StartOver();
		}

		/// <summary>
		/// Forgets the marker being read, and reads text.
		/// </summary>
		private void StartOver()
		{
			this.marker.Clear();
			this.value.Clear();
			this.reading = Part.Text;
		}

		/// <summary>
		/// Adds the text read since the last piece as a piece, if there is any.
		/// </summary>
		/// <param name="Pieces">The list the piece is added to.</param>
		private void AddText(List<MdDetailMarkerPiece> Pieces)
		{
			if (this.text.Length == 0)
				return;

			Pieces.Add(MdDetailMarkerPiece.ForText(this.text.ToString()));
			this.text.Clear();
		}
	}
}
