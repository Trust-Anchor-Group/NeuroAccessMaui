using System.ComponentModel;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Wallet.TokenDetails
{
	/// <summary>
	/// A page that allows the user to view information about a token.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class TokenDetailsPage
	{
		/// <summary>
		/// Creates a new instance of the <see cref="TokenDetailsPage"/> class.
		/// </summary>
		public TokenDetailsPage()
		{
			this.ContentPageModel = new TokenDetailsViewModel(ServiceRef.NavigationService.PopLatestArgs<TokenDetailsNavigationArgs>());
			this.InitializeComponent();

			foreach (IView Child in this.QuickActions.Children)
			{
				if (Child is VisualElement ActionView)
					ActionView.PropertyChanged += this.Action_PropertyChanged;
			}

			this.PlaceActions();
		}

		/// <summary>
		/// Places the quick actions again when one is shown or hidden, so the ones that show share the row.
		/// </summary>
		private void Action_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == VisualElement.IsVisibleProperty.PropertyName)
				this.PlaceActions();
		}

		/// <summary>
		/// Places the quick actions that show side by side, in columns of the same width. Each action is measured at its
		/// column's width, so its text wraps and the row grows with it.
		/// </summary>
		private void PlaceActions()
		{
			this.QuickActions.ColumnDefinitions.Clear();
			int Column = 0;

			foreach (IView Child in this.QuickActions.Children)
			{
				if (Child is not VisualElement ActionView)
					continue;

				if (!ActionView.IsVisible)
				{
					Grid.SetColumn(ActionView, 0);
					continue;
				}

				this.QuickActions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
				Grid.SetColumn(ActionView, Column++);
			}

			if (Column == 0)
				this.QuickActions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
		}
	}
}
