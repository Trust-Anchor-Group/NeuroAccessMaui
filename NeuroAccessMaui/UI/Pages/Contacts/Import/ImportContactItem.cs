using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Contacts.Import
{
	/// <summary>
	/// A card in a contact file, as a row on the import page, which the user can choose to import or not. The rows are
	/// drawn as one card.
	/// </summary>
	public sealed partial class ImportContactItem : ObservableObject, IListCardItem
	{
		private readonly Action selectionChanged;

		/// <summary>
		/// A card in a contact file, as a row on the import page.
		/// </summary>
		/// <param name="Item">The card, with what importing it does.</param>
		/// <param name="SelectionChanged">Called when the row is chosen or left out.</param>
		public ImportContactItem(ContactImportItem Item, Action SelectionChanged)
		{
			this.Item = Item;
			this.selectionChanged = SelectionChanged;
			this.Name = Item.Name;
			this.StatusText = GetStatus(Item);
			this.isSelected = this.CanSelect;
		}

		/// <summary>
		/// The card, with what importing it does.
		/// </summary>
		public ContactImportItem Item { get; }

		/// <summary>
		/// The name on the card.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// The row's stable key: the card's unique ID, or that of the contact it updates.
		/// </summary>
		public string? RowKey => !string.IsNullOrEmpty(this.Item.Card.Uid) ? this.Item.Card.Uid : this.Item.Existing?.Uid;

		/// <summary>
		/// The stable key the avatar's tint is picked from: the chat address of the contact the card updates, as on the
		/// contacts list, else the card's unique ID, else the name.
		/// </summary>
		public string ColorKey
		{
			get
			{
				if (this.Item.Existing is { } Existing && !string.IsNullOrEmpty(Existing.ChatAddress?.Value))
					return Existing.ChatAddress.Value;

				if (!string.IsNullOrEmpty(this.Item.Card.Uid))
					return this.Item.Card.Uid;

				return this.Name;
			}
		}

		/// <summary>
		/// Where the row sits among the cards, which are drawn as one card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// What importing the card does: a new contact, the changes to a contact, or nothing.
		/// </summary>
		public string StatusText { get; }

		/// <summary>
		/// If the card can be imported. A card with nothing new can't.
		/// </summary>
		public bool CanSelect => this.Item.Kind != ContactImportKind.Unchanged;

		/// <summary>
		/// If the card is to be imported.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SelectionText))]
		private bool isSelected;

		/// <summary>
		/// If the card is chosen, as a screen reader reads it after what importing it does.
		/// </summary>
		public string SelectionText => this.IsSelected ?
			ServiceRef.Localizer[nameof(AppResources.ContactImportSelected)] :
			ServiceRef.Localizer[nameof(AppResources.ContactImportNotSelected)];

		/// <summary>
		/// Chooses the card, or leaves it out.
		/// </summary>
		[RelayCommand]
		private void Toggle()
		{
			if (!this.CanSelect)
				return;

			this.IsSelected = !this.IsSelected;
		}

		partial void OnIsSelectedChanged(bool value)
		{
			this.selectionChanged();
		}

		private static string GetStatus(ContactImportItem Item)
		{
			switch (Item.Kind)
			{
				case ContactImportKind.New:
					List<string> Details = [];

					if (Item.Card.Telephones.Count > 0)
						Details.Add(ServiceRef.Localizer[nameof(AppResources.ContactImportFieldPhone)]);

					if (Item.Card.Emails.Count > 0)
						Details.Add(ServiceRef.Localizer[nameof(AppResources.ContactImportFieldEmail)]);

					if (Details.Count == 0)
						return ServiceRef.Localizer[nameof(AppResources.ContactImportNew)];

					return ServiceRef.Localizer[nameof(AppResources.ContactImportNewWith), string.Join(", ", Details)];

				case ContactImportKind.Update:
					return ServiceRef.Localizer[nameof(AppResources.ContactImportUpdates), DescribeChanges(Item.Changes)];

				default:
					return ServiceRef.Localizer[nameof(AppResources.ContactImportUnchanged)];
			}
		}

		/// <summary>
		/// The parts of a contact that importing a card changes, as a short list in words.
		/// </summary>
		private static string DescribeChanges(ContactFields Changes)
		{
			List<string> Parts = [];

			Add(Parts, Changes, ContactFields.Name, nameof(AppResources.ContactImportFieldName));
			Add(Parts, Changes, ContactFields.Phone, nameof(AppResources.ContactImportFieldPhone));
			Add(Parts, Changes, ContactFields.Email, nameof(AppResources.ContactImportFieldEmail));
			Add(Parts, Changes, ContactFields.Address, nameof(AppResources.ContactImportFieldAddress));
			Add(Parts, Changes, ContactFields.Organization, nameof(AppResources.ContactImportFieldOrganization));
			Add(Parts, Changes, ContactFields.Photo, nameof(AppResources.ContactImportFieldPhoto));
			Add(Parts, Changes, ContactFields.Notes, nameof(AppResources.ContactImportFieldNotes));
			Add(Parts, Changes, ContactFields.Labels, nameof(AppResources.ContactImportFieldLabels));
			Add(Parts, Changes, ContactFields.Birthday, nameof(AppResources.ContactImportFieldBirthday));
			Add(Parts, Changes, ContactFields.ChatAddress, nameof(AppResources.ContactImportFieldChatAddress));
			Add(Parts, Changes, ContactFields.LegalId, nameof(AppResources.ContactExportLegalId));

			return string.Join(", ", Parts);
		}

		private static void Add(List<string> Parts, ContactFields Changes, ContactFields Field, string Key)
		{
			if ((Changes & Field) != 0)
				Parts.Add(ServiceRef.Localizer[Key]);
		}
	}
}
