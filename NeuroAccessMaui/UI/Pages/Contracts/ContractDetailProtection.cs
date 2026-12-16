namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// How a detail of a contract is kept in it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI or the contracts library, so unit tests can link it.
	/// </remarks>
	public enum ContractDetailProtection
	{
		/// <summary>
		/// The value is in the contract in the clear, for anyone who can open it.
		/// </summary>
		Normal,

		/// <summary>
		/// The value is in the contract encrypted. Only those who have the contract's key can read it.
		/// </summary>
		Encrypted,

		/// <summary>
		/// The value is used when the contract is created, and isn't saved in it.
		/// </summary>
		Transient
	}
}
