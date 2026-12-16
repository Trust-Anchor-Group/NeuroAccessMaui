using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.UI.Pages.Contacts.Export
{
	/// <summary>
	/// A contact, as a row on the export page, which the user can choose to export or not. The rows are drawn as one card.
	/// </summary>
	public sealed partial class ExportContactItem : ObservableObject, IListCardItem
	{
		private readonly Action selectionChanged;

		/// <summary>
		/// A contact, as a row on the export page. Blocked contacts start out not chosen.
		/// </summary>
		/// <param name="Contact">The contact.</param>
		/// <param name="SelectionChanged">Called when the row is chosen or left out.</param>
		public ExportContactItem(Contact Contact, Action SelectionChanged)
		{
			this.Contact = Contact;
			this.selectionChanged = SelectionChanged;
			this.Name = Contact.DisplayName;
			this.isSelected = !Contact.IsBlocked;
		}

		/// <summary>
		/// The contact.
		/// </summary>
		public Contact Contact { get; }

		/// <summary>
		/// The contact's name.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// The row's stable key: the contact card's unique ID, or the stored contact's object ID.
		/// </summary>
		public string? RowKey => string.IsNullOrEmpty(this.Contact.Uid) ? this.Contact.ObjectId : this.Contact.Uid;

		/// <summary>
		/// The stable key the avatar's tint is picked from: the chat address, as on the contacts list, so a person keeps the
		/// same colour everywhere.
		/// </summary>
		public string ColorKey => !string.IsNullOrEmpty(this.Contact.ChatAddress?.Value) ? this.Contact.ChatAddress.Value :
			!string.IsNullOrEmpty(this.Contact.Uid) ? this.Contact.Uid : this.Name;

		/// <summary>
		/// If the user has blocked the contact.
		/// </summary>
		public bool IsBlocked => this.Contact.IsBlocked;

		/// <summary>
		/// The line under the name: that the contact is blocked, if they are.
		/// </summary>
		public string? BlockedText => this.IsBlocked ? ServiceRef.Localizer[nameof(AppResources.ContactExportBlocked)].Value : null;

		/// <summary>
		/// Where the row sits among the contacts, which are drawn as one card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// If the contact is to be exported.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SelectionText))]
		private bool isSelected;

		/// <summary>
		/// If the contact is chosen, as a screen reader reads it after the name.
		/// </summary>
		public string SelectionText => this.IsSelected ?
			ServiceRef.Localizer[nameof(AppResources.ContactImportSelected)] :
			ServiceRef.Localizer[nameof(AppResources.ContactImportNotSelected)];

		/// <summary>
		/// Chooses the contact, or leaves it out.
		/// </summary>
		[RelayCommand]
		private void Toggle()
		{
			this.IsSelected = !this.IsSelected;
		}

		partial void OnIsSelectedChanged(bool value)
		{
			this.selectionChanged();
		}
	}
}
