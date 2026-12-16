using System.Collections;
using System.Collections.ObjectModel;
using CommunityToolkit.Maui.Core.Extensions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.Services.Wallet.Tokens;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.MVVM;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels;
using NeuroAccessMaui.UI.Popups;
using NeuroAccessMaui.UI.Popups.QR;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts
{
	/// <summary>
	/// View model responsible for presenting and filtering a list of contracts and templates.
	/// In the contracts list, contracts are grouped as an inbox: what needs the user's action, what is in progress, what is
	/// signed and what has ended. Templates are listed newest first, one row per title, with older versions folded under the
	/// newest.
	/// </summary>
	/// <remarks>
	/// The contracts list shows its rows, or a state in their place: loading, empty, no matches, offline, or an error, as
	/// <see cref="ContractListFacts.Evaluate"/> decides. A list that is empty waits for the contracts to be read from the server
	/// before it says there are none.
	/// </remarks>
	public partial class MyContractsViewModel : BaseViewModel, IDisposable
	{
		private const int ReloadDelayMs = 300;
		private const int GroupPageSize = 10;
		private const int PickerBatchSize = 50;
		private const int MaxTemplates = 500;
		private const int TemplatePlaceholderDelayMs = 200;
		private const int UpToDateDisplayMs = 1500;

		/// <summary>
		/// Settings key, followed by the Neuron's domain, that remembers that templates for creating tokens have been
		/// searched for there. After the first search, the picker only searches when the user asks.
		/// </summary>
		private const string templatesSearchedKey = "TokenTemplatesSearched.";

		/// <summary>
		/// How many missing templates are downloaded in one request.
		/// </summary>
		private const int templateBatchSize = 25;

		/// <summary>
		/// How long the list waits for the app to connect before an empty list says that the phone is offline, so a list
		/// opened while the app connects doesn't flash the offline state.
		/// </summary>
		private static readonly TimeSpan offlineGrace = TimeSpan.FromSeconds(3);

		private readonly ContractsListMode contractsListMode;
		private readonly TaskCompletionSource<Contract?>? selection;
		private readonly ContractPickerFilter? pickerFilter;
		private readonly bool isInbox;
		private readonly Dictionary<ContractListGroup, ContractGroupModel> groups = [];
		private Contract? selectedContract = null;
		private readonly int contractBatchSize = 10;
		private readonly List<TemplateGroupModel> allTemplates = [];
		private readonly HashSet<string> knownTemplateIds = new(StringComparer.OrdinalIgnoreCase);

		private readonly SemaphoreSlim loadLock = new(1, 1);
		private CancellationTokenSource? reloadCancellation;
		private CancellationTokenSource? petitionReloadCancellation;
		private INotificationServiceV2? notificationService;
		private IReadOnlyList<ContractPetitionModel> allPetitions = [];
		private DateTime graceStart = DateTime.UtcNow;
		private int needsYouContracts;
		private bool isSyncRefreshRunning;
		private bool isLoaded;
		private bool loadFailed;
		private bool hasSynced;
		private bool isSyncing;
		private bool syncFailed;
		private bool isSubscribed;
		private bool disposed;
		private bool templatesLoaded;
		private bool isTemplatePlaceholderDue;
		private bool showTemplatesUpToDate;

		private int loadedContracts;
		private string searchText = string.Empty;

		/// <summary>
		/// Remaining items threshold for incremental loading. 0 enables loading, -1 disables.
		/// </summary>
		[ObservableProperty]
		private int hasMore = 0; // 0 means collectionView will load more when scrolles. -1 means event wont be fired.

		/// <summary>
		/// Gets or sets whether template sharing via QR is available in the current mode.
		/// </summary>
		[ObservableProperty]
		private bool canShareTemplate;

		/// <summary>
		/// If the list is being refreshed with a pull to refresh.
		/// </summary>
		[ObservableProperty]
		private bool isRefreshing;

		/// <summary>
		/// If the header has a Back button. A host that shows the list as part of its own page turns it off.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HeaderBackCommand))]
		[NotifyPropertyChangedFor(nameof(IsCompactHeader))]
		private bool showsCloseAction = true;

		/// <summary>
		/// What the list shows: its rows, or loading, empty, no matches, offline or an error in their place.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsLoading))]
		[NotifyPropertyChangedFor(nameof(ShowsEmpty))]
		[NotifyPropertyChangedFor(nameof(ShowsNoMatches))]
		[NotifyPropertyChangedFor(nameof(ShowsOffline))]
		[NotifyPropertyChangedFor(nameof(ShowsFailed))]
		[NotifyPropertyChangedFor(nameof(ShowsSearch))]
		private ContractListState listState = ContractListState.Loading;

		/// <summary>
		/// The text in the search field.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsSearch))]
		private string? searchFieldText;

		/// <summary>
		/// Creates an instance of the <see cref="MyContractsViewModel"/> class.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public MyContractsViewModel(MyContractsNavigationArgs? Args)
		{
			this.IsBusy = true;
			this.Action = SelectContractAction.ViewContract;

			this.loadedContracts = 0;
			this.hasMore = 0;

			if (Args is not null)
			{
				this.contractsListMode = Args.Mode;
				this.Action = Args.Action;
				this.selection = Args.Selection;
				this.pickerFilter = Args.Filter;

				switch (this.contractsListMode)
				{
					case ContractsListMode.Contracts:
						this.Title = ServiceRef.Localizer[nameof(AppResources.Contracts)];
						this.Description = ServiceRef.Localizer[nameof(AppResources.ContractsInfoText)];
						this.CanShareTemplate = false;
						break;

					case ContractsListMode.ContractTemplates:
						this.Title = ServiceRef.Localizer[nameof(AppResources.ContractTemplates)];
						this.Description = ServiceRef.Localizer[nameof(AppResources.ContractTemplatesInfoText)];
						this.CanShareTemplate = true;
						break;

					case ContractsListMode.TokenCreationTemplates:
						this.Title = ServiceRef.Localizer[nameof(AppResources.TokenCreationTemplates)];
						this.Description = ServiceRef.Localizer[nameof(AppResources.TokenCreationTemplatesInfoText)];
						this.CanShareTemplate = true;
						break;
				}
			}
			else
				this.Title = ServiceRef.Localizer[nameof(AppResources.Contracts)];

			this.isInbox = this.contractsListMode == ContractsListMode.Contracts && this.Action == SelectContractAction.ViewContract;

			if (this.isInbox)
			{
				this.EmptyDescription = ServiceRef.Localizer[nameof(AppResources.ContractsEmptyDescription)];
				this.HasMore = -1;   // Groups load more with their own button.
			}

			foreach (ContractListGroup Group in ContractListRules.GroupOrder)
				this.groups[Group] = new ContractGroupModel(Group, GetGroupTitle(Group));
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			this.IsBusy = true;

			if (!this.isSubscribed)
			{
				ServiceRef.ContractStore.ContractChanged += this.ContractStore_ContractChanged;

				if (this.isInbox)
				{
					this.notificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
					this.notificationService.OnNotificationAdded += this.NotificationService_OnNotificationAdded;
					ServiceRef.XmppService.ConnectionStateChanged += this.XmppService_ConnectionStateChanged;
					ServiceRef.NetworkService.ConnectivityChanged += this.NetworkService_ConnectivityChanged;
				}

				this.isSubscribed = true;
			}

			if (this.isInbox)
			{
				this.StartOfflineGrace();

				await this.LoadInboxAsync();
				await this.ShowLoadedAsync();

				// The contracts on the phone show at once. Those that changed on the server follow when the sync is done, and
				// an empty list keeps loading until then, so "No contracts yet" doesn't show before the contracts arrive.
				_ = this.EnsureSyncedAsync(false);
			}
			else if (this.IsTemplateList)
			{
				// Templates on the phone show at once. Placeholder rows only show if they take a moment. Templates for
				// creating tokens are looked for afterwards the first time, while the list can be used, and after that only
				// when the user asks.
				bool LooksForTemplates = this.contractsListMode == ContractsListMode.TokenCreationTemplates &&
					!await HasSearchedTemplatesAsync();

				await MainThread.InvokeOnMainThreadAsync(() => { this.IsCheckingTemplates = LooksForTemplates; });
				_ = this.ShowTemplatePlaceholderWhenSlowAsync();

				try
				{
					await this.LoadTemplatesAsync();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.templatesLoaded = true;
					this.UpdateTemplateState();
				});

				await this.ShowLoadedAsync();

				if (LooksForTemplates)
					_ = this.DownloadMissingTemplatesAsync();
			}
			else
			{
				string Requirement = await this.GetPickerRequirementAsync();
				await MainThread.InvokeOnMainThreadAsync(() => this.EmptyDescription = Requirement);

				await this.LoadContracts();
				await this.ShowLoadedAsync();
			}
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			if (this.selection is not null && this.selection.Task.IsCompleted)
			{
				await this.GoBack();
				return;
			}

			if (this.isInbox && this.isLoaded)
			{
				this.SchedulePetitionReload();   // A request may have been answered on its own page.
				_ = this.EnsureSyncedAsync(false);
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			if (this.isSubscribed)
			{
				ServiceRef.ContractStore.ContractChanged -= this.ContractStore_ContractChanged;

				if (this.notificationService is not null)
					this.notificationService.OnNotificationAdded -= this.NotificationService_OnNotificationAdded;

				if (this.isInbox)
				{
					ServiceRef.XmppService.ConnectionStateChanged -= this.XmppService_ConnectionStateChanged;
					ServiceRef.NetworkService.ConnectivityChanged -= this.NetworkService_ConnectivityChanged;
				}

				this.isSubscribed = false;
			}

			this.reloadCancellation?.Cancel();
			this.petitionReloadCancellation?.Cancel();

			this.selection?.TrySetResult(this.selectedContract);

			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Gets or sets the title for the view displaying contracts.
		/// </summary>
		[ObservableProperty]
		private string? title;

		/// <summary>
		/// Gets or sets the introductory text for the view displaying contracts.
		/// </summary>
		[ObservableProperty]
		private string? description;

		/// <summary>
		/// The action to take when contact has been selected.
		/// </summary>
		[ObservableProperty]
		private SelectContractAction action;

		/// <summary>
		/// If the list is the contracts inbox, grouped by what the contracts need. Home's Contracts row opens it.
		/// </summary>
		public bool IsInbox => this.isInbox;

		/// <summary>
		/// If the list is a template picker: contract templates, or templates for creating tokens.
		/// </summary>
		public bool IsTemplateList => this.contractsListMode != ContractsListMode.Contracts;

		/// <summary>
		/// What the header's Back button does: going back when the list is a page of its own, or nothing, which hides the
		/// button, when a host shows the list inside its own page.
		/// </summary>
		public IAsyncRelayCommand? HeaderBackCommand => this.ShowsCloseAction ? this.GoBackCommand : null;

		/// <summary>
		/// If the header's title is drawn smaller, as on pages below a tab.
		/// </summary>
		public bool IsCompactHeader => this.ShowsCloseAction;

		/// <summary>
		/// The rows of the list: the inbox's groups, or the flat list of contracts to pick from.
		/// </summary>
		public IEnumerable Items => this.isInbox ? (IEnumerable)this.Groups : this.Contracts;

		/// <summary>
		/// If the list is loading.
		/// </summary>
		public bool ShowsLoading => this.ListState == ContractListState.Loading;

		/// <summary>
		/// If the list says there are no contracts.
		/// </summary>
		public bool ShowsEmpty => this.ListState == ContractListState.Empty;

		/// <summary>
		/// If the list says that a search found nothing.
		/// </summary>
		public bool ShowsNoMatches => this.ListState == ContractListState.NoMatches;

		/// <summary>
		/// If the list says that the contracts show when the phone is online.
		/// </summary>
		public bool ShowsOffline => this.ListState == ContractListState.Offline;

		/// <summary>
		/// If the list says that the contracts couldn't be loaded.
		/// </summary>
		public bool ShowsFailed => this.ListState == ContractListState.Failed;

		/// <summary>
		/// If the search field shows: while there are contracts to search, and while a search is applied, so the field
		/// doesn't go away while the user types.
		/// </summary>
		public bool ShowsSearch => this.ListState is ContractListState.List or ContractListState.NoMatches ||
			!string.IsNullOrEmpty(this.SearchFieldText);

		/// <summary>
		/// What the list says when it is empty. An empty list of token creation templates says how to get one.
		/// </summary>
		public string EmptyText
		{
			get
			{
				if (this.contractsListMode == ContractsListMode.TokenCreationTemplates)
					return ServiceRef.Localizer[nameof(AppResources.NoCreationTemplates)];

				if (this.isInbox)
					return ServiceRef.Localizer[nameof(AppResources.ContractsEmptyHeading)];

				if (this.pickerFilter is not null)
					return ServiceRef.Localizer[nameof(AppResources.ContractPickerEmptyHeading)];

				return ServiceRef.Localizer[nameof(AppResources.NoContractsFound)];
			}
		}

		/// <summary>
		/// What an empty list explains under its heading: what shows up in the list, or which contracts can be picked.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasEmptyDescription))]
		[NotifyPropertyChangedFor(nameof(EmptyBody))]
		private string emptyDescription = string.Empty;

		/// <summary>
		/// If an empty list explains itself under its heading.
		/// </summary>
		public bool HasEmptyDescription => this.EmptyDescription.Length > 0;

		/// <summary>
		/// How to get a contract that would show up in an empty list.
		/// </summary>
		public string EmptyHint
		{
			get
			{
				if (this.isInbox)
					return ServiceRef.Localizer[nameof(AppResources.ContractsEmptyHint)];

				if (this.pickerFilter is not null)
					return ServiceRef.Localizer[nameof(AppResources.ContractPickerEmptyHint)];

				return string.Empty;
			}
		}

		/// <summary>
		/// If an empty list says how to get a contract for it.
		/// </summary>
		public bool HasEmptyHint => this.EmptyHint.Length > 0;

		/// <summary>
		/// The text under the heading of an empty list: what shows up in the list, and for a list to pick from, how to get a
		/// contract that can be picked. The contracts inbox offers to start a contract instead of explaining how.
		/// </summary>
		public string EmptyBody
		{
			get
			{
				string Hint = this.isInbox ? string.Empty : this.EmptyHint;

				if (Hint.Length == 0)
					return this.EmptyDescription;

				if (this.EmptyDescription.Length == 0)
					return Hint;

				return this.EmptyDescription + Environment.NewLine + Environment.NewLine + Hint;
			}
		}

		/// <summary>
		/// The action of an empty list: starting a new contract in the inbox, and nothing in a list to pick from.
		/// </summary>
		public string? EmptyActionText => this.isInbox ? ServiceRef.Localizer[nameof(AppResources.HomeNewContract)].Value : null;

		/// <summary>
		/// Says which contracts can be picked: those made from the template the value asks for, by the template's title when
		/// the phone has it, or else those of the kind the value asks for.
		/// </summary>
		/// <returns>The sentence, or an empty string when the list isn't for picking a contract.</returns>
		private async Task<string> GetPickerRequirementAsync()
		{
			ContractPickerFilter? Filter = this.pickerFilter;
			if (Filter is null)
				return string.Empty;

			if (string.IsNullOrEmpty(Filter.TemplateId))
				return ServiceRef.Localizer[nameof(AppResources.ContractPickerNeedsKind)];

			string TemplateName = Filter.TemplateId.Length > 12 ? Filter.TemplateId[..8] + "…" : Filter.TemplateId;

			try
			{
				ContractReference? Template = await ServiceRef.ContractStore.GetAsync(Filter.TemplateId);
				string? Title = string.IsNullOrWhiteSpace(Template?.Category) ? Template?.Name : Template.Category;

				if (!string.IsNullOrWhiteSpace(Title))
					TemplateName = Title.Trim();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return ServiceRef.Localizer[nameof(AppResources.ContractPickerNeedsTemplate), TemplateName];
		}

		/// <summary>
		/// Holds the flat list of contracts to display.
		/// </summary>
		public ObservableCollection<ContractModel> Contracts { get; } = [];

		/// <summary>
		/// The groups of the contracts inbox that have rows, in the order they are shown.
		/// </summary>
		public ObservableCollection<ContractGroupModel> Groups { get; } = [];

		/// <summary>
		/// Gets the localized title of a group of the contracts inbox.
		/// </summary>
		/// <param name="Group">The group.</param>
		/// <returns>The title: Needs you, Waiting for others, Active, or Ended and declined.</returns>
		private static string GetGroupTitle(ContractListGroup Group)
		{
			return Group switch
			{
				ContractListGroup.NeedsAction => ServiceRef.Localizer[nameof(AppResources.ContractGroupNeedsAction)],
				ContractListGroup.InProgress => ServiceRef.Localizer[nameof(AppResources.ContractGroupInProgress)],
				ContractListGroup.Signed => ServiceRef.Localizer[nameof(AppResources.ContractGroupSigned)],
				_ => ServiceRef.Localizer[nameof(AppResources.ContractGroupEnded)]
			};
		}

		/// <summary>
		/// Executed when a row is tapped. A contract is opened or selected, based on <see cref="Action"/>. A contract request
		/// opens the request.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ContractSelected(object? parameter)
		{
			if (parameter is ContractPetitionModel Petition)
			{
				await this.PetitionSelectedAsync(Petition);
				return;
			}

			if (parameter is not ContractModel model)
				return;

			try
			{
				this.IsBusy = true;
				await Task.Yield();
				await this.ContractSelectedAsync(model);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				this.IsBusy = false;
			}
		}

		/// <summary>
		/// Starts a new contract: opens the templates to pick one from.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task NewContractAsync()
		{
			try
			{
				MyContractsNavigationArgs Args = new(ContractsListMode.ContractTemplates);
				await ServiceRef.NavigationService.GoToAsync(nameof(MyContractsPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertContractTemplatesNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Explains what contracts are, in a sheet.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ExplainAsync()
		{
			try
			{
				ExplainerPopup Sheet = new(nameof(AppResources.ContractsWhatAreThey),
					nameof(AppResources.ContractsExplanation), nameof(AppResources.ContractsListExplanation))
				{
					AutomationId = AutomationIds.PopupContractsListExplain
				};
				await Sheet.ShowAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Tries again after the contracts couldn't be loaded, or while the phone is offline: reads the contracts on the phone
		/// again if that failed, connects again if the app isn't connected, and else reads the contracts from the server.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task RetryAsync()
		{
			try
			{
				await MainThread.InvokeOnMainThreadAsync(this.StartOfflineGrace);

				if (this.loadFailed)
				{
					if (this.isInbox)
						await this.LoadInboxAsync();
					else
						await this.ApplySearchFilter();

					await this.ShowLoadedAsync();
				}

				if (!this.isInbox)
					return;

				if (ServiceRef.XmppService.IsOnline)
					await this.EnsureSyncedAsync(true);
				else
					await ServiceRef.XmppService.ReconnectNowAsync();   // The list reads from the server once connected.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				MainThread.BeginInvokeOnMainThread(this.UpdateListState);
			}
		}

		/// <summary>
		/// Opens or closes a folded group, such as the ended and declined contracts.
		/// </summary>
		/// <param name="Parameter">The group's row.</param>
		[RelayCommand]
		private void ToggleGroup(object? Parameter)
		{
			if (Parameter is ContractGroupFoldModel Fold && this.groups.TryGetValue(Fold.Group, out ContractGroupModel? Group))
				Group.IsExpanded = !Group.IsExpanded;
		}

		partial void OnSearchFieldTextChanged(string? Value)
		{
			this.UpdateSearch(Value);
		}

		/// <summary>
		/// Should be called by page on text change. Contracts are searched by text over every group, after a short pause in
		/// typing.
		/// </summary>
		public void UpdateSearch(string? text)
		{
			this.searchText = text?.Trim() ?? string.Empty;
			this.ScheduleReload();
		}

		/// <summary>
		/// Clears and repopulates the visible Contracts collection based on search.
		/// </summary>
		private async Task ApplySearchFilter()
		{
			await this.loadLock.WaitAsync();
			try
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.Contracts.Clear();
					this.loadedContracts = 0;
					this.HasMore = 0;
				});

				await this.LoadContractsLockedAsync();
			}
			finally
			{
				this.loadLock.Release();
			}
		}

		/// <summary>
		/// Updates the list when a stored contract changes. In the inbox, a single change updates its row in place. A finished
		/// sync, a search, and changes to the flat lists reload the list.
		/// </summary>
		private Task ContractStore_ContractChanged(object? Sender, ContractChangedEventArgs e)
		{
			if (e.Kind == ContractChangeKind.SyncCompleted)
			{
				if (!this.isSyncRefreshRunning)   // A sync the list runs itself reloads the list when it is done.
					this.ScheduleReload();

				return Task.CompletedTask;
			}

			if (e.Reference is not null && e.Reference.IsTemplate != (this.contractsListMode != ContractsListMode.Contracts))
				return Task.CompletedTask;

			if (this.isInbox)
			{
				if (string.IsNullOrEmpty(this.searchText) || e.Kind == ContractChangeKind.Viewed)
					MainThread.BeginInvokeOnMainThread(() => this.ApplyChange(e));
				else
					this.ScheduleReload();

				return Task.CompletedTask;
			}

			if (e.Kind == ContractChangeKind.Viewed)
				return Task.CompletedTask;

			this.ScheduleReload();
			return Task.CompletedTask;
		}

		/// <summary>
		/// Updates the petition rows when a petition notification is added or changes state.
		/// </summary>
		private Task NotificationService_OnNotificationAdded(object? Sender, NotificationRecordEventArgs e)
		{
			if (string.Equals(e.Record.Channel, Constants.PushChannels.Petitions, StringComparison.Ordinal))
				this.SchedulePetitionReload();

			return Task.CompletedTask;
		}

		/// <summary>
		/// Shows what the list can do when the connection to the server changes, and reads the contracts from the server
		/// once the app is connected, if that hasn't been done.
		/// </summary>
		private Task XmppService_ConnectionStateChanged(object? Sender, XmppState NewState)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.UpdateListState();

				if (ServiceRef.XmppService.IsOnline && !this.hasSynced)
					_ = this.EnsureSyncedAsync(false);
			});

			return Task.CompletedTask;
		}

		/// <summary>
		/// Shows what the list can do when the phone's internet access changes.
		/// </summary>
		private void NetworkService_ConnectivityChanged(object? Sender, ConnectivityChangedEventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(this.UpdateListState);
		}

		/// <summary>
		/// Applies a single change to the inbox: moves, updates, adds or removes the contract's row. Called on the main thread.
		/// </summary>
		/// <param name="e">The change.</param>
		private void ApplyChange(ContractChangedEventArgs e)
		{
			try
			{
				ContractModel? Row = this.FindRow(e.ContractId?.Value, out ContractGroupModel? OldGroup);
				ContractReference? Ref = e.Reference;

				if (Ref is null)
				{
					// Removed, or deleted on the server without a kept copy.
					if (Row is not null && OldGroup is not null)
					{
						OldGroup.RemoveContract(Row);
						OldGroup.LoadedCount = Math.Max(0, OldGroup.LoadedCount - 1);

						if (OldGroup.Count == 0 && OldGroup.HasMore)
							this.ScheduleReload();
					}
				}
				else
				{
					if (!this.groups.TryGetValue(Ref.ListGroup, out ContractGroupModel? NewGroup))
					{
						this.ScheduleReload();
						return;
					}

					if (e.Kind == ContractChangeKind.Viewed)
					{
						// Viewing only clears the unread dot; the row keeps its place.
						Row?.Update(Ref);
						return;
					}

					if (Row is not null && OldGroup is not null)
					{
						OldGroup.RemoveContract(Row);
						OldGroup.LoadedCount = Math.Max(0, OldGroup.LoadedCount - 1);
						Row.Update(Ref);
					}
					else
						Row = new ContractModel(Ref);

					if (NewGroup.InsertContract(Row))
						NewGroup.LoadedCount++;
				}

				this.UpdateVisibleGroups();
				this.UpdateListState();
				_ = this.UpdateCountsAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Finds the inbox row of a contract.
		/// </summary>
		/// <param name="ContractId">The contract ID.</param>
		/// <param name="Group">The group the row is in, if found.</param>
		/// <returns>The row, or null if the contract isn't listed.</returns>
		private ContractModel? FindRow(string? ContractId, out ContractGroupModel? Group)
		{
			foreach (ContractGroupModel Model in this.groups.Values)
			{
				ContractModel? Row = Model.FindContract(ContractId);
				if (Row is not null)
				{
					Group = Model;
					return Row;
				}
			}

			Group = null;
			return null;
		}

		/// <summary>
		/// Shows the groups that have rows, in order, and hides empty ones. Called on the main thread.
		/// </summary>
		private void UpdateVisibleGroups()
		{
			int Index = 0;

			foreach (ContractListGroup Group in ContractListRules.GroupOrder)
			{
				ContractGroupModel Model = this.groups[Group];
				int Current = this.Groups.IndexOf(Model);

				if (Model.Count > 0)
				{
					if (Current < 0)
						this.Groups.Insert(Index, Model);

					Index++;
				}
				else if (Current >= 0)
					this.Groups.RemoveAt(Current);
			}
		}

		/// <summary>
		/// Decides what the list shows, from what it has loaded, the sync and the connection. Called on the main thread.
		/// </summary>
		private void UpdateListState()
		{
			if (this.IsTemplateList)
				return;

			bool InGrace = DateTime.UtcNow - this.graceStart < offlineGrace;
			XmppState State = ServiceRef.XmppService.State;

			ContractListFacts Facts = new()
			{
				HasLoaded = this.isLoaded,
				LoadFailed = this.loadFailed,
				RowCount = this.isInbox ? this.Groups.Count : this.Contracts.Count,
				IsSearching = !string.IsNullOrEmpty(this.searchText),
				CanSync = this.isInbox && ServiceRef.TagProfile.LegalIdentity is not null,
				HasSynced = this.hasSynced,
				IsSyncing = this.isSyncing,
				SyncFailed = this.syncFailed,
				HasInternet = ServiceRef.NetworkService.IsOnline,
				IsConnected = ServiceRef.XmppService.IsOnline,
				IsConnecting = InGrace || State is not (XmppState.Offline or XmppState.Error or XmppState.Connected),
				WasOffline = !InGrace && this.ListState == ContractListState.Offline
			};
			this.ListState = Facts.Evaluate();
		}

		/// <summary>
		/// Gives the app a moment to connect before an empty list says the phone is offline, and decides again when the
		/// moment has passed. Called on the main thread.
		/// </summary>
		private void StartOfflineGrace()
		{
			this.graceStart = DateTime.UtcNow;
			_ = this.UpdateListStateAfterGraceAsync();
		}

		/// <summary>
		/// Decides again what the list shows once the moment the app has to connect has passed.
		/// </summary>
		private async Task UpdateListStateAfterGraceAsync()
		{
			try
			{
				await Task.Delay(offlineGrace);
				MainThread.BeginInvokeOnMainThread(this.UpdateListState);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Ends the first load: the list shows its rows, or the state in their place.
		/// </summary>
		private Task ShowLoadedAsync()
		{
			return MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.isLoaded = true;
				this.IsBusy = false;
				this.UpdateListState();
			});
		}

		/// <summary>
		/// Reads the user's contracts from the server, unless that has been done, and reloads the list when it is done. A
		/// sync that ran recently is skipped. Nothing is read while the app isn't connected; the list does it once connected.
		/// </summary>
		/// <param name="Force">If the contracts are read again, even if that was done.</param>
		private async Task EnsureSyncedAsync(bool Force)
		{
			if (!this.isInbox)
				return;

			bool Starts = await MainThread.InvokeOnMainThreadAsync(() =>
			{
				if (this.isSyncing || (this.hasSynced && !Force) || ServiceRef.TagProfile.LegalIdentity is null)
					return false;

				if (!ServiceRef.XmppService.IsOnline)
				{
					this.UpdateListState();
					return false;
				}

				this.isSyncing = true;
				this.syncFailed = false;
				this.UpdateListState();
				return true;
			});

			if (!Starts)
				return;

			bool Completed = false;
			this.isSyncRefreshRunning = true;

			try
			{
				Completed = await ServiceRef.ContractSyncService.SyncAsync(Force, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				this.isSyncRefreshRunning = false;
			}

			await this.LoadInboxAsync();

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.isSyncing = false;

				if (Completed)
					this.hasSynced = true;
				else
					this.syncFailed = true;

				this.isLoaded = true;
				this.IsBusy = false;
				this.UpdateListState();
			});
		}

		/// <summary>
		/// Reloads the list after a short delay. Changes that arrive close together, and typing in the search field, cause
		/// one reload.
		/// </summary>
		private void ScheduleReload()
		{
			CancellationTokenSource Cancellation = new();
			CancellationTokenSource? Previous = Interlocked.Exchange(ref this.reloadCancellation, Cancellation);
			Previous?.Cancel();

			_ = this.ReloadAfterDelayAsync(Cancellation.Token);
		}

		/// <summary>
		/// Waits briefly, so changes that arrive close together cause one reload, and then reloads the list.
		/// </summary>
		/// <param name="CancellationToken">Cancelled when a newer change arrives.</param>
		private async Task ReloadAfterDelayAsync(CancellationToken CancellationToken)
		{
			try
			{
				await Task.Delay(ReloadDelayMs, CancellationToken);
				await this.ReloadAsync();
			}
			catch (OperationCanceledException)
			{
				// A newer change will reload the list.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Reloads the petition rows after a short delay.
		/// </summary>
		private void SchedulePetitionReload()
		{
			CancellationTokenSource Cancellation = new();
			CancellationTokenSource? Previous = Interlocked.Exchange(ref this.petitionReloadCancellation, Cancellation);
			Previous?.Cancel();

			_ = this.ReloadPetitionsAfterDelayAsync(Cancellation.Token);
		}

		/// <summary>
		/// Waits briefly, and then reloads the petition rows under "Needs you", and its count.
		/// </summary>
		/// <param name="CancellationToken">Cancelled when a newer change arrives.</param>
		private async Task ReloadPetitionsAfterDelayAsync(CancellationToken CancellationToken)
		{
			try
			{
				await Task.Delay(ReloadDelayMs, CancellationToken);

				IReadOnlyList<ContractPetitionModel> Petitions = await ContractsNeedingYou.LoadPetitionsAsync();
				CancellationToken.ThrowIfCancellationRequested();

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.allPetitions = Petitions;
					this.groups[ContractListGroup.NeedsAction].SetPetitions(FilterPetitions(Petitions, this.searchText));
					this.UpdateNeedsYouTotal();
					this.UpdateVisibleGroups();
					this.UpdateListState();
				});
			}
			catch (OperationCanceledException)
			{
				// A newer change will reload the petitions.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Reloads the list from the stored contracts.
		/// </summary>
		private async Task ReloadAsync()
		{
			if (this.isInbox)
				await this.LoadInboxAsync();
			else if (this.IsTemplateList)
				await this.LoadTemplatesAsync();
			else
				await this.ApplySearchFilter();

			await this.ShowLoadedAsync();
		}

		/// <summary>
		/// Loads the first page of every inbox group, the pending contract requests, how many contracts need the user, and
		/// how many have ended. While a search is applied, the ended contracts that match show without their folded row.
		/// When the contracts on the phone can't be read, the list says so.
		/// </summary>
		private async Task LoadInboxAsync()
		{
			await this.loadLock.WaitAsync();
			try
			{
				string Search = this.searchText;
				Dictionary<ContractListGroup, IReadOnlyList<ContractReference>> Pages = [];

				foreach (ContractListGroup Group in ContractListRules.GroupOrder)
				{
					Pages[Group] = await ServiceRef.ContractStore.QueryAsync(new ContractListQuery()
					{
						IsTemplate = false,
						Group = Group,
						SearchText = Search,
						Offset = 0,
						MaxCount = GroupPageSize + 1
					});
				}

				int NeedsYouContracts = await ContractsNeedingYou.CountContractsAsync();
				int EndedContracts = await CountEndedContractsAsync(Search);
				IReadOnlyList<ContractPetitionModel> Petitions = await ContractsNeedingYou.LoadPetitionsAsync();

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					foreach (ContractListGroup Group in ContractListRules.GroupOrder)
					{
						ContractGroupModel Model = this.groups[Group];
						IReadOnlyList<ContractReference> Rows = Pages[Group];
						List<ContractReference> Page = [.. Rows.Take(GroupPageSize)];

						Model.IsSearching = !string.IsNullOrEmpty(Search);
						Model.SetContracts(Page);
						Model.LoadedCount = Page.Count;
						Model.HasMore = Rows.Count > GroupPageSize;
					}

					this.needsYouContracts = NeedsYouContracts;
					this.groups[ContractListGroup.Ended].TotalCount = EndedContracts;
					this.allPetitions = Petitions;
					this.loadFailed = false;

					this.groups[ContractListGroup.NeedsAction].SetPetitions(FilterPetitions(Petitions, Search));
					this.UpdateNeedsYouTotal();
					this.UpdateVisibleGroups();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() => this.loadFailed = true);
			}
			finally
			{
				this.loadLock.Release();
			}
		}

		/// <summary>
		/// Counts the contracts that need the user, and those that have ended, again after a single change, and shows the
		/// counts on the group's heading and on the ended contracts' row.
		/// </summary>
		private async Task UpdateCountsAsync()
		{
			try
			{
				string Search = this.searchText;
				int NeedsYou = await ContractsNeedingYou.CountContractsAsync();
				int Ended = await CountEndedContractsAsync(Search);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.needsYouContracts = NeedsYou;
					this.UpdateNeedsYouTotal();

					if (string.Equals(Search, this.searchText, StringComparison.Ordinal))
						this.groups[ContractListGroup.Ended].TotalCount = Ended;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Counts the stored contracts that have ended and match a search, up to <see cref="ContractListRules.MaxCounted"/>,
		/// for the row that stands for them.
		/// </summary>
		/// <param name="SearchText">The search text, or an empty string.</param>
		/// <returns>The count.</returns>
		private static async Task<int> CountEndedContractsAsync(string SearchText)
		{
			IReadOnlyList<ContractReference> Ended = await ServiceRef.ContractStore.QueryAsync(new ContractListQuery()
			{
				IsTemplate = false,
				Group = ContractListGroup.Ended,
				SearchText = SearchText,
				MaxCount = ContractListRules.MaxCounted
			});

			return Ended.Count;
		}

		/// <summary>
		/// Shows how many things need the user on the heading of the "Needs you" group: every contract and request, the same
		/// count as on Home's Contracts row. While a search is applied, the heading counts the matches instead. Called on the
		/// main thread.
		/// </summary>
		private void UpdateNeedsYouTotal()
		{
			this.groups[ContractListGroup.NeedsAction].TotalCount = string.IsNullOrEmpty(this.searchText)
				? ContractListRules.NeedsYouCount(this.needsYouContracts, this.allPetitions.Count)
				: null;
		}

		/// <summary>
		/// Gets the requests that match a search.
		/// </summary>
		/// <param name="Petitions">The pending requests.</param>
		/// <param name="SearchText">The search text, or an empty string.</param>
		/// <returns>The requests that match.</returns>
		private static IReadOnlyList<ContractPetitionModel> FilterPetitions(IReadOnlyList<ContractPetitionModel> Petitions, string SearchText)
		{
			if (string.IsNullOrEmpty(SearchText))
				return Petitions;

			return [.. Petitions.Where(Petition => Petition.Matches(SearchText))];
		}

		/// <summary>
		/// Unfolds or folds contracts with the same name in the inbox.
		/// </summary>
		/// <param name="Parameter">The folded row.</param>
		[RelayCommand]
		private void ToggleFamily(object? Parameter)
		{
			if (Parameter is ContractFamilyModel Family)
				Family.IsExpanded = !Family.IsExpanded;
		}

		/// <summary>
		/// Loads the next page of an inbox group.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task LoadMoreInGroupAsync(object? parameter)
		{
			if (parameter is not ContractGroupModel Group)
				return;

			await this.loadLock.WaitAsync();
			try
			{
				int Offset = await MainThread.InvokeOnMainThreadAsync(() => Group.LoadedCount);

				IReadOnlyList<ContractReference> Rows = await ServiceRef.ContractStore.QueryAsync(new ContractListQuery()
				{
					IsTemplate = false,
					Group = Group.Group,
					SearchText = this.searchText,
					Offset = Offset,
					MaxCount = GroupPageSize + 1
				});

				List<ContractReference> Page = [.. Rows.Take(GroupPageSize)];

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					Group.AddContracts(Page);
					Group.LoadedCount += Page.Count;
					Group.HasMore = Rows.Count > GroupPageSize;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				this.loadLock.Release();
			}
		}

		/// <summary>
		/// Opens a contract request, as a tap on its notification would.
		/// </summary>
		/// <param name="Petition">The request.</param>
		private async Task PetitionSelectedAsync(ContractPetitionModel Petition)
		{
			try
			{
				INotificationIntentRouter Router = ServiceRef.Provider.GetRequiredService<INotificationIntentRouter>();
				await Router.RouteAsync(Petition.ToIntent(), true, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Pull to refresh. In the contracts list, reads every contract from the server first.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task RefreshContractsAsync()
		{
			try
			{
				if (this.isInbox)
				{
					await this.EnsureSyncedAsync(true);
					await this.ReloadAsync();
				}
				else
				{
					if (this.contractsListMode == ContractsListMode.Contracts)
					{
						this.isSyncRefreshRunning = true;
						try
						{
							await ServiceRef.ContractSyncService.SyncAsync(true, CancellationToken.None);
						}
						finally
						{
							this.isSyncRefreshRunning = false;
						}
					}

					await this.ReloadAsync();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.IsRefreshing = false;
				});
			}
		}

		/// <summary>
		/// Handle contract selection.
		/// </summary>
		public async Task ContractSelectedAsync(ContractModel Model)
		{
			try
			{
				ContractReference Ref = Model.ContractRef;

				if (string.IsNullOrEmpty(Ref.ContractId?.Value))
				{
					bool Remove = await MainThread.InvokeOnMainThreadAsync(async () =>
						await ServiceRef.AlertService.ConfirmAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertContractMissingRemoveTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertContractMissingRemoveBody)],
							ServiceRef.Localizer[nameof(AppResources.AlertContractRemoveAction)],
							Mark: AlertMark.Delete));

					if (Remove)
					{
						await ServiceRef.ContractStore.RemoveAsync(Ref.ContractId!);	// Removes the rows with the same missing ID.
						await this.ReloadAsync();
					}

					return;
				}

				switch (this.Action)
				{
					case SelectContractAction.ViewContract:
						await ServiceRef.ContractOrchestratorService.OpenContractAsync(Ref.ContractId!, null);
						break;

					case SelectContractAction.Select:
						Contract? Contract = await Ref.GetContract();
						this.selectedContract = Contract;
						await MainThread.InvokeOnMainThreadAsync(async () =>
						{
							await this.GoBack();
						});
						this.selection?.TrySetResult(Contract);
						break;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return;
			}
		}

		/// <summary>
		/// Legacy helper maintained for compatibility with existing callers.
		/// </summary>
		public void ContractSelected(ContractModel Model)
		{
			_ = this.ContractSelectedAsync(Model);
		}

		/// <summary>
		/// Shares a template reference as a QR code in a popup. A row of the template picker shares its newest version.
		/// </summary>
		[RelayCommand]
		private async Task ShareTemplateQR(object? parameter)
		{
			try
			{
				ContractModel? Model = parameter switch
				{
					TemplateGroupModel Group => Group.Newest,
					ContractModel Contract => Contract,
					_ => null
				};

				if (Model is null)
					return;

				string ContractUri = Model.ContractIdUriString;
				string ContractName = parameter is TemplateGroupModel Row ? Row.Title : Model.Category;

				if (string.IsNullOrEmpty(ContractUri))
					return;

				int Width = Constants.QrCode.DefaultImageWidth;
				int Height = Constants.QrCode.DefaultImageHeight;
				byte[] QrBytes = Services.UI.QR.QrCode.GeneratePng(ContractUri, Width, Height);

				await ShowQRPopup.ShowAsync(QrBytes, ContractUri, ContractName);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Command handler that loads additional contracts when the user scrolls near the end of the list.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task LoadMoreContracts()
		{
			if (this.isInbox || this.IsTemplateList)
				return;

			await this.LoadContracts();
		}

		/// <summary>
		/// Loads a batch of contracts from the database and adds them to the visible list.
		/// </summary>
		private async Task LoadContracts()
		{
			await this.loadLock.WaitAsync();
			try
			{
				await this.LoadContractsLockedAsync();
			}
			finally
			{
				this.loadLock.Release();
			}
		}

		/// <summary>
		/// Loads a batch of contracts from the database and adds them to the visible list. The caller holds the load lock.
		/// When the contracts on the phone can't be read, the list says so.
		/// </summary>
		private async Task LoadContractsLockedAsync()
		{
			try
			{
				IEnumerable<ContractReference>? ContractReferences = await this.LoadFromDatabase();

				if (ContractReferences is null)
				{
					this.HasMore = -1;
					return;
				}

				List<ContractModel> Items = [.. ContractReferences.Select(Ref => new ContractModel(Ref))];

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					foreach (ContractModel Item in Items)
						this.Contracts.Add(Item);

					this.loadFailed = false;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() => this.loadFailed = true);
			}
			finally
			{
				this.loadedContracts += this.contractBatchSize;
			}
		}

		/// <summary>
		/// Queries the database for a batch of contracts consistent with the current search. Also updates
		/// <see cref="HasMore"/> based on result count. Templates are loaded by <see cref="LoadTemplatesAsync"/> instead.
		/// </summary>
		private async Task<IEnumerable<ContractReference>?> LoadFromDatabase()
		{
			if (this.contractsListMode != ContractsListMode.Contracts)
				return null;

			IEnumerable<ContractReference> ContractReferences;

			if (this.pickerFilter is not null)
			{
				// Picking for a contract-reference parameter: only signed contracts that meet its rules, in one list.
				ContractReferences = await this.LoadPickerCandidatesAsync();
				this.HasMore = -1;
			}
			else
			{
				ContractReferences = await ServiceRef.ContractStore.QueryAsync(new ContractListQuery()
				{
					IsTemplate = false,
					SearchText = this.searchText,
					Offset = this.loadedContracts,
					MaxCount = this.contractBatchSize
				});

				// If fetched amount is less than batch size, tell collectionview to not fire load more event.
				this.HasMore = (ContractReferences.Count() < this.contractBatchSize) ? -1 : 0;
			}

			return ContractReferences;
		}

		/// <summary>
		/// Loads the contracts that can be picked for a contract-reference parameter: signed contracts that meet the
		/// parameter's rules for template, provider, machine-readable name and validity dates.
		/// </summary>
		/// <returns>The matching contracts, sorted by last change.</returns>
		private async Task<IEnumerable<ContractReference>> LoadPickerCandidatesAsync()
		{
			List<ContractReference> Result = [];

			if (this.pickerFilter is null || this.loadedContracts > 0)
				return Result;

			DateTime UtcNow = DateTime.UtcNow;
			int Offset = 0;

			while (true)
			{
				IReadOnlyList<ContractReference> Rows = await ServiceRef.ContractStore.QueryAsync(new ContractListQuery()
				{
					IsTemplate = false,
					Group = ContractListGroup.Signed,
					SearchText = this.searchText,
					Offset = Offset,
					MaxCount = PickerBatchSize
				});

				foreach (ContractReference Ref in Rows)
				{
					if (Ref.IsDeletedOnServer)
						continue;

					try
					{
						Contract? Contract = await Ref.GetContract();
						if (Contract is not null && this.pickerFilter.Matches(Contract, UtcNow))
							Result.Add(Ref);
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}

				if (Rows.Count < PickerBatchSize)
					break;

				Offset += Rows.Count;
			}

			return Result;
		}

		#region Template picker

		/// <summary>
		/// The rows of the template picker that match the search: one row per template title, newest first.
		/// </summary>
		public ObservableCollection<TemplateGroupModel> Templates { get; } = [];

		/// <summary>
		/// Text to search the templates' titles for.
		/// </summary>
		[ObservableProperty]
		private string? templateSearchText;

		/// <summary>
		/// If templates that are missing from the phone are being looked for and downloaded.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowTemplateCheckLine))]
		[NotifyPropertyChangedFor(nameof(CanSearchTemplatesAgain))]
		private bool isCheckingTemplates;

		/// <summary>
		/// The line under the search field that says what the template list is doing, if anything.
		/// </summary>
		[ObservableProperty]
		private string? templateStatusText;

		/// <summary>
		/// If <see cref="TemplateStatusText"/> is shown.
		/// </summary>
		[ObservableProperty]
		private bool showTemplateStatus;

		/// <summary>
		/// If placeholder rows are shown while the first templates load.
		/// </summary>
		[ObservableProperty]
		private bool showTemplatePlaceholder;

		/// <summary>
		/// If the template list has rows to show.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowTemplateCheckLine))]
		private bool showTemplateList;

		/// <summary>
		/// If there are no templates at all, once loading and looking for templates have finished.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(TemplateHeadingText))]
		[NotifyPropertyChangedFor(nameof(TemplateDescriptionText))]
		[NotifyPropertyChangedFor(nameof(ShowTemplateSearch))]
		[NotifyPropertyChangedFor(nameof(CanSearchTemplatesAgain))]
		[NotifyPropertyChangedFor(nameof(SearchTemplatesText))]
		private bool showNoTemplates;

		/// <summary>
		/// If a search matched none of the templates.
		/// </summary>
		[ObservableProperty]
		private bool showNoTemplateMatches;

		/// <summary>
		/// If the line along the top of the template list runs, while templates are looked for.
		/// </summary>
		public bool ShowTemplateCheckLine => this.IsCheckingTemplates && this.ShowTemplateList;

		/// <summary>
		/// The template picker's heading.
		/// </summary>
		public string TemplateHeadingText => this.ShowNoTemplates
			? ServiceRef.Localizer[nameof(AppResources.TemplatesNoneHeading)]
			: ServiceRef.Localizer[nameof(AppResources.TemplatePickerHeading)];

		/// <summary>
		/// The text under the template picker's heading.
		/// </summary>
		public string TemplateDescriptionText => this.ShowNoTemplates
			? ServiceRef.Localizer[nameof(AppResources.TemplatesNoneDescription)]
			: ServiceRef.Localizer[nameof(AppResources.TemplatePickerDescription)];

		/// <summary>
		/// If the template search field is shown. There is nothing to search when there are no templates.
		/// </summary>
		public bool ShowTemplateSearch => !this.ShowNoTemplates;

		/// <summary>
		/// If the user can look for templates on the Neuron. Only templates for creating tokens are looked for, and not
		/// while a search runs.
		/// </summary>
		public bool CanSearchTemplatesAgain => this.contractsListMode == ContractsListMode.TokenCreationTemplates && !this.IsCheckingTemplates;

		/// <summary>
		/// The button that looks for templates: "Search again" when there are none, else "Look for new templates".
		/// </summary>
		public string SearchTemplatesText => this.ShowNoTemplates
			? ServiceRef.Localizer[nameof(AppResources.SearchAgain)]
			: ServiceRef.Localizer[nameof(AppResources.TemplatesLookForNew)];

		partial void OnTemplateSearchTextChanged(string? Value)
		{
			this.ApplyTemplateFilter();
		}

		/// <summary>
		/// Shows the placeholder rows if the templates haven't loaded after a moment, so a quick load doesn't flash them.
		/// </summary>
		private async Task ShowTemplatePlaceholderWhenSlowAsync()
		{
			try
			{
				await Task.Delay(TemplatePlaceholderDelayMs);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.isTemplatePlaceholderDue = true;
					this.UpdateTemplateState();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Loads the stored templates, groups the versions of each template under its title, and shows the rows that match
		/// the search. Templates that weren't on the phone when the picker opened are marked as new.
		/// </summary>
		private async Task LoadTemplatesAsync()
		{
			await this.loadLock.WaitAsync();
			try
			{
				IReadOnlyList<ContractReference> Rows = await ServiceRef.ContractStore.QueryAsync(new ContractListQuery()
				{
					IsTemplate = true,
					IsTokenCreationTemplate = this.contractsListMode == ContractsListMode.TokenCreationTemplates ? true : null,
					Offset = 0,
					MaxCount = MaxTemplates
				});

				List<TemplateGroupModel> Groups = GroupTemplates(Rows);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					HashSet<string> ExpandedKeys = new(StringComparer.Ordinal);

					foreach (TemplateGroupModel Group in this.allTemplates)
					{
						if (Group.IsExpanded)
							ExpandedKeys.Add(Group.Key);
					}

					bool IsFirstLoad = !this.templatesLoaded;

					foreach (TemplateGroupModel Group in Groups)
					{
						if (IsFirstLoad)
						{
							foreach (TemplateVersionModel Version in Group.Versions)
								this.knownTemplateIds.Add(Version.Contract.ContractId);
						}
						else
							Group.IsNew = !this.knownTemplateIds.Contains(Group.Newest.ContractId);

						Group.IsExpanded = ExpandedKeys.Contains(Group.Key);
					}

					this.allTemplates.Clear();
					this.allTemplates.AddRange(Groups);
					this.templatesLoaded = true;

					this.ApplyTemplateFilter();
				});
			}
			finally
			{
				this.loadLock.Release();
			}
		}

		/// <summary>
		/// Groups templates by title. Each group lists its versions newest first, and the groups are sorted by their newest
		/// version, newest first.
		/// </summary>
		/// <param name="Rows">The stored templates.</param>
		/// <returns>The rows of the template picker.</returns>
		private static List<TemplateGroupModel> GroupTemplates(IEnumerable<ContractReference> Rows)
		{
			Dictionary<string, List<ContractModel>> ByKey = new(StringComparer.Ordinal);

			foreach (ContractReference Ref in Rows)
			{
				if (string.IsNullOrEmpty(Ref.ContractId?.Value))
					continue;

				ContractModel Model = new(Ref);
				string Key = TemplateGroupModel.GetKey(GetTemplateTitle(Model), Model.ContractId);

				if (!ByKey.TryGetValue(Key, out List<ContractModel>? Versions))
				{
					Versions = [];
					ByKey[Key] = Versions;
				}

				Versions.Add(Model);
			}

			List<TemplateGroupModel> Result = [];

			foreach (List<ContractModel> Versions in ByKey.Values)
			{
				Versions.Sort((A, B) => B.Timestamp.CompareTo(A.Timestamp));
				Result.Add(new TemplateGroupModel(GetTemplateTitle(Versions[0]), Versions));
			}

			Result.Sort((A, B) => B.Newest.Timestamp.CompareTo(A.Newest.Timestamp));

			return Result;
		}

		/// <summary>
		/// Gets the title of a template: its category, or else its name, or else its ID.
		/// </summary>
		/// <param name="Model">The template.</param>
		/// <returns>The title.</returns>
		private static string GetTemplateTitle(ContractModel Model)
		{
			if (!string.IsNullOrWhiteSpace(Model.Category))
				return Model.Category.Trim();

			if (!string.IsNullOrWhiteSpace(Model.Name))
				return Model.Name.Trim();

			return Model.ContractId;
		}

		/// <summary>
		/// Shows the template rows whose titles match the search. Called on the main thread.
		/// </summary>
		private void ApplyTemplateFilter()
		{
			string Query = this.TemplateSearchText?.Trim() ?? string.Empty;

			this.Templates.Clear();

			foreach (TemplateGroupModel Group in this.allTemplates)
			{
				if (Query.Length == 0 || Group.Title.Contains(Query, StringComparison.CurrentCultureIgnoreCase))
					this.Templates.Add(Group);
			}

			this.UpdateTemplateState();
		}

		/// <summary>
		/// Updates what the template picker shows: placeholder rows while the first templates load, the list, the empty
		/// state, and the status line. Called on the main thread.
		/// </summary>
		private void UpdateTemplateState()
		{
			bool HasTemplates = this.allTemplates.Count > 0;
			bool IsWaiting = !this.templatesLoaded || (!HasTemplates && this.IsCheckingTemplates);
			string? Status = null;

			this.ShowTemplatePlaceholder = IsWaiting && this.isTemplatePlaceholderDue;
			this.ShowTemplateList = this.Templates.Count > 0;
			this.ShowNoTemplates = !IsWaiting && !HasTemplates;
			this.ShowNoTemplateMatches = HasTemplates && this.Templates.Count == 0;

			if (IsWaiting)
			{
				if (this.isTemplatePlaceholderDue)
					Status = ServiceRef.Localizer[nameof(AppResources.TemplatesLooking)];
			}
			else if (this.IsCheckingTemplates && HasTemplates)
				Status = ServiceRef.Localizer[nameof(AppResources.TemplatesChecking)];
			else if (this.showTemplatesUpToDate && HasTemplates)
				Status = ServiceRef.Localizer[nameof(AppResources.TemplatesUpToDate)];

			this.TemplateStatusText = Status;
			this.ShowTemplateStatus = Status is not null;
		}

		/// <summary>
		/// Looks for templates for creating tokens that aren't on the phone, and downloads them. The list stays usable
		/// meanwhile, and templates that arrive are added to it and marked as new.
		/// </summary>
		private async Task CheckForNewTemplatesAsync()
		{
			bool IsAlreadyChecking = await MainThread.InvokeOnMainThreadAsync(() =>
			{
				if (this.IsCheckingTemplates)
					return true;

				this.IsCheckingTemplates = true;
				this.showTemplatesUpToDate = false;
				this.UpdateTemplateState();
				return false;
			});

			if (!IsAlreadyChecking)
				await this.DownloadMissingTemplatesAsync();
		}

		/// <summary>
		/// Downloads the templates for creating tokens that aren't on the phone, reloads the list, and ends the check. The
		/// caller has set <see cref="IsCheckingTemplates"/>.
		/// </summary>
		private async Task DownloadMissingTemplatesAsync()
		{
			bool Completed = false;

			try
			{
				List<string> Missing = [];

				foreach (string TemplateId in await ServiceRef.TokenTemplateService.GetCreationTemplatesAsync())
				{
					try
					{
						ContractReference? Existing = await ServiceRef.ContractStore.GetAsync(TemplateId);

						if (Existing is null || !Existing.IsTemplate || !Existing.ContractLoaded)
							Missing.Add(TemplateId);
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}

				if (Missing.Count > 0)
					await DownloadTemplatesAsync(Missing);

				Completed = true;
				await ServiceRef.SettingsService.SaveState(GetTemplatesSearchedKey(), true);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			try
			{
				// The templates that arrived are listed before the check ends, so the picker never says it's empty in between.
				await this.LoadTemplatesAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			bool ShowsUpToDate = await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.IsCheckingTemplates = false;
				this.showTemplatesUpToDate = Completed && this.allTemplates.Count > 0;
				this.UpdateTemplateState();
				return this.showTemplatesUpToDate;
			});

			if (!ShowsUpToDate)
				return;

			await Task.Delay(UpToDateDisplayMs);

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.showTemplatesUpToDate = false;
				this.UpdateTemplateState();
			});
		}

		/// <summary>
		/// Uses a template: the newest version when a row is tapped, or the version that was tapped.
		/// </summary>
		/// <param name="Parameter">The row, or the version.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task TemplateSelectedAsync(object? Parameter)
		{
			ContractModel? Model = Parameter switch
			{
				TemplateGroupModel Group => Group.Newest,
				TemplateVersionModel Version => Version.Contract,
				_ => null
			};

			if (Model is null)
				return;

			try
			{
				await this.ContractSelectedAsync(Model);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows or hides the versions of a template.
		/// </summary>
		/// <param name="Parameter">The row.</param>
		[RelayCommand]
		private void ToggleVersions(object? Parameter)
		{
			if (Parameter is TemplateGroupModel Group)
				Group.IsExpanded = !Group.IsExpanded;
		}

		/// <summary>
		/// Scans a template's QR code, saves the template, and uses it as if its row was tapped.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ScanTemplateQrAsync()
		{
			try
			{
				ContractLinkData? Scan = await QrCode.GetQrService().ScanContractAsync(nameof(AppResources.ScanQRCode));
				Contract? Template = Scan?.Contract;

				if (Template is null)
					return;

				if (!this.IsUsableTemplate(Template))
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertContractTemplateQrTitle)],
						ServiceRef.Localizer[nameof(AppResources.TemplateQrNotUsable)]);
					return;
				}

				ContractReference Ref = await ServiceRef.ContractStore.UpsertAsync(Template, ContractOrigin.Opened);

				// Values in the code are filled in, as when the code is scanned from the main scan button.
				if (this.Action == SelectContractAction.ViewContract && Scan is not null && Scan.Parameters.Count > 0)
				{
					await ServiceRef.ContractOrchestratorService.OpenContractAsync(Template.ContractId,
						new ContractOpenOptions { ParameterValues = Scan.Parameters });
				}
				else
					await this.ContractSelectedAsync(new ContractModel(Ref));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Looks for templates again, after nothing was found.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private Task SearchTemplatesAgainAsync()
		{
			ServiceRef.TokenTemplateService.ForgetSearches();
			return this.CheckForNewTemplatesAsync();
		}

		/// <summary>
		/// Gets the settings key that remembers that templates for creating tokens have been searched for on the user's Neuron.
		/// </summary>
		/// <returns>The key.</returns>
		private static string GetTemplatesSearchedKey()
		{
			return templatesSearchedKey + (ServiceRef.TagProfile.Domain ?? string.Empty);
		}

		/// <summary>
		/// Checks if templates for creating tokens have been searched for on the user's Neuron before.
		/// </summary>
		/// <returns>If they have.</returns>
		private static async Task<bool> HasSearchedTemplatesAsync()
		{
			try
			{
				return await ServiceRef.SettingsService.RestoreBoolState(GetTemplatesSearchedKey());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Downloads templates and saves them on the phone, in batches of <see cref="templateBatchSize"/> per request.
		/// </summary>
		/// <param name="TemplateIds">The templates to download.</param>
		private static async Task DownloadTemplatesAsync(IReadOnlyList<string> TemplateIds)
		{
			for (int Offset = 0; Offset < TemplateIds.Count; Offset += templateBatchSize)
				await DownloadTemplateBatchAsync([.. TemplateIds.Skip(Offset).Take(templateBatchSize)]);
		}

		/// <summary>
		/// Downloads a batch of templates in one request and saves them on the phone. If the request fails, the batch is
		/// downloaded one template at a time, so one template that can't be read doesn't stop the others.
		/// </summary>
		/// <param name="TemplateIds">The templates to download.</param>
		private static async Task DownloadTemplateBatchAsync(string[] TemplateIds)
		{
			try
			{
				ContractsEventArgs e = await ServiceRef.XmppService.ContractsClient.GetContractsAsync(TemplateIds);

				if (e.Ok)
				{
					foreach (Contract Template in e.Contracts ?? [])
					{
						if (Template is not null)
							await ServiceRef.ContractStore.UpsertAsync(Template, ContractOrigin.Opened);
					}

					return;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			foreach (string TemplateId in TemplateIds)
			{
				try
				{
					Contract? Template = await ServiceRef.XmppService.GetContract(TemplateId);
					if (Template is not null)
						await ServiceRef.ContractStore.UpsertAsync(Template, ContractOrigin.Opened);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}
		}

		/// <summary>
		/// Checks if a scanned contract can be used in this picker: it must be a template, and in the token picker, a
		/// template for creating tokens.
		/// </summary>
		/// <param name="Template">The scanned contract.</param>
		/// <returns>If the contract can be used.</returns>
		private bool IsUsableTemplate(Contract Template)
		{
			if (Template.PartsMode != ContractParts.TemplateOnly)
				return false;

			if (this.contractsListMode != ContractsListMode.TokenCreationTemplates)
				return true;

			return Template.ForMachinesNamespace == TokenTemplateService.GetNamespace(TokenAction.Create) &&
				Template.ForMachinesLocalName == TokenTemplateService.GetLocalName(TokenAction.Create);
		}

		#endregion

		/// <summary>
		/// Releases the resources owned by the view model.
		/// </summary>
		/// <remarks>
		/// Not called from <see cref="OnDisposeAsync"/>, since a load can still be running when the page closes.
		/// </remarks>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Releases the resources owned by the view model.
		/// </summary>
		/// <param name="Disposing">If managed resources should be released.</param>
		protected virtual void Dispose(bool Disposing)
		{
			if (this.disposed)
				return;

			if (Disposing)
			{
				Interlocked.Exchange(ref this.reloadCancellation, null)?.Dispose();
				Interlocked.Exchange(ref this.petitionReloadCancellation, null)?.Dispose();
				this.loadLock.Dispose();
			}

			this.disposed = true;
		}

		/// <summary>
		/// Container class representing a selectable category tag.
		/// </summary>
		public partial class SelectableTag : ObservableObject
		{
			/// <summary>
			/// Category name.
			/// </summary>
			[ObservableProperty]
			private string category;
			/// <summary>
			/// True if the tag is currently selected.
			/// </summary>
			[ObservableProperty]
			private bool isSelected;

			/// <summary>
			/// Creates a new <see cref="SelectableTag"/>.
			/// </summary>
			/// <param name="Category">Category name.</param>
			/// <param name="IsSelected">Initial selection state.</param>
			public SelectableTag(string Category, bool IsSelected)
			{
				this.category = Category;
				this.isSelected = IsSelected;
			}

			/// <summary>
			/// Toggles the selection state of the tag.
			/// </summary>
			public void ToggleSelection() => this.IsSelected = !this.IsSelected;
		}
	}
}
