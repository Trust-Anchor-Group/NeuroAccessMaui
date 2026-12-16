using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Identity.ChangeContact
{
	/// <summary>
	/// Page that changes the user's phone number or email address, which gives a new ID that replaces the one in use. The
	/// logic is in <see cref="ChangeContactViewModel"/>.
	/// </summary>
	public partial class ChangeContactPage : BaseContentPage
	{
		/// <summary>
		/// Creates the page, for what the latest navigation arguments say the user changes.
		/// </summary>
		public ChangeContactPage()
		{
			this.ContentPageModel = new ChangeContactViewModel(ServiceRef.NavigationService.PopLatestArgs<ChangeContactNavigationArgs>());
			this.InitializeComponent();
		}
	}
}
