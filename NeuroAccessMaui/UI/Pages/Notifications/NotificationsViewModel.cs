using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.UI.Alerts;

namespace NeuroAccessMaui.UI.Pages.Notifications
{
	/// <summary>
	/// View model for the notification list: the requests that wait for the user's answer first, under Needs you, then what
	/// came today, then what came earlier. Home's Needs you reads the same records, so answering a request in one place
	/// clears it in the other.
	/// </summary>
	/// <remarks>
	/// The user removes a notification with a swipe, or with its remove button while the list is edited, and removes every
	/// notice at once with Clear all at the top. A notice goes at once; a request that still waits asks first and says what
	/// happens to it (see <see cref="NotificationRequests.DismissalOf"/> and <see cref="NotificationRequests.PlaceOf"/>).
	/// What was removed last can be brought back with Undo until the user removes something else or leaves the page; only
	/// then is it removed from the phone.
	/// </remarks>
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
		/// The notifications removed last, which Undo brings back, or null. They are hidden from the list, and removed from
		/// the phone once the user removes something else or leaves the page. Only used on the main thread.
		/// </summary>
		private HashSet<string>? removing;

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
		/// If there are notifications that need no answer, which Clear all removes.
		/// </summary>
		[ObservableProperty]
		private bool canClear;

		/// <summary>
		/// If any notification shows, so the list can be edited.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsEdit))]
		private bool canEdit;

		/// <summary>
		/// If the list is edited: every row shows a button that removes it. The way to remove one notification without a
		/// swipe, for example with a screen reader.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsEdit))]
		private bool isEditing;

		/// <summary>
		/// What the banner at the top says about the notifications removed last, or null while there is nothing to undo.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasUndo))]
		private string? undoText;

		/// <summary>
		/// If Edit shows: there is something to edit, and the list is not edited yet.
		/// </summary>
		public bool ShowsEdit => this.CanEdit && !this.IsEditing;

		/// <summary>
		/// If the banner with Undo shows.
		/// </summary>
		public bool HasUndo => this.UndoText is not null;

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

