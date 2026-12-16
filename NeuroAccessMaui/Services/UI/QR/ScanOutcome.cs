namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// What the scanner does with a scanned or typed code.
	/// </summary>
	public enum ScanOutcome
	{
		/// <summary>
		/// The code is prepared, the scanner closes, and the code's action runs.
		/// </summary>
		Open,

		/// <summary>
		/// The scanner says in a short line that the code can't be used here, and goes on scanning. Scans for one kind of code,
		/// such as a person's ID, do this.
		/// </summary>
		NotUsableHere,

		/// <summary>
		/// A sheet says the app can't open the code, and shows its text when it isn't one of the app's own codes.
		/// </summary>
		CantOpen,

		/// <summary>
		/// A sheet says the code needs a valid ID, and offers to get, renew or follow the user's ID.
		/// </summary>
		NeedsId
	}
}
