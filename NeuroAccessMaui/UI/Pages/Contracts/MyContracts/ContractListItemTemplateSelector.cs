using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts
{
	/// <summary>
	/// Chooses the row template in the lists of contracts: a contract, contracts with the same name folded together, a
	/// folded group, a template, or a request to see a contract.
	/// </summary>
	public class ContractListItemTemplateSelector : DataTemplateSelector
	{
		/// <summary>
		/// Template for a contract row.
		/// </summary>
		public DataTemplate? ContractTemplate { get; set; }

		/// <summary>
		/// Template for a template row. Contract rows are used when it isn't set.
		/// </summary>
		public DataTemplate? TemplateRowTemplate { get; set; }

		/// <summary>
		/// Template for a contract-request row.
		/// </summary>
		public DataTemplate? PetitionTemplate { get; set; }

		/// <summary>
		/// Template for contracts with the same name, folded into one row.
		/// </summary>
		public DataTemplate? FamilyTemplate { get; set; }

		/// <summary>
		/// Template for the row of a folded group, such as the ended and declined contracts.
		/// </summary>
		public DataTemplate? FoldTemplate { get; set; }

		/// <inheritdoc/>
		protected override DataTemplate? OnSelectTemplate(object Item, BindableObject Container)
		{
			return Item switch
			{
				ContractGroupFoldModel => this.FoldTemplate,
				ContractPetitionModel => this.PetitionTemplate,
				ContractFamilyModel => this.FamilyTemplate ?? this.ContractTemplate,
				ContractModel Model when Model.ContractRef.IsTemplate => this.TemplateRowTemplate ?? this.ContractTemplate,
				_ => this.ContractTemplate
			};
		}
	}
}
