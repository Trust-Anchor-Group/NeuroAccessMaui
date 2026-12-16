namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract.ObjectModel
{
	/// <summary>
	/// One of the offers a payment service gives for its contract, as the user chooses it at the top of the form.
	/// </summary>
	/// <param name="Name">The text the user chooses the offer by.</param>
	/// <param name="Option">The offer's values and limits, by key. Keys are compared without regard to letter case.</param>
	public class ContractOption(string Name, IReadOnlyDictionary<string, object?> Option)
	{
		/// <summary>
		/// The text the user chooses the offer by.
		/// </summary>
		public string Name { get; } = Name;

		/// <summary>
		/// The offer's values and limits, by key: a parameter's name, or <c>Min(Name)</c> or <c>Max(Name)</c>.
		/// </summary>
		public IReadOnlyDictionary<string, object?> Option { get; } = Option;

		/// <summary>
		/// Gets the text the user chooses the offer by, which the picker shows.
		/// </summary>
		/// <returns>The text.</returns>
		public override string ToString()
		{
			return this.Name;
		}
	}
}
