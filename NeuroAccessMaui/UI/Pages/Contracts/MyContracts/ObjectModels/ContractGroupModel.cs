using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels
{
	/// <summary>
	/// One group of the contracts inbox. Holds the loaded rows, contract requests first and then contracts sorted by last change.
	/// In the groups where nothing waits for the user, Active and Ended, contracts with the same name fold into one row. The
	/// ended contracts are shown as one row that says how many there are, until the user opens it, or while a search is
	/// applied, so its matches show.
	/// </summary>
	public class ContractGroupModel : ObservableCollection<object>
	{
		private readonly List<ContractPetitionModel> petitions = [];
		private readonly List<ContractModel> contracts = [];
		private readonly Dictionary<string, ContractFamilyModel> families = new(StringComparer.CurrentCultureIgnoreCase);
		private readonly ContractGroupFoldModel? fold;
		private bool hasMore;
		private bool isExpanded;
		private bool isSearching;
		private int? totalCount;

		/// <summary>
		/// One group of the contracts inbox.
		/// </summary>
		/// <param name="Group">The group.</param>
		/// <param name="Title">The localized title of the group.</param>
		public ContractGroupModel(ContractListGroup Group, string Title)
		{
			this.Group = Group;
			this.Title = Title;
			this.AutomationKey = ContractListRules.GroupKey(Group);

			if (ContractListRules.IsFoldable(Group))
				this.fold = new ContractGroupFoldModel(Group);
		}

		/// <summary>
		/// The group.
		/// </summary>
		public ContractListGroup Group { get; }

		/// <summary>
		/// The localized title of the group.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// The stable key of the group, for automation ids.
		/// </summary>
		public string AutomationKey { get; }

		/// <summary>
		/// If contracts with the same name fold into one row: only where nothing waits for the user.
		/// </summary>
		public bool FoldsSimilar => ContractListRules.FoldsSimilar(this.Group);

		/// <summary>
		/// If the group is shown as one row that says how many contracts it holds, until the user opens it.
		/// </summary>
		public bool IsFoldable => this.fold is not null;

		/// <summary>
		/// If a foldable group is open, so its contracts are shown under its row.
		/// </summary>
		public bool IsExpanded
		{
			get => this.isExpanded;
			set
			{
				if (this.isExpanded == value)
					return;

				this.isExpanded = value;
				this.Rebuild();
				base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.IsExpanded)));
				base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.ShowsMore)));
			}
		}

		/// <summary>
		/// If a search is applied. A foldable group then shows its matches without its row, so they aren't hidden behind it.
		/// </summary>
		public bool IsSearching
		{
			get => this.isSearching;
			set
			{
				if (this.isSearching == value)
					return;

				this.isSearching = value;
				this.Rebuild();
				base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.IsSearching)));
				base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.ShowsMore)));
			}
		}

		/// <summary>
		/// How many contracts and requests the group holds, folded or not.
		/// </summary>
		public int ItemCount => this.petitions.Count + this.contracts.Count;

		/// <summary>
		/// How many things the group holds in all, also those that aren't loaded, or null to count the loaded rows. For the
		/// group that needs the user, it is every contract and request while no search is applied. For a foldable group, it
		/// is how many contracts its row says it holds.
		/// </summary>
		public int? TotalCount
		{
			get => this.totalCount;
			set
			{
				if (this.totalCount == value)
					return;

				this.totalCount = value;
				this.UpdateFold();
				this.NotifyCountChanged();
			}
		}

		/// <summary>
		/// The count after the heading, such as "2", "10+" or "99+", or null when the heading shows no count. Only the group
		/// that needs the user shows one.
		/// </summary>
		public string? CountText
		{
			get
			{
				if (!ContractListRules.ShowsCount(this.Group))
					return null;

				return this.totalCount.HasValue
					? ContractListRules.CountText(this.totalCount.Value, false, CultureInfo.CurrentCulture)
					: ContractListRules.CountText(this.ItemCount, this.HasMore, CultureInfo.CurrentCulture);
			}
		}

		/// <summary>
		/// If the heading shows a count.
		/// </summary>
		public bool HasCount => !string.IsNullOrEmpty(this.CountText);

		/// <summary>
		/// What a screen reader says for the heading: the title, and the count when there is one, since the count itself is
		/// not read.
		/// </summary>
		public string HeadingDescription => this.HasCount ? this.Title + ", " + this.CountText : this.Title;

		/// <summary>
		/// If the group offers to load more: when more can be loaded and its contracts are shown.
		/// </summary>
		public bool ShowsMore => this.HasMore && (!this.ShowsFoldRow || this.isExpanded);

		/// <summary>
		/// If the group is shown as its row that says how many it holds: a foldable group, while no search is applied.
		/// </summary>
		private bool ShowsFoldRow => this.fold is not null && !this.isSearching;

		/// <inheritdoc/>
		protected override void OnCollectionChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
		{
			base.OnCollectionChanged(e);

			// The rows of a group are drawn as one card.
			ListCard.UpdatePositions(this);
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs e)
		{
			base.OnPropertyChanged(e);

			if (e.PropertyName is nameof(this.Count) or nameof(this.HasMore))
				this.NotifyCountChanged();
		}

		/// <summary>
		/// Number of stored contracts read for this group. The next page starts here.
		/// </summary>
		public int LoadedCount { get; set; }

		/// <summary>
		/// If more stored contracts can be loaded for this group.
		/// </summary>
		public bool HasMore
		{
			get => this.hasMore;
			set
			{
				if (this.hasMore != value)
				{
					this.hasMore = value;
					this.UpdateFold();
					this.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.HasMore)));
					base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.ShowsMore)));
				}
			}
		}

		/// <summary>
		/// Finds the row of a contract, also when it is folded with others.
		/// </summary>
		/// <param name="ContractId">The contract ID.</param>
		/// <returns>The row, or null if the contract isn't in this group.</returns>
		public ContractModel? FindContract(string? ContractId)
		{
			if (string.IsNullOrEmpty(ContractId))
				return null;

			return this.contracts.FirstOrDefault(Model => string.Equals(Model.ContractId, ContractId, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Replaces the contract rows. When the same contracts are listed in the same order, the rows are updated in place,
		/// so the list doesn't flash.
		/// </summary>
		/// <param name="References">The stored contracts, sorted by last change.</param>
		public void SetContracts(IReadOnlyList<ContractReference> References)
		{
			bool Same = this.contracts.Count == References.Count;
			for (int i = 0; Same && i < this.contracts.Count; i++)
			{
				if (!string.Equals(this.contracts[i].ContractId, References[i].ContractId?.Value, StringComparison.OrdinalIgnoreCase))
					Same = false;
			}

			if (Same)
			{
				for (int i = 0; i < this.contracts.Count; i++)
					this.contracts[i].Update(References[i]);
			}
			else
			{
				this.contracts.Clear();

				foreach (ContractReference Ref in References)
					this.contracts.Add(new ContractModel(Ref));
			}

			this.Rebuild();
		}

		/// <summary>
		/// Adds contract rows after the loaded ones, skipping contracts that are already listed.
		/// </summary>
		/// <param name="References">The stored contracts, sorted by last change.</param>
		public void AddContracts(IEnumerable<ContractReference> References)
		{
			foreach (ContractReference Ref in References)
			{
				if (this.FindContract(Ref.ContractId?.Value) is null)
					this.contracts.Add(new ContractModel(Ref));
			}

			this.Rebuild();
		}

		/// <summary>
		/// Replaces the contract-request rows, which are listed first.
		/// </summary>
		/// <param name="Petitions">The pending requests, newest first.</param>
		public void SetPetitions(IReadOnlyList<ContractPetitionModel> Petitions)
		{
			bool Same = this.petitions.Count == Petitions.Count;
			for (int i = 0; Same && i < this.petitions.Count; i++)
			{
				if (!string.Equals(this.petitions[i].RecordId, Petitions[i].RecordId, StringComparison.Ordinal))
					Same = false;
			}

			if (Same)
				return;

			this.petitions.Clear();
			this.petitions.AddRange(Petitions);
			this.Rebuild();
		}

		/// <summary>
		/// Inserts a contract row where it belongs by last change.
		/// </summary>
		/// <param name="Model">The row.</param>
		/// <returns>If the row was inserted. A row older than the loaded ones isn't, when more rows can be loaded, since it
		/// belongs to a later page.</returns>
		public bool InsertContract(ContractModel Model)
		{
			DateTime Changed = Model.ContractRef.LastChanged;
			int Index = 0;

			while (Index < this.contracts.Count && this.contracts[Index].ContractRef.LastChanged > Changed)
				Index++;

			if (Index >= this.contracts.Count && this.HasMore)
				return false;

			this.contracts.Insert(Index, Model);
			this.Rebuild();
			return true;
		}

		/// <summary>
		/// Removes a contract row, also when it is folded with others.
		/// </summary>
		/// <param name="Model">The row.</param>
		public void RemoveContract(ContractModel Model)
		{
			if (this.contracts.Remove(Model))
				this.Rebuild();
		}

		/// <summary>
		/// Shows the requests and contracts, folding contracts with the same name where the group allows it. A foldable group
		/// shows its row first, and its contracts only when it is open or a search is applied. Rows that stay are kept and
		/// moved, so the list doesn't flash, and a folded row stays open or closed.
		/// </summary>
		private void Rebuild()
		{
			List<object> Rows = [];
			bool ShowsFold = this.ShowsFoldRow;

			this.UpdateFold();

			if (ShowsFold && this.fold is not null && this.ItemCount > 0)
				Rows.Add(this.fold);

			if (!ShowsFold || this.isExpanded)
				this.AddContentRows(Rows);

			for (int i = 0; i < Rows.Count; i++)
			{
				if (i < this.Count && ReferenceEquals(this[i], Rows[i]))
					continue;

				int Found = this.IndexOf(Rows[i]);

				if (Found > i)
					this.Move(Found, i);
				else
					this.Insert(i, Rows[i]);
			}

			while (this.Count > Rows.Count)
				this.RemoveAt(this.Count - 1);

			this.NotifyCountChanged();
		}

		/// <summary>
		/// Adds the request and contract rows, folding contracts with the same name where the group allows it.
		/// </summary>
		/// <param name="Rows">The rows to add to.</param>
		private void AddContentRows(List<object> Rows)
		{
			Rows.AddRange(this.petitions);

			if (!this.FoldsSimilar)
			{
				Rows.AddRange(this.contracts);
				return;
			}

			Dictionary<string, List<ContractModel>> ByName = new(StringComparer.CurrentCultureIgnoreCase);
			List<string> Order = [];

			foreach (ContractModel Contract in this.contracts)
			{
				string Name = Contract.DisplayName;

				if (!ByName.TryGetValue(Name, out List<ContractModel>? Members))
				{
					Members = [];
					ByName[Name] = Members;
					Order.Add(Name);
				}

				Members.Add(Contract);
			}

			Dictionary<string, ContractFamilyModel> Kept = new(StringComparer.CurrentCultureIgnoreCase);

			foreach (string Name in Order)
			{
				List<ContractModel> Members = ByName[Name];

				if (Members.Count == 1)
				{
					Rows.Add(Members[0]);
					continue;
				}

				if (!this.families.TryGetValue(Name, out ContractFamilyModel? Family))
					Family = new ContractFamilyModel(Name);

				Family.Members = Members;
				Kept[Name] = Family;
				Rows.Add(Family);
			}

			this.families.Clear();
			foreach (KeyValuePair<string, ContractFamilyModel> Pair in Kept)
				this.families[Pair.Key] = Pair.Value;
		}

		/// <summary>
		/// Updates the row of a foldable group: how many contracts it holds, counted in all when the count is known, and if it
		/// is open.
		/// </summary>
		private void UpdateFold()
		{
			if (this.fold is null)
				return;

			int Total = this.totalCount ?? this.ItemCount;
			bool More = !this.totalCount.HasValue && this.HasMore;

			if (ContractListRules.UsesSingular(Total, More))
				this.fold.CountText = ServiceRef.Localizer[nameof(AppResources.ContractCountOne)];
			else
			{
				string Number = ContractListRules.CountText(Total, More, CultureInfo.CurrentCulture) ?? Total.ToString(CultureInfo.CurrentCulture);
				this.fold.CountText = ServiceRef.Localizer[nameof(AppResources.ContractFamilyCount), Number];
			}

			this.fold.IsExpanded = this.isExpanded;
		}

		/// <summary>
		/// Tells the heading that the count may have changed.
		/// </summary>
		private void NotifyCountChanged()
		{
			base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.CountText)));
			base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.HasCount)));
			base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.HeadingDescription)));
		}
	}
}
