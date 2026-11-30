using System.ComponentModel;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Xml;

namespace NeuroAccessMaui.UI.Pages.Wallet.XmlViewer
{
	/// <summary>
	/// A page that shows XML, such as a contract's file or machine-readable part, a token's definition or an XML note, as
	/// details or as text.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class XmlViewerPage
	{
		/// <summary>
		/// The space between Copy and Save or share when they are one above the other.
		/// </summary>
		private const double stackedSpacing = 8;

		/// <summary>
		/// If Copy and Save or share are one above the other.
		/// </summary>
		private bool buttonsStacked;

		/// <summary>
		/// Creates a new instance of the <see cref="XmlViewerPage"/> class.
		/// </summary>
		public XmlViewerPage()
		{
			XmlViewerViewModel ViewModel = new(ServiceRef.NavigationService.PopLatestArgs<XmlViewerNavigationArgs>());
			this.ContentPageModel = ViewModel;
			this.InitializeComponent();

			ViewModel.Document.PropertyChanged += this.Document_PropertyChanged;
			this.Footer.SizeChanged += this.Footer_SizeChanged;
		}

		/// <summary>
		/// Puts the cursor in the search field when it opens.
		/// </summary>
		private void Document_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(XmlViewState.IsSearching) && Sender is XmlViewState { IsSearching: true })
				this.Dispatcher.Dispatch(() => this.SearchEntry.Focus());
		}

		/// <summary>
		/// Puts Copy and Save or share one above the other when either doesn't fit in half the width, such as with large
		/// text, and side by side again when both fit.
		/// </summary>
		private void Footer_SizeChanged(object? Sender, EventArgs e)
		{
			double Half = (this.Footer.Width - this.Footer.Padding.HorizontalThickness - this.Footer.ColumnSpacing) / 2;
			if (Half <= 0)
				return;

			bool Stacked = this.CopyButton.Measure(double.PositiveInfinity, double.PositiveInfinity).Width > Half ||
				this.ShareButton.Measure(double.PositiveInfinity, double.PositiveInfinity).Width > Half;

			if (Stacked == this.buttonsStacked)
				return;

			this.buttonsStacked = Stacked;
			this.Footer.RowSpacing = Stacked ? stackedSpacing : 0;

			Grid.SetColumnSpan(this.CopyButton, Stacked ? 2 : 1);
			Grid.SetRow(this.ShareButton, Stacked ? 1 : 0);
			Grid.SetColumn(this.ShareButton, Stacked ? 0 : 1);
			Grid.SetColumnSpan(this.ShareButton, Stacked ? 2 : 1);
		}
	}
}
