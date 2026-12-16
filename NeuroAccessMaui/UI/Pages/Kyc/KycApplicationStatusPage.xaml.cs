namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Page that shows where an application for a Personal ID is: being checked; in review, with the details an operator
	/// checks, the optional ways to confirm them, who was asked and what can be done with the application; what to change
	/// when the reviewer asks for changes; or how it ended.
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
