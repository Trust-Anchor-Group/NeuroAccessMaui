namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// What an amount the user typed is like: usable, or why it can't be used.
	/// </summary>
	public enum AmountStatus
	{
		/// <summary>
		/// Nothing has been typed yet.
		/// </summary>
		Empty,

		/// <summary>
		/// The text has something that is not part of an amount: letters, a currency sign, a minus sign or another symbol.
		/// </summary>
		Invalid,

		/// <summary>
		/// The text has a point or a comma that the phone's language doesn't use in amounts, such as a point in Swedish.
		/// </summary>
		WrongSeparator,

		/// <summary>
		/// The separators are in the wrong places for the phone's language: thousands not grouped by three, a thousands
		/// separator after the decimals, more than one decimal separator, or a space in a language that doesn't group with
		/// spaces.
		/// </summary>
		BadFormat,

		/// <summary>
		/// The amount is zero.
		/// </summary>
		NotPositive,

		/// <summary>
		/// The amount has more decimals than the currency uses.
		/// </summary>
		TooManyDecimals,

		/// <summary>
		/// The amount is more than the wallet has available.
		/// </summary>
		MoreThanAvailable,

		/// <summary>
		/// The amount can be used.
		/// </summary>
		Valid
	}
}
