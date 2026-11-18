using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Groups;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Groups.GroupInfo
{
	/// <summary>
	/// A member in the list on the group page: their name, their role, and if they are in the user's contacts.
	/// </summary>
	public partial class GroupMemberItem : ObservableObject, IListCardItem
	{
		private readonly Func<GroupMemberItem, Task> open;
		private readonly Func<GroupMemberItem, Task> addContact;

		/// <summary>
		/// Creates a member row.
		/// </summary>
		/// <param name="Member">The member.</param>
		/// <param name="ContactName">The member's name in the user's contacts, or null if they are not a contact.</param>
		/// <param name="IsMe">If the member is the user.</param>
		/// <param name="Open">Shows what can be done with the member.</param>
		/// <param name="AddContact">Adds the member to the user's contacts.</param>
		public GroupMemberItem(GroupMember Member, string? ContactName, bool IsMe, Func<GroupMemberItem, Task> Open,
			Func<GroupMemberItem, Task> AddContact)
		{
			this.Member = Member;
			this.IsMe = IsMe;
			this.IsContact = ContactName is not null;
			this.open = Open;
			this.addContact = AddContact;

			if (IsMe)
				this.Name = ServiceRef.Localizer[nameof(AppResources.GroupsYou)];
			else if (!string.IsNullOrWhiteSpace(ContactName))
				this.Name = ContactName;
			else if (!string.IsNullOrWhiteSpace(Member.Name))
				this.Name = Member.Name;
			else
				this.Name = Member.Address;

			this.AvatarInitials = IsMe ? ServiceRef.Localizer[nameof(AppResources.ChatMe)].Value : null;
		}

		/// <summary>
		/// The member.
		/// </summary>
		public GroupMember Member { get; }

		/// <summary>
		/// The member's chat address, if known.
		/// </summary>
		public string Address => this.Member.Address;

		/// <summary>
		/// If the member is the user.
		/// </summary>
		public bool IsMe { get; }

		/// <summary>
		/// If the member is in the user's contacts.
		/// </summary>
		public bool IsContact { get; }

		/// <summary>
		/// The name shown: "You", the contact's name, or the member's name in the group.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// What the avatar shows instead of initials made from the name: "Me" for the user, else null.
		/// </summary>
		public string? AvatarInitials { get; }

		/// <summary>
		/// The tint of the avatar: teal for the user, as on the user's own row in the contacts, else null, so the tint is
		/// picked from <see cref="ColorKey"/>.
		/// </summary>
		public Tint? AvatarTint => this.IsMe ? Tint.Teal : (Tint?)null;

		/// <summary>
		/// The stable key the avatar's tint is picked from: the member's chat address, so a person has the same colour as in
		/// the contacts and chats, or their name in the group when the address isn't known.
		/// </summary>
		public string ColorKey => this.Member.Address.Length > 0 ? this.Member.Address : this.Member.Name;

		/// <summary>
		/// The row's stable key: the member's chat address. It is empty when the group doesn't tell the address.
		/// </summary>
		public string RowKey => this.Member.Address;

		/// <summary>
		/// The member's role, if they are an owner or an admin.
		/// </summary>
		public string RoleText => this.Member.Role switch
		{
			GroupRole.Owner => ServiceRef.Localizer[nameof(AppResources.GroupsOwner)],
			GroupRole.Admin => ServiceRef.Localizer[nameof(AppResources.GroupsAdmin)],
			_ => string.Empty
		};

		/// <summary>
		/// If the member is an owner or an admin.
		/// </summary>
		public bool HasRole => this.Member.Role != GroupRole.Member;

		/// <summary>
		/// If the member is an owner.
		/// </summary>
		public bool IsOwner => this.Member.Role == GroupRole.Owner;

		/// <summary>
		/// If the member can be added to the user's contacts: they aren't one, and their chat address is known.
		/// </summary>
		public bool CanAddContact => !this.IsMe && !this.IsContact && !string.IsNullOrEmpty(this.Address);

		/// <summary>
		/// The line under the name: that the member isn't in the user's contacts, when they can be added. Otherwise null.
		/// </summary>
		public string? ContactNote => this.CanAddContact ? ServiceRef.Localizer[nameof(AppResources.GroupsNotInContacts)].Value : null;

		/// <summary>
		/// Where the row is in the card of members, for its corners and divider.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition = ListCardPosition.Only;

		/// <summary>
		/// Shows what can be done with the member.
		/// </summary>
		[RelayCommand]
		private Task OpenAsync()
		{
			return this.open(this);
		}

		/// <summary>
		/// Adds the member to the user's contacts.
		/// </summary>
		[RelayCommand]
		private Task AddContactAsync()
		{
			return this.addContact(this);
		}
	}
}
