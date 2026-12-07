using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls.Xml;

namespace NeuroAccessMaui.UI.Pages.Wallet.XmlViewer
{
	/// <summary>
	/// View model for the page that shows XML, such as a contract's file or machine-readable part, a token's definition or
	/// an XML note: its details or its text, a search from the header, and Copy and Save or share at the bottom.
	/// </summary>
	public partial class XmlViewerViewModel : BaseViewModel
	{
		/// <summary>
		/// View model for the page that shows XML.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public XmlViewerViewModel(XmlViewerNavigationArgs? Args)
		{
			this.Title = Args?.Title ?? string.Empty;
			this.Subtitle = Args?.Subtitle ?? string.Empty;
			this.Document = new XmlViewState(Args?.Xml ?? string.Empty, Args?.Context);
		}

		/// <summary>
		/// Title of the page, such as the name of the file or the contract.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// Line under the title, such as the file's name and size, or an empty string.
		/// </summary>
		public string Subtitle { get; }

		/// <summary>
		/// The state of the XML view: the XML read into its details and lines, the level shown, the mode and the search.
		/// </summary>
		public XmlViewState Document { get; }

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			_ = this.LoadAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.Document.Close();
			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Goes back inside the XML first: closes the search, or goes up one level of the details. Leaves the page from the
		/// top level.
		/// </summary>
		/// <returns>A task that completes when the page has gone back.</returns>
		public override async Task GoBack()
		{
			if (this.Document.GoUp())
				return;

			await base.GoBack();
		}

		/// <summary>
		/// Reads the XML, and shows a problem if it can't be read.
		/// </summary>
		/// <returns>A task that completes when the XML is shown.</returns>
		private async Task LoadAsync()
		{
			try
			{
				await this.Document.LoadAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletXmlNotShownTitle)]);
			}
		}

		/// <summary>
		/// Copies the whole XML.
		/// </summary>
		/// <returns>A task that completes when the XML is copied.</returns>
		[RelayCommand]
		private async Task CopyXmlAsync()
		{
			try
			{
				await Clipboard.Default.SetTextAsync(this.Document.Text);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.MarkdownCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletXmlNotCopiedTitle)]);
			}
		}

		/// <summary>
		/// Shares the XML with other apps, or saves it through them.
		/// </summary>
		/// <returns>A task that completes when the share sheet closes.</returns>
		[RelayCommand]
		private async Task ShareXmlAsync()
		{
			try
			{
				await Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default.RequestAsync(new ShareTextRequest()
				{
					Title = this.Title,
					Text = this.Document.Text
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletXmlNotSharedTitle)]);
			}
		}
	}
}
