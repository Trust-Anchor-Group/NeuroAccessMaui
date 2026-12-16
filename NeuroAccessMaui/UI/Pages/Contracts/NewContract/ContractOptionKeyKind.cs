namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// What a key in a payment service's terms for a contract sets.
	/// </summary>
	public enum ContractOptionKeyKind
	{
		/// <summary>
		/// The value of the parameter with the key's name.
		/// </summary>
		Value,

		/// <summary>
		/// The lowest value allowed for a parameter, from a key written as <c>Min(Name)</c>.
		/// </summary>
		Minimum,

		/// <summary>
		/// The highest value allowed for a parameter, from a key written as <c>Max(Name)</c>.
		/// </summary>
		Maximum
	}
}
