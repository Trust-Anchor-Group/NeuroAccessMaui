using System.ComponentModel;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Groups.GroupInfo
{
	/// <summary>
	/// A group's page: what the group is, who is in it, and what the user can do with it.
	/// </summary>
	public partial class GroupInfoPage
	{
		/// <summary>
		/// Creates a group's page.
		/// </summary>
		public GroupInfoPage()
		{
			this.ContentPageModel = new GroupInfoViewModel(ServiceRef.NavigationService.PopLatestArgs<GroupInfoNavigationArgs>());
			this.InitializeComponent();

			foreach (IView Child in this.ActionRow.Children)
			{
				if (Child is VisualElement ActionView)
					ActionView.PropertyChanged += this.Action_PropertyChanged;
			}

			this.PlaceActions();
		}

		/// <summary>
		/// Places the actions again when one is shown or hidden, so the ones that show share the row.
		/// </summary>
		private void Action_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == VisualElement.IsVisibleProperty.PropertyName)
				this.PlaceActions();
		}

		/// <summary>
		/// Places the actions that show side by side, in columns of the same width. Each action is measured at its column's
		/// width, so its text wraps and the row grows with it.
		/// </summary>
		private void PlaceActions()
		{
			this.ActionRow.ColumnDefinitions.Clear();
			int Column = 0;

			foreach (IView Child in this.ActionRow.Children)
			{
				if (Child is not VisualElement ActionView)
					continue;

				if (!ActionView.IsVisible)
				{
					Grid.SetColumn(ActionView, 0);
					continue;
				}

				this.ActionRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
				Grid.SetColumn(ActionView, Column++);
			}

			if (Column == 0)
				this.ActionRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
		}
	}
}
