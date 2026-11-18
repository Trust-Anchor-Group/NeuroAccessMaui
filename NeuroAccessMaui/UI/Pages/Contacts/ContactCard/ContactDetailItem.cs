using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Contacts.ContactCard
{
	/// <summary>
	/// A row of contact details on the contact card: a phone number, an email address, an address, an organization or a
	/// birthday. The rows are drawn as one card.
	/// </summary>
	/// <param name="Kind">What the row holds.</param>
	/// <param name="Label">What the value is, such as Mobile or Email.</param>
	/// <param name="Value">The value, as shown.</param>
	/// <param name="IsFromId">If the value is the same as in the contact's checked ID.</param>
	public sealed partial class ContactDetailItem(ContactDetailKind Kind, string Label, string Value, bool IsFromId) : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Where the row sits among the details, which are drawn as one card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// What the row holds.
		/// </summary>
		public ContactDetailKind Kind { get; } = Kind;

		/// <summary>
		/// What the value is, such as Mobile or Email.
		/// </summary>
		public string Label { get; } = Label;

		/// <summary>
		/// The value, as shown.
		/// </summary>
		public string Value { get; } = Value;

		/// <summary>
		/// If the value is the same as in the contact's checked ID.
		/// </summary>
		public bool IsFromId { get; } = IsFromId;

		/// <summary>
		/// An opaque key made when the row is made, which tells the row apart from the others for automation. It is never the
		/// value or the row's place in the list.
		/// </summary>
		public string Key { get; } = Guid.NewGuid().ToString("N");

		/// <summary>
		/// What screen readers say after the label: the value, and that it comes from the contact's ID when it does.
		/// </summary>
		public string SpokenHint => this.IsFromId ?
			this.Value + ", " + ServiceRef.Localizer[nameof(AppResources.ContactFromId)] :
			this.Value;

		/// <summary>
		/// If a tap on the row does something: calls a phone number, writes to an email address, or shows an address on a
		/// map.
		/// </summary>
		public bool IsActionable => this.Kind is ContactDetailKind.Phone or ContactDetailKind.Email or ContactDetailKind.Address;
	}
}
