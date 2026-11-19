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
		/// The text is not a number, such as letters, a minus sign or two decimal separators.
		/// </summary>
		Invalid,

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
