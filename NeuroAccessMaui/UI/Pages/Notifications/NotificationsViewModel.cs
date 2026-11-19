using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Notification;

namespace NeuroAccessMaui.UI.Pages.Notifications
{
	/// <summary>
	/// View model for the notification list: the requests that wait for the user's answer first, under Needs you, then what
	/// came today, then what came earlier. Home's Needs you reads the same records, so answering a request in one place
	/// clears it in the other.
	/// </summary>
	public partial class NotificationsViewModel : BaseViewModel
	{
		/// <summary>
		/// How many notifications that only inform are shown at first, and how many more each "Show more" adds.
		/// </summary>
		private const int pageSize = 50;

		private readonly INotificationServiceV2 notificationService;
		private readonly List<NotificationRow> loadedNeedsYou = [];
		private readonly List<NotificationRow> loadedToday = [];
		private readonly List<NotificationRow> loadedEarlier = [];
		private int shownNotices = pageSize;
		private int loadVersion;
		private bool suppressReload;

		/// <summary>
		/// Creates the view model for the notification list.
		/// </summary>
		/// <param name="NotificationService">The notification service, which holds the records.</param>
		public NotificationsViewModel(INotificationServiceV2 NotificationService)
		{
			this.notificationService = NotificationService;
		}

		/// <summary>
		/// The requests that wait for the user's answer, newest first.
		/// </summary>
		public ObservableCollection<NotificationRow> NeedsYou { get; } = [];

		/// <summary>
		/// What came today and needs no answer, newest first.
		/// </summary>
		public ObservableCollection<NotificationRow> Today { get; } = [];

		/// <summary>
		/// What came before today and needs no answer, newest first.
		/// </summary>
		public ObservableCollection<NotificationRow> Earlier { get; } = [];

		/// <summary>
		/// If the notifications are being read for the first time.
		/// </summary>
		[ObservableProperty]
		private bool isLoading = true;

		/// <summary>
		/// If the notifications could not be read.
		/// </summary>
		[ObservableProperty]
		private bool loadFailed;

		/// <summary>
		/// If the search field shows.
		/// </summary>
		[ObservableProperty]
		private bool isSearching;

		/// <summary>
		/// The text searched for in the titles and texts of the notifications.
		/// </summary>
		[ObservableProperty]
		private string searchText = string.Empty;

		/// <summary>
		/// The number of requests that wait for the user, as shown next to Needs you, or null when none waits.
		/// </summary>
		[ObservableProperty]
		private string? needsYouCount;

		/// <summary>
		/// If Needs you shows. It is hidden while nothing waits for the user.
		/// </summary>
		[ObservableProperty]
		private bool hasNeedsYou;

		/// <summary>
		/// If Today shows. It is hidden while nothing came today.
		/// </summary>
		[ObservableProperty]
		private bool hasToday;

		/// <summary>
		/// If Earlier shows. It is hidden while nothing came before today.
		/// </summary>
		[ObservableProperty]
		private bool hasEarlier;

		/// <summary>
		/// If more notifications than are shown match, so "Show more" shows.
		/// </summary>
		[ObservableProperty]
		private bool hasMore;

		/// <summary>
		/// If there are no notifications at all, so the page says so.
		/// </summary>
		[ObservableProperty]
		private bool isEmpty;

		/// <summary>
		/// If there are notifications, but none matches the search.
		/// </summary>
		[ObservableProperty]
		private bool hasNoMatch;

		/// <summary>
		/// If there are notifications that need no answer, which "Clear" removes.
		/// </summary>
		[ObservableProperty]
		private bool canClear;

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			this.notificationService.OnNotificationAdded += this.NotificationService_OnNotificationAdded;
			await this.LoadAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			this.notificationService.OnNotificationAdded -= this.NotificationService_OnNotificationAdded;

			await base.OnDisappearingAsync();
		}

