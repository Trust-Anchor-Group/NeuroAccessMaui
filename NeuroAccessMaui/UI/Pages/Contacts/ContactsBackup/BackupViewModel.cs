using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Profiles;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using Waher.Networking.XMPP;

namespace NeuroAccessMaui.UI.Pages.Contacts.ContactsBackup
{
	/// <summary>
	/// The view model of the page where the user turns the contacts backup on or off, backs up now, restores the backup, or
	/// deletes it.
	/// </summary>
	public partial class BackupViewModel : BaseViewModel
	{
		private bool showing;
		private bool initialized;
		private int refreshVersion;

		#region Properties

		/// <summary>
		/// If the backup is on.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(BackupNowCommand))]
		private bool isEnabled;

		/// <summary>
		/// When the contacts were last backed up, as a sentence.
		/// </summary>
		[ObservableProperty]
		private string lastBackupText = string.Empty;

		/// <summary>
		/// If the backup is being read, made, restored or deleted.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(BackupNowCommand))]
		[NotifyCanExecuteChangedFor(nameof(RestoreCommand))]
		[NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
		private bool isWorking;

		/// <summary>
		/// If there is a backup in the account's private storage.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(RestoreCommand))]
		[NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
		private bool hasBackup;

		/// <summary>
		/// What the backup holds, or that there is none, or that it can't be checked now.
		/// </summary>
		[ObservableProperty]
		private string backupText = string.Empty;

		/// <summary>
		/// If the app is connected, so the backup can be made, read and deleted.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(BackupNowCommand))]
		[NotifyCanExecuteChangedFor(nameof(RestoreCommand))]
		[NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
		private bool isOnline;

		#endregion

		#region Life cycle

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (this.initialized)
				return;

			this.initialized = true;
			ContactBackup.Changed += this.ContactBackup_Changed;
			ServiceRef.XmppService.ConnectionStateChanged += this.ConnectionChangedAsync;
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();
			await this.RefreshAsync();
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			if (this.initialized)
			{
				this.initialized = false;
				ContactBackup.Changed -= this.ContactBackup_Changed;
				ServiceRef.XmppService.ConnectionStateChanged -= this.ConnectionChangedAsync;
			}

			return base.OnDisposeAsync();
		}

		private Task ConnectionChangedAsync(object? Sender, XmppState State)
		{
			if (State is XmppState.Connected or XmppState.Offline or XmppState.Error)
				MainThread.BeginInvokeOnMainThread(() => _ = this.RefreshAsync());

			return Task.CompletedTask;
		}

		private void ContactBackup_Changed(object? Sender, EventArgs e)
		{
			_ = this.RefreshAsync();
		}

		#endregion

		#region Showing

		/// <summary>
		/// Reads the switch, when the contacts were last backed up, and what the backup holds.
		/// </summary>
		private async Task RefreshAsync()
		{
			try
			{
				int Version = Interlocked.Increment(ref this.refreshVersion);
				bool Enabled = await ContactBackup.IsEnabledAsync();
				DateTime Last = await ContactBackup.GetLastBackupAsync();
				bool Online = AccountConnection.IsConnected;
				ContactBackupInfo? Info = null;
				bool Review = false;
				string Problem = nameof(AppResources.ContactBackupUnavailable);

				if (Online)
				{
					try
					{
						Info = await ContactBackup.GetInfoAsync();
						Review = await ContactBackup.NeedsReviewAsync(Info);
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
						if (Ex is InvalidDataException)
							Problem = nameof(AppResources.ContactBackupInvalid);
					}
				}

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version != this.refreshVersion)
						return;

					this.showing = true;

					try
					{
						this.IsEnabled = Enabled;
					}
					finally
					{
						this.showing = false;
					}

					this.IsOnline = Online;
					this.LastBackupText = Last == DateTime.MinValue ?
						ServiceRef.Localizer[nameof(AppResources.ContactBackupNever)] :
						ServiceRef.Localizer[nameof(AppResources.ContactBackupLast), ChatMessageItem.FormatMoment(Last)];

					this.HasBackup = Info?.Exists ?? false;

					if (Info is null)
						this.BackupText = ServiceRef.Localizer[Online ? Problem : nameof(AppResources.GroupsOffline)];
					else if (!Info.Exists)
						this.BackupText = ServiceRef.Localizer[nameof(AppResources.ContactBackupNone)];
					else if (Info.Count == 1)
						this.BackupText = ServiceRef.Localizer[nameof(AppResources.ContactBackupFoundOne), MomentOf(Info.Updated)];
					else
						this.BackupText = ServiceRef.Localizer[nameof(AppResources.ContactBackupFoundMany), Info.Count, MomentOf(Info.Updated)];

					if (Info?.IsPrevious == true)
						this.BackupText += "\n" + ServiceRef.Localizer[nameof(AppResources.ContactBackupPrevious)];
					else if (Review)
						this.BackupText += "\n" + ServiceRef.Localizer[nameof(AppResources.ContactBackupReview)];
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private static string MomentOf(DateTime Utc)
		{
			return Utc == DateTime.MinValue ? string.Empty : ChatMessageItem.FormatMoment(Utc);
		}

		#endregion

		#region Actions

		/// <summary>
		/// Turns the backup on or off when the switch is flipped. Turning it on backs up at once.
		/// </summary>
		partial void OnIsEnabledChanged(bool value)
		{
			if (this.showing)
				return;

			_ = this.ChangeEnabledAsync(value);
		}

		private async Task ChangeEnabledAsync(bool Enabled)
		{
			this.IsWorking = true;

			try
			{
				await ContactBackup.SetEnabledAsync(Enabled);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				// The switch stays on; the backup is made when the app connects.
				if (Enabled && !AccountConnection.IsConnected)
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactBackupLater)]);
				else
					await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[Enabled ?
						nameof(AppResources.AlertContactBackupFailedTitle) : nameof(AppResources.AlertContactBackupOffFailedTitle)]);
			}
			finally
			{
				this.IsWorking = false;
			}

