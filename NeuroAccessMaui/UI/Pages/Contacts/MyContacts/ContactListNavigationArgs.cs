using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Contacts.MyContacts
{
	/// <summary>
	/// Actions to take when a contact has been selected.
	/// </summary>
	public enum SelectContactAction
	{
		/// <summary>
		/// Make a payment to contact.
		/// </summary>
		MakePayment,

		/// <summary>
		/// View the contacts list.
		/// </summary>
		View,

		/// <summary>
		/// Embed link to ID in chat
		/// </summary>
		Select
	}

	/// <summary>
	/// Holds navigation parameters specific to views displaying a list of contacts.
	/// </summary>
	public class ContactListNavigationArgs : NavigationArgs
	{
		private readonly string? description;
		private readonly SelectContactAction? action;
		private readonly TaskCompletionSource<ContactInfoModel?>? selection;

		/// <summary>
		/// Creates an instance of the <see cref="ContactListNavigationArgs"/> class.
		/// </summary>
		public ContactListNavigationArgs()
		{
		}

		/// <summary>
		/// Creates an instance of the <see cref="ContactListNavigationArgs"/> class.
		/// </summary>
		/// <param name="Description">The short title in the header, such as "Send credits to".</param>
		/// <param name="Action">Action to take when a contact has been selected.</param>
		public ContactListNavigationArgs(string Description, SelectContactAction Action)
		{
			this.description = Description;
			this.action = Action;
		}

		/// <summary>
		/// Creates an instance of the <see cref="ContactListNavigationArgs"/> class.
		/// </summary>
		/// <param name="Description">The short title in the header, such as "Send credits to".</param>
		/// <param name="Selection">Selection source, where selected item will be stored, or null if cancelled.</param>
		public ContactListNavigationArgs(string Description, TaskCompletionSource<ContactInfoModel?> Selection)
			: this(Description, SelectContactAction.Select)
		{
			this.selection = Selection;
		}

		/// <summary>
		/// The short title in the header, on one line where it fits, such as "Send credits to". What the pick is for goes in
		/// <see cref="Subtitle"/>.
		/// </summary>
		public string? Description => this.description;

		/// <summary>
		/// An optional line under the title, in quiet text, that says what the pick is for, such as "Choose who gets the
		/// credits.", or the name of the contract a signer is chosen for.
		/// </summary>
		public string? Subtitle { get; set; }

		/// <summary>
		/// If only contacts with a digital ID are listed, for a pick that needs one, such as a signer or someone who confirms
		/// the user's details. The line under the title then says so, and when no contact has one, the list says that.
		/// </summary>
		public bool OnlyDigitalIds { get; set; } = false;

		/// <summary>
		/// Action to take when a contact has been selected.
		/// </summary>
		public SelectContactAction? Action => this.action;

		/// <summary>
		/// Selection source, if selecting identity.
		/// </summary>
		public TaskCompletionSource<ContactInfoModel?>? Selection => this.selection;

		/// <summary>
		/// If the user can pick someone who isn't in the contacts by scanning their code.
		/// </summary>
		public bool CanScanQrCode { get; set; } = false;

		/// <summary>
		/// If user is allowed to select an Anonymous option.
		/// </summary>
		public bool AllowAnonymous { get; set; } = false;

		/// <summary>
		/// String to display on the anonymous button
		/// </summary>
		public string? AnonymousText { get; set; }

		/// <summary>
		/// Any preloaded contacts
		/// </summary>
		public IEnumerable<ContactInfo>? Contacts { get; set; }

	}
}