		/// <summary>
		/// Opens what a notification is about. A request stays under Needs you until it is answered; anything else is done
		/// with once it is opened.
		/// </summary>
		/// <param name="Row">The notification.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenAsync(NotificationRow? Row)
		{
			if (Row is null)
				return;

			try
			{
				await this.notificationService.OpenAsync(Row.Id, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Shows or hides the search field. Hiding it clears the search.
		/// </summary>
		[RelayCommand]
		private void ToggleSearch()
		{
			this.IsSearching = !this.IsSearching;

			if (!this.IsSearching)
				this.SearchText = string.Empty;
		}

		/// <summary>
		/// Shows more of the notifications that need no answer.
		/// </summary>
		[RelayCommand]
		private void ShowMore()
		{
			this.shownNotices += pageSize;
			this.Show();
		}

		/// <summary>
		/// Reads the notifications again, after they could not be read.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private Task RetryAsync()
		{
			MainThread.BeginInvokeOnMainThread(() => this.IsLoading = true);
			return this.LoadAsync();
		}

		/// <summary>
		/// Removes the notifications that need no answer, once the user agrees. Requests that wait for an answer stay, since
		/// they leave when they are answered.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ClearAsync()
		{
			try
			{
				bool Confirmed = await ServiceRef.UiService.DisplayAlert(
					ServiceRef.Localizer[nameof(AppResources.NotificationsClear)],
					ServiceRef.Localizer[nameof(AppResources.NotificationsClearConfirm)],
					ServiceRef.Localizer[nameof(AppResources.NotificationsClear)],
					ServiceRef.Localizer[nameof(AppResources.Cancel)]);

				if (!Confirmed)
					return;

				List<string> Ids = [.. this.loadedToday.Select(Row => Row.Id), .. this.loadedEarlier.Select(Row => Row.Id)];

				this.suppressReload = true;
				try
				{
					await this.notificationService.DeleteAsync(Ids, CancellationToken.None);
				}
				finally
				{
					this.suppressReload = false;
				}

				await this.LoadAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Shows the notifications that match the new search.
		/// </summary>
		/// <param name="Value">The text searched for.</param>
		partial void OnSearchTextChanged(string Value)
		{
			this.shownNotices = pageSize;
			this.Show();
		}

		/// <summary>
		/// Reads all notifications and sorts them into Needs you, Today and Earlier. A newer read wins over an older one that
		/// ends later.
		/// </summary>
		private async Task LoadAsync()
		{
			int Version = Interlocked.Increment(ref this.loadVersion);

			try
			{
				IReadOnlyList<NotificationRecord> Records = await this.notificationService.GetAsync(new NotificationQuery(), CancellationToken.None);
				List<NotificationRow> NeedsYou = [];
				List<NotificationRow> Today = [];
				List<NotificationRow> Earlier = [];
				DateTime TodayLocal = DateTime.Today;

				// The records come newest first.
				foreach (NotificationRecord Record in Records)
				{
					NotificationRequest? Request = NotificationRequests.Describe(Record.Action, Record.Channel, Record.EntityId,
						Record.CorrelationId, Record.ExtrasJson);
					NotificationRequestKind Kind = Request?.Kind ?? NotificationRequestKind.None;
					DateTime CreatedLocal = DateTime.SpecifyKind(Record.TimestampCreated, DateTimeKind.Utc).ToLocalTime();
					NotificationRow Row = NotificationRow.From(Record, Request);

					switch (NotificationRequests.SectionOf(Kind, Record.State, CreatedLocal, TodayLocal))
					{
						case NotificationSection.NeedsYou:
							NeedsYou.Add(Row);
							break;

						case NotificationSection.Today:
							Today.Add(Row);
							break;

						default:
							Earlier.Add(Row);
							break;
					}
				}

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Version != Volatile.Read(ref this.loadVersion))
						return;

					Replace(this.loadedNeedsYou, NeedsYou);
					Replace(this.loadedToday, Today);
					Replace(this.loadedEarlier, Earlier);

					this.LoadFailed = false;
					this.IsLoading = false;
					this.Show();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Version != Volatile.Read(ref this.loadVersion))
						return;

					this.LoadFailed = true;
					this.IsLoading = false;
					this.Show();
				});
			}
		}

		/// <summary>
		/// Shows the read notifications that match the search: every request under Needs you, and the others up to the number
		/// shown so far, today's first. Runs on the main thread.
		/// </summary>
		private void Show()
		{
			string Text = this.SearchText.Trim();
			bool IsFiltered = Text.Length > 0;

			List<NotificationRow> NeedsYou = [.. this.loadedNeedsYou.Where(Row => !IsFiltered || Row.Matches(Text))];
			List<NotificationRow> Today = [.. this.loadedToday.Where(Row => !IsFiltered || Row.Matches(Text))];
			List<NotificationRow> Earlier = [.. this.loadedEarlier.Where(Row => !IsFiltered || Row.Matches(Text))];

			int TodayShown = Math.Min(Today.Count, this.shownNotices);
			int EarlierShown = Math.Min(Earlier.Count, this.shownNotices - TodayShown);

			ShowRows(this.NeedsYou, NeedsYou, NeedsYou.Count);
			ShowRows(this.Today, Today, TodayShown);
			ShowRows(this.Earlier, Earlier, EarlierShown);

			bool HasAny = this.loadedNeedsYou.Count + this.loadedToday.Count + this.loadedEarlier.Count > 0;

			this.HasNeedsYou = NeedsYou.Count > 0;
			this.HasToday = TodayShown > 0;
			this.HasEarlier = EarlierShown > 0;
			this.HasMore = TodayShown + EarlierShown < Today.Count + Earlier.Count;
			this.NeedsYouCount = this.loadedNeedsYou.Count > 0 ? this.loadedNeedsYou.Count.ToString(CultureInfo.CurrentCulture) : null;
			this.IsEmpty = !this.IsLoading && !this.LoadFailed && !HasAny;
			this.HasNoMatch = IsFiltered && HasAny && NeedsYou.Count + Today.Count + Earlier.Count == 0;
			this.CanClear = !IsFiltered && this.loadedToday.Count + this.loadedEarlier.Count > 0;
		}

		/// <summary>
		/// Reloads the list when a notification is added, changed or removed while the page shows.
		/// </summary>
		/// <param name="Sender">The notification service.</param>
		/// <param name="Args">The notification.</param>
		private Task NotificationService_OnNotificationAdded(object? Sender, NotificationRecordEventArgs Args)
		{
			if (this.suppressReload)
				return Task.CompletedTask;

			return this.LoadAsync();
		}

		/// <summary>
		/// Replaces the contents of a list.
		/// </summary>
		/// <param name="Target">The list.</param>
		/// <param name="Items">The new contents.</param>
		private static void Replace(List<NotificationRow> Target, List<NotificationRow> Items)
		{
			Target.Clear();
			Target.AddRange(Items);
		}

		/// <summary>
		/// Shows the first rows of a list in a section.
		/// </summary>
		/// <param name="Section">The section's rows.</param>
		/// <param name="Items">The rows that match.</param>
		/// <param name="Count">How many of them to show.</param>
		private static void ShowRows(ObservableCollection<NotificationRow> Section, List<NotificationRow> Items, int Count)
		{
			Section.Clear();

			for (int i = 0; i < Count; i++)
				Section.Add(Items[i]);
		}
	}
}
