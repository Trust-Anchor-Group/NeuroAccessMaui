using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Groups
{
	/// <summary>
	/// A person who can be added to a group: a row to tick in the list, and a chip once chosen. The rows are drawn as one
	/// card.
	/// </summary>
	public partial class GroupPersonItem : ObservableObject, IListCardItem
	{
		private readonly Action<GroupPersonItem> toggle;

		/// <summary>
		/// Creates a person who can be added to a group.
		/// </summary>
		/// <param name="Address">The person's chat address.</param>
		/// <param name="Name">The person's name.</param>
		/// <param name="Toggle">Chooses the person, or stops choosing them.</param>
		public GroupPersonItem(string Address, string Name, Action<GroupPersonItem> Toggle)
		{
			this.Address = Address;
			this.Name = Name;
			this.toggle = Toggle;
		}

		/// <summary>
		/// The person's chat address.
		/// </summary>
		public string Address { get; }

		/// <summary>
		/// The person's name.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// The first word of the person's name, as shown on the chip.
		/// </summary>
		public string FirstName => this.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? this.Name;

		/// <summary>
		/// Where the row sits among the people, which are drawn as one card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// If the person is chosen.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(StateText))]
		private bool isSelected;

		/// <summary>
		/// If the person is chosen, as a screen reader reads it.
		/// </summary>
		public string StateText => this.IsSelected ?
			ServiceRef.Localizer[nameof(AppResources.ContactImportSelected)] :
			ServiceRef.Localizer[nameof(AppResources.ContactImportNotSelected)];

		/// <summary>
		/// How the remove button on the chip is read by a screen reader.
		/// </summary>
		public string RemoveText => ServiceRef.Localizer[nameof(AppResources.GroupsRemovePerson), this.Name];

		/// <summary>
		/// Chooses the person, or stops choosing them.
		/// </summary>
		[RelayCommand]
		private void Toggle()
		{
			this.toggle(this);
		}
	}
}