			await this.RefreshAsync();
		}

		private bool CanBackupNow()
		{
			return this.IsEnabled && this.IsOnline && !this.IsWorking;
		}

		/// <summary>
		/// Backs up the contacts now.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanBackupNow))]
		private async Task BackupNowAsync()
		{
			this.IsWorking = true;

			try
			{
				int Count = await ContactBackup.BackupAsync();

				await ServiceRef.ToastService.ShowTextAsync(Count == 1 ?
					ServiceRef.Localizer[nameof(AppResources.ContactBackupDoneOne)] :
					ServiceRef.Localizer[nameof(AppResources.ContactBackupDoneMany), Count]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertContactBackupFailedTitle)]);
			}
			finally
			{
				this.IsWorking = false;
			}
		}

		private bool CanUseBackup()
		{
			return this.HasBackup && this.IsOnline && !this.IsWorking;
		}

		/// <summary>
		/// Restores the contacts in the backup, after asking.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanUseBackup))]
		private async Task RestoreAsync()
		{
			if (!await ServiceRef.AlertService.AskAsync(ServiceRef.Localizer[nameof(AppResources.AlertContactRestoreTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertContactRestoreBody)],
				ServiceRef.Localizer[nameof(AppResources.AlertContactRestoreAction)]))
			{
				return;
			}

			this.IsWorking = true;

			try
			{
				int Count = await ContactBackup.RestoreAsync();

				string Message = Count switch
				{
					0 => ServiceRef.Localizer[nameof(AppResources.ContactBackupRestoredNone)],
					1 => ServiceRef.Localizer[nameof(AppResources.ContactBackupRestoredOne)],
					_ => ServiceRef.Localizer[nameof(AppResources.ContactBackupRestoredMany), Count]
				};

				await ServiceRef.ToastService.ShowTextAsync(Message);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertContactRestoreFailedTitle)]);
			}
			finally
			{
				this.IsWorking = false;
			}
		}

		/// <summary>
		/// Deletes the backup, after asking. Backing up is turned off.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanUseBackup))]
		private async Task DeleteAsync()
		{
			if (!await ServiceRef.AlertService.ConfirmAsync(ServiceRef.Localizer[nameof(AppResources.AlertContactBackupDeleteTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertContactBackupDeleteBody)],
				ServiceRef.Localizer[nameof(AppResources.AlertContactBackupDeleteAction)],
				Mark: AlertMark.Delete))
			{
				return;
			}

			this.IsWorking = true;

			try
			{
				await ContactBackup.DeleteAsync();
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactBackupDeleted)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertContactBackupDeleteFailedTitle)]);
			}
			finally
			{
				this.IsWorking = false;
			}
		}

		#endregion
	}
}
