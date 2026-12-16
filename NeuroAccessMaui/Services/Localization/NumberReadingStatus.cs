namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// What a text the user typed or pasted is, when it is read as a number.
	/// </summary>
	public enum NumberReadingStatus
	{
		/// <summary>
		/// Nothing is typed, or only spaces.
		/// </summary>
		Empty,

		/// <summary>
		/// The text is a number written as the culture writes numbers.
		/// </summary>
		Number,

		/// <summary>
		/// The text has letters, symbols or other characters that are no part of a number.
		/// </summary>
		Invalid,

		/// <summary>
		/// The text has a point or comma that the culture doesn't use. The user can be told which decimal separator to use.
		/// </summary>
		WrongSeparator,

		/// <summary>
		/// The text has the culture's separators, but in the wrong places, such as thousands that aren't grouped as the
		/// culture groups them, or two decimal separators.
		/// </summary>
		BadFormat
	}
}
