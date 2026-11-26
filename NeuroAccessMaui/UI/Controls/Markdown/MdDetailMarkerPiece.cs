namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// A piece of a contract's text, as <see cref="MdDetailMarkerReader"/> reads it: text, or the start or the end of a
	/// detail.
	/// </summary>
	/// <param name="Kind">What the piece is.</param>
	/// <param name="Text">The text, for a piece of text. Empty otherwise.</param>
	/// <param name="Index">The number of the detail that starts, in <see cref="MarkdownBuildOptions.DetailMarks"/>. Zero
	/// otherwise.</param>
	public readonly record struct MdDetailMarkerPiece(MdDetailMarkerPieceKind Kind, string Text, int Index)
	{
		/// <summary>
		/// A piece of text.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The piece.</returns>
		public static MdDetailMarkerPiece ForText(string Text)
		{
			return new MdDetailMarkerPiece(MdDetailMarkerPieceKind.Text, Text, 0);
		}

		/// <summary>
		/// The start of a detail.
		/// </summary>
		/// <param name="Index">The detail's number.</param>
		/// <returns>The piece.</returns>
		public static MdDetailMarkerPiece ForStart(int Index)
		{
			return new MdDetailMarkerPiece(MdDetailMarkerPieceKind.Start, string.Empty, Index);
		}

		/// <summary>
		/// The end of a detail.
		/// </summary>
		public static MdDetailMarkerPiece EndPiece => new(MdDetailMarkerPieceKind.End, string.Empty, 0);
	}
}
