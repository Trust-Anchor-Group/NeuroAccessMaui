using NeuroAccessMaui.Services.Identity.ContactChange;
using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Identity.ChangeContact
{
	/// <summary>
	/// Navigation arguments for the page that changes the user's phone number or email address
	/// (<see cref="ChangeContactPage"/>).
	/// </summary>
	public sealed class ChangeContactNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates empty arguments, as the navigation service requires. With them the phone number is changed.
		/// </summary>
		public ChangeContactNavigationArgs()
			: this(ContactChangeKind.Phone)
		{
		}

		/// <summary>
		/// Creates the arguments for changing the phone number or the email address.
		/// </summary>
		/// <param name="Kind">What the user changes.</param>
		public ChangeContactNavigationArgs(ContactChangeKind Kind)
		{
			this.Kind = Kind;
		}

		/// <summary>
		/// What the user changes.
		/// </summary>
		public ContactChangeKind Kind { get; }
	}
}
