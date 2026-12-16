using CommunityToolkit.Maui.Layouts;

namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// A page that allows the user to create a new contract.
	/// </summary>
	public partial class NewContractPage : BaseContentPage
	{

		/// <summary>
		/// Creates a new instance of the <see cref="NewContractPage"/> class.
		/// </summary>
		public NewContractPage(NewContractViewModel ViewModel) 
		{
			this.InitializeComponent();

			StateContainer.SetCurrentState(this.StateGrid, NewContractStep.Loading.ToString());
			ViewModel.StateObject = this.StateGrid;
			this.BindingContext = ViewModel;
		}
	}
}
