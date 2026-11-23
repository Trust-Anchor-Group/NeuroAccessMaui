using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Contacts.MyContacts
{
	/// <summary>
	/// A page that displays a list of the current user's contacts, or lets the user pick a contact. As the Contacts tab, it
	/// shows the user's contacts without a Back button.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class MyContactsPage
	{
		/// <summary>
		/// Creates a new instance of the <see cref="MyContactsPage"/> class, for the list the latest navigation asked for.
		/// </summary>
		public MyContactsPage()
			: this(ServiceRef.NavigationService.PopLatestArgs<ContactListNavigationArgs>())
		{
		}

		/// <summary>
		/// Creates a new instance of the <see cref="MyContactsPage"/> class, for a host that shows the list without navigating
		/// to it, such as the Contacts tab.
		/// </summary>
		/// <remarks>
		/// Internal, so dependency injection and routing only see the public constructor, which reads the navigation
		/// arguments.
		/// </remarks>
		/// <param name="Args">What the list is for, or null for the user's contacts.</param>
		internal MyContactsPage(ContactListNavigationArgs? Args)
		{
			this.ContentPageModel = new ContactListViewModel(Args);
			this.InitializeComponent();
		}
	}
}
