using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels
{
	/// <summary>
	/// The row that stands for a folded group of the contracts list, such as the ended and declined contracts: how many
	/// contracts it holds, and an arrow. A tap opens or closes the group.
	/// </summary>
	/// <param name="Group">The group the row opens and closes.</param>
	public partial class ContractGroupFoldModel(ContractListGroup Group) : ObservableObject, IListCardItem
	{
		/// <summary>
		/// The group the row opens and closes.
		/// </summary>
		public ContractListGroup Group { get; } = Group;

		/// <summary>
		/// Where the row sits in its card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition;

		/// <summary>
		/// How many contracts the group holds, such as "3 contracts".
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(AccessibleDescription))]
		private string countText = string.Empty;

		/// <summary>
		/// If the group's contracts are shown under the row.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(AccessibleDescription))]
		private bool isExpanded;

		/// <summary>
		/// What a screen reader says for the row: how many contracts, and if they are shown.
		/// </summary>
		public string AccessibleDescription => this.CountText + ", " + (this.IsExpanded
			? ServiceRef.Localizer[nameof(AppResources.Expanded)]
			: ServiceRef.Localizer[nameof(AppResources.Collapsed)]);
	}
}