			// Leaving the page is the last moment to undo, so what was removed is now removed from the phone.
			await this.FinishRemovingAsync();

			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.UndoText = null;
				this.IsEditing = false;
			});

			await base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			await this.FinishRemovingAsync();
			await base.OnDisposeAsync();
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
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertNotificationOpenFailedTitle)]);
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
		/// Shows a remove button on every row, so a notification can be removed without a swipe.
		/// </summary>
		[RelayCommand]
		private void Edit()
		{
			this.IsEditing = true;
		}

		/// <summary>
		/// Hides the remove buttons again.
		/// </summary>
		[RelayCommand]
		private void DoneEditing()
		{
			this.IsEditing = false;
		}

		/// <summary>
		/// Removes one notification from the list, after a swipe or its remove button. A notice goes at once, with Undo. A
		/// request that still waits asks first, and says that it is not answered and where it can still be answered.
		/// </summary>
		/// <param name="Row">The notification.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task RemoveAsync(NotificationRow? Row)
		{
			if (Row is null)
				return;

			try
			{
				if (Row.IsWaiting && !await ConfirmRemoveRequestAsync(Row.Kind))
					return;

				await this.StartRemovingAsync([Row.Id]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertNotificationRemoveFailedTitle)]);
			}
		}

		/// <summary>
		/// Removes every notification that needs no answer, with Undo. Requests that wait for an answer stay under Needs you,
		/// since they leave when they are answered.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ClearAllAsync()
		{
			try
			{
				List<string> Ids = [.. this.loadedToday.Concat(this.loadedEarlier)
					.Where(Row => !this.IsBeingRemoved(Row))
					.Select(Row => Row.Id)];
				await this.StartRemovingAsync(Ids);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertNotificationClearFailedTitle)]);
			}
		}

		/// <summary>
		/// Brings back the notifications removed last.
		/// </summary>
		[RelayCommand]
		private void Undo()
		{
			this.removing = null;
			this.UndoText = null;
			this.Show();
		}

		/// <summary>
		/// Asks before a request that still waits for an answer is removed from the list, and says what happens to it: it is
		/// not answered, whoever asked is not told, and where it can still be answered, if anywhere.
		/// </summary>
		/// <param name="Kind">What the request asks.</param>
		/// <returns>If the user agrees.</returns>
		private static Task<bool> ConfirmRemoveRequestAsync(NotificationRequestKind Kind)
		{
			string Where = NotificationRequests.PlaceOf(Kind) switch
			{
				NotificationRequestPlace.Contracts => ServiceRef.Localizer[nameof(AppResources.NotificationsRemoveRequestInContracts)].Value,
				NotificationRequestPlace.Contacts => ServiceRef.Localizer[nameof(AppResources.NotificationsRemoveRequestInContacts)].Value,
				NotificationRequestPlace.Things => ServiceRef.Localizer[nameof(AppResources.NotificationsRemoveRequestInThings)].Value,
				_ => ServiceRef.Localizer[nameof(AppResources.NotificationsRemoveRequestOnlyHere)].Value
			};

			string Message = ServiceRef.Localizer[nameof(AppResources.NotificationsRemoveRequestText)].Value + " " + Where;

			return ServiceRef.AlertService.ConfirmAsync(
				ServiceRef.Localizer[nameof(AppResources.NotificationsRemoveRequestTitle)],
				Message,
				ServiceRef.Localizer[nameof(AppResources.AlertNotificationRemoveRequestAction)],
				Mark: AlertMark.Delete);
		}

		/// <summary>
		/// Hides notifications from the list, and offers Undo. What was removed before is removed from the phone first, so
		/// Undo only brings back the latest. Runs on the main thread.
		/// </summary>
		/// <param name="Ids">The notifications.</param>
		private async Task StartRemovingAsync(IReadOnlyCollection<string> Ids)
		{
			if (Ids.Count == 0)
				return;

			bool Finished = await this.FinishRemovingAsync();

			this.removing = new HashSet<string>(Ids, StringComparer.Ordinal);
			this.UndoText = Ids.Count == 1
				? ServiceRef.Localizer[nameof(AppResources.NotificationsRemovedOne)].Value
				: ServiceRef.Localizer[nameof(AppResources.NotificationsRemovedMany), Ids.Count.ToString(CultureInfo.CurrentCulture)].Value;

			this.Show();

			// A read that began before the earlier removal was finished may show it again, so the list is read once more.
			if (Finished)
				await this.LoadAsync();
		}

		/// <summary>
		/// Removes the notifications removed last from the phone, once Undo can no longer bring them back: a notice is
		/// deleted, and a request is hidden, see <see cref="INotificationServiceV2.DismissAsync"/>.
		/// </summary>
		/// <returns>If anything was removed.</returns>
		private async Task<bool> FinishRemovingAsync()
		{
			HashSet<string>? Ids = await MainThread.InvokeOnMainThreadAsync(() =>
			{
				HashSet<string>? Taken = this.removing;
				this.removing = null;

				// The rows leave the loaded lists at once, so they don't show again while the phone is changed.
				if (Taken is not null)
				{
					this.loadedNeedsYou.RemoveAll(Row => Taken.Contains(Row.Id));
					this.loadedToday.RemoveAll(Row => Taken.Contains(Row.Id));
					this.loadedEarlier.RemoveAll(Row => Taken.Contains(Row.Id));
				}

				return Taken;
			});

			if (Ids is null)
				return false;

			try
			{
				this.suppressReload = true;
				try
				{
					await this.notificationService.DismissAsync(Ids, CancellationToken.None);
				}
				finally
				{
					this.suppressReload = false;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return true;
		}

		/// <summary>
		/// Gets if a row was removed last, and is hidden while Undo can bring it back.
		/// </summary>
		/// <param name="Row">The row.</param>
		/// <returns>If it is being removed.</returns>
		private bool IsBeingRemoved(NotificationRow Row)
		{
			return this.removing?.Contains(Row.Id) ?? false;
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
		/// Reads all notifications and sorts them into Needs you, Today and Earlier. An answered, declined or expired request
		/// is not listed, nor one the user removed (see <see cref="NotificationRequests.IsListed"/>). A newer read wins over an
		/// older one that ends later.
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

					if (!NotificationRequests.IsListed(Kind, Record.State, Record.DismissedAt is not null))
						continue;

					DateTime CreatedLocal = DateTime.SpecifyKind(Record.TimestampCreated, DateTimeKind.Utc).ToLocalTime();
					NotificationSection Section = NotificationRequests.SectionOf(Kind, Record.State, CreatedLocal, TodayLocal);
					NotificationRow Row = NotificationRow.From(Record, Request, NotificationRequests.AsksBeforeDismissing(Kind, Record.State),
						this.RemoveCommand);

					switch (Section)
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
		/// shown so far, today's first. Those removed last stay hidden while Undo can bring them back. Runs on the main thread.
		/// </summary>
		private void Show()
		{
			string Text = this.SearchText.Trim();
			bool IsFiltered = Text.Length > 0;

			List<NotificationRow> AllNeedsYou = [.. this.loadedNeedsYou.Where(Row => !this.IsBeingRemoved(Row))];
			List<NotificationRow> AllToday = [.. this.loadedToday.Where(Row => !this.IsBeingRemoved(Row))];
			List<NotificationRow> AllEarlier = [.. this.loadedEarlier.Where(Row => !this.IsBeingRemoved(Row))];

			List<NotificationRow> NeedsYou = [.. AllNeedsYou.Where(Row => !IsFiltered || Row.Matches(Text))];
			List<NotificationRow> Today = [.. AllToday.Where(Row => !IsFiltered || Row.Matches(Text))];
			List<NotificationRow> Earlier = [.. AllEarlier.Where(Row => !IsFiltered || Row.Matches(Text))];

			int TodayShown = Math.Min(Today.Count, this.shownNotices);
			int EarlierShown = Math.Min(Earlier.Count, this.shownNotices - TodayShown);

			ShowRows(this.NeedsYou, NeedsYou, NeedsYou.Count);
			ShowRows(this.Today, Today, TodayShown);
			ShowRows(this.Earlier, Earlier, EarlierShown);

			bool HasAny = AllNeedsYou.Count + AllToday.Count + AllEarlier.Count > 0;
			bool ShowsAny = NeedsYou.Count + TodayShown + EarlierShown > 0;

			this.HasNeedsYou = NeedsYou.Count > 0;
			this.HasToday = TodayShown > 0;
			this.HasEarlier = EarlierShown > 0;
			this.HasMore = TodayShown + EarlierShown < Today.Count + Earlier.Count;
			this.NeedsYouCount = AllNeedsYou.Count > 0 ? AllNeedsYou.Count.ToString(CultureInfo.CurrentCulture) : null;
			this.IsEmpty = !this.IsLoading && !this.LoadFailed && !HasAny;
			this.HasNoMatch = IsFiltered && HasAny && NeedsYou.Count + Today.Count + Earlier.Count == 0;
			this.CanClear = !IsFiltered && AllToday.Count + AllEarlier.Count > 0;
			this.CanEdit = ShowsAny;

			if (!ShowsAny)
				this.IsEditing = false;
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
