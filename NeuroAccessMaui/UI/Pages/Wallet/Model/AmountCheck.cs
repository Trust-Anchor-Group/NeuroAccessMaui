namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// The result of checking an amount the user typed.
	/// </summary>
	/// <param name="Status">What the amount is like.</param>
	/// <param name="Amount">The amount, when the text is a number. It is zero when the text is empty or not a number.</param>
	public readonly record struct AmountCheck(AmountStatus Status, decimal Amount)
	{
		/// <summary>
		/// If the amount can be used.
		/// </summary>
		public bool IsValid => this.Status == AmountStatus.Valid;

		/// <summary>
		/// If the user should be told what is wrong. Nothing is wrong with an empty field, it just can't be used yet.
		/// </summary>
		public bool HasProblem => this.Status != AmountStatus.Valid && this.Status != AmountStatus.Empty;
	}
}
