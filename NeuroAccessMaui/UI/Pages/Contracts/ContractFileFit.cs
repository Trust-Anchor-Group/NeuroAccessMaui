namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// If a file fits a contract's file parameter, and if not, the first thing that doesn't fit, in the order
	/// <see cref="ContractFileRules.Check"/> looks.
	/// </summary>
	public enum ContractFileFit
	{
		/// <summary>
		/// The file fits.
		/// </summary>
		Fits,

		/// <summary>
		/// The file has no content.
		/// </summary>
		Empty,

		/// <summary>
		/// The file's type isn't one the parameter takes.
		/// </summary>
		WrongType,

		/// <summary>
		/// The file is larger than the user's server takes.
		/// </summary>
		TooLargeToSend,

		/// <summary>
		/// The file is larger than the parameter takes.
		/// </summary>
		TooLarge,

		/// <summary>
		/// The file is smaller than the parameter takes.
		/// </summary>
		TooSmall,

		/// <summary>
		/// The parameter limits a picture's size, and the file's size in pixels can't be read.
		/// </summary>
		PictureUnreadable,

		/// <summary>
		/// The picture is narrower than the parameter takes.
		/// </summary>
		TooNarrow,

		/// <summary>
		/// The picture is wider than the parameter takes.
		/// </summary>
		TooWide,

		/// <summary>
		/// The picture is lower than the parameter takes.
		/// </summary>
		TooShort,

		/// <summary>
		/// The picture is taller than the parameter takes.
		/// </summary>
		TooTall
	}
}
