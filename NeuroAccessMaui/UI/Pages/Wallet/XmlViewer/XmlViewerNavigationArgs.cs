using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Pages.Wallet.XmlViewer
{
	/// <summary>
	/// Navigation arguments for the page that shows XML.
	/// </summary>
	public class XmlViewerNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates a new instance of the <see cref="XmlViewerNavigationArgs"/> class.
		/// </summary>
		public XmlViewerNavigationArgs()
		{
		}

		/// <summary>
		/// Creates a new instance of the <see cref="XmlViewerNavigationArgs"/> class.
		/// </summary>
		/// <param name="Title">Title of the page, such as the name of the file or the contract.</param>
		/// <param name="Subtitle">Line under the title, such as the file's name and size, or an empty string.</param>
		/// <param name="Xml">The XML to show.</param>
		/// <param name="Context">What the XML of a contract refers to, so references show the contract's values and signers,
		/// or null for other XML.</param>
		public XmlViewerNavigationArgs(string Title, string Subtitle, string Xml, XmlViewContext? Context = null)
		{
			this.Title = Title;
			this.Subtitle = Subtitle;
			this.Xml = Xml;
			this.Context = Context;
		}

		/// <summary>
		/// Title of the page, such as the name of the file or the contract.
		/// </summary>
		public string? Title { get; }

		/// <summary>
		/// Line under the title, such as the file's name and size.
		/// </summary>
		public string? Subtitle { get; }

		/// <summary>
		/// The XML to show.
		/// </summary>
		public string? Xml { get; }

		/// <summary>
		/// What the XML of a contract refers to, or null for other XML.
		/// </summary>
		public XmlViewContext? Context { get; }
	}
}
