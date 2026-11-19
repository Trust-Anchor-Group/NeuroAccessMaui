namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Page that shows where an application for a Personal ID is, what to change when the reviewer asks for changes, and the
	/// people who confirm the user.
	/// </summary>
	public partial class KycApplicationStatusPage : BaseContentPage
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycApplicationStatusPage"/> class.
		/// </summary>
		/// <param name="ViewModel">Page view model.</param>
		public KycApplicationStatusPage(KycApplicationStatusViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentPageModel = ViewModel;
		}
	}
}
