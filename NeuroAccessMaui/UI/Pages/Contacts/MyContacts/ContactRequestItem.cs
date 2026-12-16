using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.UI.Controls;

namespace NeuroAccessMaui.UI.Pages.Contacts.MyContacts
{
	/// <summary>
	/// A row for someone who wants to add the user, waiting at the top of the contacts list.
	/// </summary>
	/// <param name="Request">The request.</param>
	public sealed partial class ContactRequestItem(ContactRequest Request) : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Where the row sits among the requests, which are drawn as one card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// The request.
		/// </summary>
		public ContactRequest Request { get; } = Request;

		/// <summary>
		/// Their name.
		/// </summary>
		public string Name => this.Request.Name;

		/// <summary>
		/// Their chat address, which also picks the colour of their avatar.
		/// </summary>
		public string ChatAddress => this.Request.ChatAddress;

		/// <summary>
		/// If they shared an ID that the app has checked.
		/// </summary>
		public bool IsVerified => this.Request.IsVerified;
	}
}
