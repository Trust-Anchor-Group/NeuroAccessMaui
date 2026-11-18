using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls
{
	/// <summary>
	/// Represents a data descriptor for a tab entry displayed by <see cref="TabNavigationHost"/>.
	/// </summary>
	public class TabDefinition : ObservableObject
	{
		/// <summary>
		/// The largest count a badge shows as a number. Larger counts show as this number followed by a plus.
		/// </summary>
		private const int maxBadgeCount = 99;

		private string key = string.Empty;
		private string title = string.Empty;
		private string? icon;
		private Geometry? iconData;
		private int? badgeCount;
		private bool isEnabled = true;
		private bool isProminent;
		private bool isSelected;
		private bool isAction;
		private string? spokenName;
		private string? automationId;
		private ICommand? command;
		private object? commandParameter;
		private object? tag;

		/// <summary>
		/// Gets or sets an optional unique key associated with the tab (e.g., for routing).
		/// </summary>
		public string Key
		{
			get => this.key;
			set => this.SetProperty(ref this.key, value);
		}

		/// <summary>
		/// Gets or sets the title displayed for the tab.
		/// </summary>
		public string Title
		{
			get => this.title;
			set => this.SetProperty(ref this.title, value);
		}

		/// <summary>
		/// Gets or sets the icon image displayed alongside the title.
		/// </summary>
		public string? Icon
		{
			get => this.icon;
			set => this.SetProperty(ref this.icon, value);
		}

		/// <summary>
		/// Gets or sets the tab's line icon, as a path on a 24 by 24 grid.
		/// </summary>
		public Geometry? IconData
		{
			get => this.iconData;
			set => this.SetProperty(ref this.iconData, value);
		}

		/// <summary>
		/// Gets or sets the badge count displayed for the tab, if any.
		/// </summary>
		public int? BadgeCount
		{
			get => this.badgeCount;
			set
			{
				if (this.SetProperty(ref this.badgeCount, value))
				{
					this.OnPropertyChanged(nameof(this.BadgeText));
					this.OnPropertyChanged(nameof(this.HasBadge));
				}
			}
		}

		/// <summary>
		/// Gets the badge count as the text the badge shows, or null when there is nothing to count. Counts above 99 show
		/// as "99+", so the badge stays small.
		/// </summary>
		public string? BadgeText
		{
			get
			{
				if (this.badgeCount is not int Count || Count <= 0)
					return null;

				return Count > maxBadgeCount
					? maxBadgeCount.ToString(CultureInfo.CurrentCulture) + "+"
					: Count.ToString(CultureInfo.CurrentCulture);
			}
		}

		/// <summary>
		/// Gets a value indicating whether the tab shows a count.
		/// </summary>
		public bool HasBadge => this.BadgeText is not null;

		/// <summary>
		/// Gets or sets a value indicating whether the tab can be interacted with.
		/// </summary>
		public bool IsEnabled
		{
			get => this.isEnabled;
			set => this.SetProperty(ref this.isEnabled, value);
		}

		/// <summary>
		/// Gets or sets a value indicating whether the tab should receive prominent styling.
		/// </summary>
		/// <remarks>
		/// Templates can use this value to differentiate specific items (e.g., a larger centered button).
		/// </remarks>
		public bool IsProminent
		{
			get => this.isProminent;
			set => this.SetProperty(ref this.isProminent, value);
		}

		/// <summary>
		/// Gets or sets a value indicating whether the tab is currently selected.
		/// </summary>
		public bool IsSelected
		{
			get => this.isSelected;
			set => this.SetProperty(ref this.isSelected, value);
		}

		/// <summary>
		/// Gets or sets a value indicating whether tapping the tab only runs <see cref="Command"/>, without selecting the
		/// tab. A Scan tab that opens the scanner is such a tab.
		/// </summary>
		public bool IsAction
		{
			get => this.isAction;
			set => this.SetProperty(ref this.isAction, value);
		}

		/// <summary>
		/// Gets or sets what screen readers say for the tab, such as its title, its count and whether it is selected. The
		/// title is said when this is not set.
		/// </summary>
		public string? SpokenName
		{
			get => this.spokenName;
			set => this.SetProperty(ref this.spokenName, value);
		}

		/// <summary>
		/// Gets or sets the automation id of the tab's button, from <c>AutomationIds</c>.
		/// </summary>
		public string? AutomationId
		{
			get => this.automationId;
			set => this.SetProperty(ref this.automationId, value);
		}

		/// <summary>
		/// Gets or sets a command that is invoked when the tab is selected.
		/// </summary>
		public ICommand? Command
		{
			get => this.command;
			set => this.SetProperty(ref this.command, value);
		}

		/// <summary>
		/// Gets or sets the command parameter supplied when <see cref="Command"/> executes.
		/// </summary>
		public object? CommandParameter
		{
			get => this.commandParameter;
			set => this.SetProperty(ref this.commandParameter, value);
		}

		/// <summary>
		/// Gets or sets an optional tag that can store arbitrary data associated with the tab.
		/// </summary>
		public object? Tag
		{
			get => this.tag;
			set => this.SetProperty(ref this.tag, value);
		}
	}
}
