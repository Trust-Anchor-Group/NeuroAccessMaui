using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Contacts.VCard;
using NeuroAccessMaui.Services.Profiles;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.UI.Pages.Contacts.Export
{
	/// <summary>
	/// View model of the page that exports contacts to a contact file. The user chooses the contacts, and whether photos and
	/// notes go with them, and shares one .vcf file.
	/// </summary>
	/// <param name="Args">Navigation arguments, with the contacts to choose to start with, if any.</param>
	public partial class ExportContactsViewModel(ExportContactsNavigationArgs? Args) : BaseViewModel
	{
		private readonly ExportContactsNavigationArgs? args = Args;

		/// <summary>
		/// The contacts.
		/// </summary>
		public ObservableCollection<ExportContactItem> Items { get; } = [];

		/// <summary>
		/// If the contacts are being loaded.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasContacts))]
		[NotifyPropertyChangedFor(nameof(IsEmpty))]
		private bool isLoading = true;

		/// <summary>
		/// If the file is being made and shared.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ShareCommand))]
		private bool isSharing;

		/// <summary>
		/// If photos go with the contacts.
		/// </summary>
		[ObservableProperty]
		private bool includePhotos = true;

		/// <summary>
		/// If the user's notes go with the contacts.
		/// </summary>
		[ObservableProperty]
		private bool includeNotes;

		/// <summary>
		/// Whether personal labels should be shared.
		/// </summary>
		[ObservableProperty]
		private bool includeLabels;

		/// <summary>
		/// Whether the legal ID reference should be shared.
		/// </summary>
		[ObservableProperty]
		private bool includeLegalId;

		/// <summary>
		/// The number of contacts chosen.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ShareCommand))]
		private int selectedCount;

		/// <summary>
		/// The text of the share button, with the number of chosen contacts.
		/// </summary>
		[ObservableProperty]
		private string shareText = string.Empty;

		/// <summary>
		/// The text of the button that chooses all contacts, or none when all are chosen.
		/// </summary>
		[ObservableProperty]
		private string selectAllText = string.Empty;

		/// <summary>
		/// If there are contacts to export.
		/// </summary>
		public bool HasContacts => !this.IsLoading && this.Items.Count > 0;

		/// <summary>
		/// If the user has no contacts.
		/// </summary>
		public bool IsEmpty => !this.IsLoading && this.Items.Count == 0;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			try
			{
				IReadOnlyList<Contact> Contacts = await ContactStore.GetAllAsync();
				HashSet<string>? Chosen = this.args?.ObjectIds is null ? null : new(this.args.ObjectIds, StringComparer.Ordinal);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.Items.Clear();

					foreach (Contact Contact in Contacts)
					{
						ExportContactItem Item = new(Contact, this.UpdateSelection);

						if (Chosen is not null)
							Item.IsSelected = Chosen.Contains(Contact.ObjectId ?? string.Empty);

						this.Items.Add(Item);
					}

					this.IsLoading = false;
					this.UpdateSelection();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() => this.IsLoading = false);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertContactLoadFailedTitle)]);
			}
		}

		/// <summary>
		/// Counts the chosen contacts, and updates the buttons.
		/// </summary>
		private void UpdateSelection()
		{
			int Count = this.Items.Count(Item => Item.IsSelected);

			this.SelectedCount = Count;
			this.ShareText = Count == 1 ?
				ServiceRef.Localizer[nameof(AppResources.ContactExportShareOne)] :
				ServiceRef.Localizer[nameof(AppResources.ContactExportShareMany), Count];
			this.SelectAllText = Count == this.Items.Count && Count > 0 ?
				ServiceRef.Localizer[nameof(AppResources.ContactExportSelectNone)] :
				ServiceRef.Localizer[nameof(AppResources.ContactExportSelectAll)];

			this.OnPropertyChanged(nameof(this.HasContacts));
			this.OnPropertyChanged(nameof(this.IsEmpty));
		}

		/// <summary>
		/// Chooses all contacts, or none when all are chosen.
		/// </summary>
		[RelayCommand]
		private void SelectAll()
		{
			bool Select = this.SelectedCount < this.Items.Count;

			foreach (ExportContactItem Item in this.Items)
				Item.IsSelected = Select;
		}

		private bool CanShare()
		{
			return this.SelectedCount > 0 && !this.IsSharing;
		}

		/// <summary>
		/// Writes the chosen contacts to one contact file, and shares it.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanShare))]
		private async Task ShareAsync()
		{
			this.IsSharing = true;

			try
			{
				List<Contact> Chosen = [.. this.Items.Where(Item => Item.IsSelected).Select(Item => Item.Contact)];
				if (Chosen.Count == 0)
					return;

				string Folder = Path.Combine(FileSystem.CacheDirectory, "ContactExports");
				Directory.CreateDirectory(Folder);
				foreach (string OldFile in Directory.EnumerateFiles(Folder, "*.vcf"))
				{
					if (File.GetLastWriteTimeUtc(OldFile) < DateTime.UtcNow.AddDays(-1))
						File.Delete(OldFile);
				}

				string FilePath = Path.Combine(Folder, $"contacts-{Guid.NewGuid():N}.vcf");
				try
				{
					await this.WriteFileAsync(Chosen, FilePath);
					ContactStore.CheckOwner(Chosen[0].OwnerBareJid);
				}
				catch
				{
					File.Delete(FilePath);
					throw;
				}

				await Share.Default.RequestAsync(new ShareFileRequest()
				{
					Title = ServiceRef.Localizer[nameof(AppResources.ContactExportTitle)],
					File = new ShareFile(FilePath, "text/vcard")
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertContactExportFailedTitle)]);
			}
			finally
			{
				this.IsSharing = false;
			}
		}

		private async Task WriteFileAsync(List<Contact> Chosen, string FilePath)
		{
			bool Photos = this.IncludePhotos;
			bool Notes = this.IncludeNotes;
			bool Labels = this.IncludeLabels;
			bool LegalId = this.IncludeLegalId;
			int Length = 0;
			await using StreamWriter Writer = new(FilePath, false, new UTF8Encoding(false));
			foreach (Contact Contact in Chosen)
			{
				ContactStore.CheckOwner(Contact.OwnerBareJid);
				VCard Card = Contact.GetCard();
				if (Photos && Card.Photo is null && Contact.CanChat &&
					await PhotoCache.GetPathAsync(Contact.ChatAddress) is string Path && File.Exists(Path))
				{
					byte[] Bytes = await File.ReadAllBytesAsync(Path);
					if (Bytes is [0xff, 0xd8, ..])
						Card.SetPhoto(Bytes, "image/jpeg");
					else if (Bytes is [0x89, 0x50, 0x4e, 0x47, ..])
						Card.SetPhoto(Bytes, "image/png");
				}

				string Text = ContactCardRules.Export(Card, Photos, Notes, Labels, LegalId);
				Length += Text.Length;
				if (Length > ContactStore.MaxImportLength)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ContactExportTooLarge)]);

				await Writer.WriteAsync(Text);
			}
		}
	}
}
