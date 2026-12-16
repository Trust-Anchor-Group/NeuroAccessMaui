namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// What a piece of a contract's text is, as <see cref="MdDetailMarkerReader"/> reads it.
	/// </summary>
	public enum MdDetailMarkerPieceKind
	{
		/// <summary>
		/// Text, shown as it is.
		/// </summary>
		Text,

		/// <summary>
		/// The start of a detail.
		/// </summary>
		Start,

		/// <summary>
		/// The end of a detail.
		/// </summary>
		End
	}
}
