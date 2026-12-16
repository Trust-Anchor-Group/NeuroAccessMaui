using NeuroAccessMaui.UI.Controls.Tabs;
using NeuroAccessMaui.UI.Pages.Main.Home;

namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// Home: the user's ID card, the requests that need the user, four shortcuts, the rest of the app, and the banner of the
	/// provider of the user's ID.
	/// </summary>
	public partial class HomePage
	{
		/// <summary>
		/// Creates Home.
		/// </summary>
		/// <param name="ViewModel">Home's view model.</param>
		public HomePage(HomeViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentPageModel = ViewModel;
			this.ArrangeShortcuts(TabTextScale.SystemScale());
		}

		/// <summary>
		/// Puts the shortcuts in one column when the phone's text is large, so their names wrap between words. The phone's text
		/// size is read when Home is made, as the tab labels read it.
		/// </summary>
		/// <param name="TextScale">The phone's text size, as a multiple of the normal size.</param>
		private void ArrangeShortcuts(double TextScale)
		{
			if (HomeShortcutLayout.ColumnsFor(TextScale) > 1)
				return;

			this.Shortcuts.ColumnDefinitions.Clear();
			this.Shortcuts.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
			this.Shortcuts.RowDefinitions.Clear();

			for (int i = 0; i < this.Shortcuts.Children.Count; i++)
			{
				this.Shortcuts.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

				if (this.Shortcuts.Children[i] is BindableObject Shortcut)
				{
					Grid.SetRow(Shortcut, i);
					Grid.SetColumn(Shortcut, 0);
				}
			}
		}
	}
}
