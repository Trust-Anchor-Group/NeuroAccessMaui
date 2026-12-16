using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Main.Calculator
{
	/// <summary>
	/// A page that allows the user to calculate the value of a numerical input field.
	/// </summary>
	public partial class CalculatorPage
	{
		/// <summary>
		/// A page that allows the user to calculate the value of a numerical input field.
		/// </summary>
		public CalculatorPage()
		{
			this.ContentPageModel = new CalculatorViewModel(ServiceRef.NavigationService.PopLatestArgs<CalculatorNavigationArgs>());
			this.InitializeComponent();
		}
	}
}
