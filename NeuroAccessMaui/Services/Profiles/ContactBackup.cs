using System.Text;
using System.Xml;
using System.Xml.Linq;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Contacts.VCard;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Runtime.Settings;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.Services.Profiles
{
	/// <summary>
	/// The opt-in backup of the user's contacts, kept as one contact file in the account's private storage on the server
	/// (XEP-0049). Photos are left out. It is off until the user turns it on, and then follows every change to the contacts.
	/// A restore imports the file like any contact file, so restored contacts are never marked as verified.
	/// </summary>
	public static class ContactBackup
	{
		private const string enabled = "CONTACTS.BACKUP_ENABLED.";
		private const string last = "CONTACTS.BACKUP_LAST.";
		private const string revision = "CONTACTS.BACKUP_REVISION.";
		private const string offered = "CONTACTS.RESTORE_OFFERED.";
		private static readonly TimeSpan backupDelay = TimeSpan.FromSeconds(30);
		private static readonly SemaphoreSlim backupLock = new(1, 1);
		private static CancellationTokenSource? pendingBackup;
		private static int started;

		/// <summary>
		/// Raised when a backup has been made, restored or deleted, or the switch has changed.
		/// </summary>
		public static event EventHandler? Changed;

		/// <summary>
		/// Starts following changes to the contacts and new connections. Calling it again does nothing.
		/// </summary>
		public static void Start()
		{
			if (Interlocked.Exchange(ref started, 1) == 1)
				return;

			ContactStore.Changed += ContactStore_Changed;
			AccountConnection.Connected += AccountConnection_Connected;
		}

		internal static async Task MigrateSettingsAsync(string Account)
		{
			if (await RuntimeSettings.GetAsync("CONTACTS.BACKUP_ENABLED", false))
				await RuntimeSettings.SetAsync(enabled + Account, true);

			DateTime Last = await RuntimeSettings.GetAsync("CONTACTS.BACKUP_LAST", DateTime.MinValue);
			if (Last != DateTime.MinValue)
				await RuntimeSettings.SetAsync(last + Account, Last);
		}

		/// <summary>Whether this account has opted in on this device.</summary>
		/// <returns>The local switch setting.</returns>
		public static Task<bool> IsEnabledAsync()
		{
			return RuntimeSettings.GetAsync(enabled + ContactStore.Owner, false);
		}

		/// <summary>When this device last verified an upload for this account.</summary>
		/// <returns>UTC upload time or the minimum date.</returns>
		public static Task<DateTime> GetLastBackupAsync()
		{
			return RuntimeSettings.GetAsync(last + ContactStore.Owner, DateTime.MinValue);
		}

		/// <summary>Starts a protected backup or stops pending uploads without deleting server data.</summary>
		/// <param name="Enabled">Whether to back up changes.</param>
		/// <returns>A task that completes after saving the choice.</returns>
		public static async Task SetEnabledAsync(bool Enabled)
		{
			string Account = ContactStore.Owner;
			ContactStore.CheckOwner(Account);
			CancelPending();
			await RuntimeSettings.SetAsync(enabled + Account, Enabled);
			if (Enabled)
				await UploadAsync(Account);
			else
				RaiseChanged();
		}

		/// <summary>Backs up this account, checking the previous revision before writing.</summary>
		/// <returns>The number of contacts protected.</returns>
		public static Task<int> BackupAsync()
		{
			return UploadAsync(ContactStore.Owner);
		}

		internal static async Task<bool> NeedsReviewAsync(ContactBackupInfo Info)
		{
			return Info.Exists && Info.Revision != await RuntimeSettings.GetAsync(revision + ContactStore.Owner, string.Empty);
		}

		private static async Task<int> UploadAsync(string Account)
		{
			await backupLock.WaitAsync();
			try
			{
				ContactStore.CheckOwner(Account);
				if (!await RuntimeSettings.GetAsync(enabled + Account, false) || !await ContactStore.IsReadyAsync(Account))
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ContactBackupUnavailable)]);

				IReadOnlyList<Contact> Contacts = await ContactStore.GetSnapshotAsync();
				if (Contacts.Count == 0)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ContactBackupEmpty)]);

				DateTime Now = DateTime.UtcNow;
				XElement Element = MakeSnapshot(Account, Contacts, Now);
				string Next = (string?)Element.Attribute("revision") ?? throw new InvalidDataException();
				ContactBackupInfo Remote = await ReadAsync(Account);
				string Known = await RuntimeSettings.GetAsync(revision + Account, string.Empty);
				if (Next != Remote.Revision)
				{
					if (Known != Remote.Revision)
						throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ContactBackupReview)]);

					// Keep the last readable copy until the replacement has been read back. Version one
					// already occupies a different slot and is never overwritten by the new writer.
					if (Remote.PreviousCopy is not null)
					{
						await RequestAsync(Account, true, Remote.PreviousCopy);
						if ((await ReadSlotAsync(Account, ContactBackupInfo.Current)).Revision != Known)
							throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ContactBackupReview)]);
					}

					if (!await RuntimeSettings.GetAsync(enabled + Account, false))
						return 0;

					await RequestAsync(Account, true, Element);
					if ((await ReadAsync(Account)).Revision != Next)
						throw new InvalidDataException(ServiceRef.Localizer[nameof(AppResources.ContactBackupUnavailable)]);
				}

				await RuntimeSettings.SetAsync(revision + Account, Next);
				await RuntimeSettings.SetAsync(last + Account, Next == Remote.Revision ? Remote.Updated : Now);
				RaiseChanged();
				return Contacts.Count;
			}
			finally
			{
				backupLock.Release();
			}
		}

		private static XElement MakeSnapshot(string Account, IReadOnlyList<Contact> Contacts, DateTime Now)
		{
			StringBuilder Text = new();
			StringBuilder Flags = new();
			HashSet<string> Uids = [];
			foreach (Contact Contact in Contacts)
			{
				if (Contact.OwnerBareJid != Account)
					throw new InvalidOperationException();

				VCard Card = Contact.GetCard();
				if (string.IsNullOrWhiteSpace(Card.Uid) || !Uids.Add(Card.Uid))
					throw new InvalidDataException(ServiceRef.Localizer[nameof(AppResources.ContactBackupInvalid)]);

				Text.Append(ContactCardRules.Export(Card, false, true, true, true));
				if (Text.Length > ContactStore.MaxImportLength)
					throw new InvalidDataException(ServiceRef.Localizer[nameof(AppResources.ContactImportTooLarge)]);

				Flags.Append((char)('0' + (Contact.IsBlocked ? 1 : 0) + (Contact.StoppedSharing ? 2 : 0) +
					(Contact.AutomaticName ? 4 : 0)));
			}

			return ContactBackupInfo.Create(Account, Text.ToString(), Flags.ToString(), Now);
		}

		private static Task<XmlElement?> RequestAsync(string Account, bool Set, XElement Element)
		{
			XElement Query = new(XName.Get("query", ContactBackupInfo.Storage), Element);
			return AccountConnection.RequestOwnAccountAsync(Account, Set, Query.ToString(SaveOptions.DisableFormatting));
		}

		/// <summary>Reads the current format first and falls back to the original photo-free file.</summary>
		/// <returns>The server copy, if present.</returns>
		public static Task<ContactBackupInfo> GetInfoAsync()
		{
			return ReadAsync(ContactStore.Owner, true);
		}

		private static async Task<ContactBackupInfo> ReadAsync(string Account, bool AllowPrevious = false)
		{
			try
			{
				ContactBackupInfo Info = await ReadSlotAsync(Account, ContactBackupInfo.Current);
				if (Info.Exists)
					return Info;

				ContactBackupInfo Previous = await ReadSlotAsync(Account, ContactBackupInfo.Previous);
				return Previous.Exists ? Previous : await ReadSlotAsync(Account, ContactBackupInfo.Legacy);
			}
			catch (InvalidDataException Ex)
			{
				if (AllowPrevious)
				{
					ContactBackupInfo Previous = await ReadSlotAsync(Account, ContactBackupInfo.Previous);
					if (Previous.Exists)
						return Previous;

					ContactBackupInfo Legacy = await ReadSlotAsync(Account, ContactBackupInfo.Legacy);
					if (Legacy.Exists)
						return Legacy with { IsPrevious = true };
				}

				throw new InvalidDataException(ServiceRef.Localizer[nameof(AppResources.ContactBackupInvalid)], Ex);
			}
		}

		private static async Task<ContactBackupInfo> ReadSlotAsync(string Account, string Namespace)
		{
			try
			{
				XmlElement? Answer = await RequestAsync(Account, false, new XElement(XName.Get("contacts", Namespace)));
				ContactStore.CheckOwner(Account);
				return ContactBackupInfo.Read(Answer, Account, Namespace);
			}
			catch (ItemNotFoundException)
			{
				return ContactBackupInfo.None;
			}
		}

		/// <summary>Restores a complete validated copy, retaining local details and privacy restrictions.</summary>
		/// <returns>The number of contacts inserted or updated.</returns>
		public static async Task<int> RestoreAsync()
		{
			string Account = ContactStore.Owner;
			await backupLock.WaitAsync();
			try
			{
				ContactBackupInfo Info = await ReadAsync(Account, true);
				if (!Info.Exists)
					return 0;

				ContactImportPreview Preview = await ContactStore.PreviewImportAsync(Info.Text);
				ContactStore.CheckOwner(Account);
				if (Preview.SkippedCount != 0 || Preview.Items.Count != Info.Count)
					throw new InvalidDataException(ServiceRef.Localizer[nameof(AppResources.ContactBackupInvalid)]);

				int Count = await ContactStore.ImportAsync(Preview.Items, Info);
				if (!Info.IsPrevious)
					await RuntimeSettings.SetAsync(revision + Account, Info.Revision);
				await RuntimeSettings.SetAsync(offered + Account, Info.Revision);
				await ContactStore.SyncAsync();
				Schedule(backupDelay);
				RaiseChanged();
				return Count;
			}
			finally
			{
				backupLock.Release();
			}
		}

		/// <summary>Deletes both backup formats and disables automatic writes.</summary>
		/// <returns>A task that completes once the copy is gone.</returns>
		public static async Task DeleteAsync()
		{
			string Account = ContactStore.Owner;
			await backupLock.WaitAsync();
			try
			{
				CancelPending();
				await RuntimeSettings.SetAsync(enabled + Account, false);
				foreach (string Namespace in new[] { ContactBackupInfo.Previous, ContactBackupInfo.Legacy, ContactBackupInfo.Current })
					await RequestAsync(Account, true, new XElement(XName.Get("contacts", Namespace)));

				await RuntimeSettings.SetAsync(last + Account, DateTime.MinValue);
				await RuntimeSettings.SetAsync(revision + Account, string.Empty);
				await RuntimeSettings.SetAsync(offered + Account, string.Empty);
			}
			finally
			{
				backupLock.Release();
				RaiseChanged();
			}
		}

		/// <summary>Looks for a server revision this installation has neither written nor reviewed.</summary>
		/// <returns>The revision to offer, or null.</returns>
		internal static async Task<string?> RestoreOfferAsync()
		{
			string Account = ContactStore.Owner;
			if (!ContactStore.IsConnectedAs(Account))
				return null;

			ContactBackupInfo Info = await ReadAsync(Account, true);
			if (Info.Count == 0 || !await NeedsReviewAsync(Info) ||
				Info.Revision == await RuntimeSettings.GetAsync(offered + Account, string.Empty))
				return null;

			return Info.Revision;
		}

		internal static Task MarkRestoreOfferedAsync(string Account, string Revision)
		{
			return RuntimeSettings.SetAsync(offered + Account, Revision);
		}

		internal static void CancelPending()
		{
			Interlocked.Exchange(ref pendingBackup, null)?.Cancel();
		}

		private static void ContactStore_Changed(object? Sender, EventArgs e)
		{
			Schedule(backupDelay);
		}

		private static void AccountConnection_Connected(object? Sender, EventArgs e)
		{
			Schedule(TimeSpan.Zero);
		}

		private static void Schedule(TimeSpan Delay)
		{
			CancellationTokenSource Pending = new();
			Interlocked.Exchange(ref pendingBackup, Pending)?.Cancel();
			_ = BackupAfterAsync(ContactStore.Owner, Delay, Pending.Token);
		}

		/// <summary>
		/// Compare the complete snapshot on reconnect. An edit during an upload schedules another pass
		/// and cannot be lost when the earlier request finishes.
		/// </summary>
		/// <param name="Account">Owner at the time the change was made.</param>
		/// <param name="Delay">Time for further edits to arrive.</param>
		/// <param name="Token">Cancelled by a later edit or disconnect.</param>
		/// <returns>A task that completes when the scheduled check finishes.</returns>
		private static async Task BackupAfterAsync(string Account, TimeSpan Delay, CancellationToken Token)
		{
			try
			{
				await Task.Delay(Delay, Token);
				if (!ContactStore.IsConnectedAs(Account) || !await RuntimeSettings.GetAsync(enabled + Account, false))
					return;

				Token.ThrowIfCancellationRequested();
				try
				{
					await UploadAsync(Account);
				}
				catch (Exception Ex) when (Ex is TimeoutException or IOException)
				{
					await Task.Delay(backupDelay, Token);
					await UploadAsync(Account);
				}
			}
			catch (OperationCanceledException) when (Token.IsCancellationRequested)
			{
				// A later change or reconnect checks the latest snapshot.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				RaiseChanged();
			}
		}

		private static void RaiseChanged()
		{
			try
			{
				Changed?.Invoke(null, EventArgs.Empty);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
