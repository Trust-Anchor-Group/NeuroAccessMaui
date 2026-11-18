using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Views;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts
{
	/// <summary>
	/// A page that displays a list of the current user's contracts, or a picker of templates.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class MyContractsPage
	{
		/// <summary>
		/// Creates a new instance of the <see cref="MyContractsPage"/> class, for the list the latest navigation asked for.
		/// </summary>
		public MyContractsPage()
			: this(ServiceRef.NavigationService.PopLatestArgs<MyContractsNavigationArgs>())
		{
		}

		/// <summary>
		/// Creates a new instance of the <see cref="MyContractsPage"/> class, for a host that shows the list without
		/// navigating to it, such as the Contracts tab.
		/// </summary>
		/// <remarks>
		/// Internal, so dependency injection and routing only see the public constructor, which reads the navigation
		/// arguments.
		/// </remarks>
		/// <param name="Args">What list to show and what picking a contract does, or null for the user's contracts.</param>
		internal MyContractsPage(MyContractsNavigationArgs? Args)
		{
			MyContractsViewModel ViewModel = new(Args);
			this.ContentPageModel = ViewModel;

			this.InitializeComponent();

			// Template pickers have a layout of their own, built like the identity flow.
			if (ViewModel.IsTemplateList)
				this.Content = new TemplatePickerView();
		}

		private void ContractsSearchChanged(object? Sender, TextChangedEventArgs e)
		{
			try
			{
				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (this.ContentPageModel is MyContractsViewModel MyContractsViewModel)
					{
						MyContractsViewModel.UpdateSearch(e.NewTextValue);
					}
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
