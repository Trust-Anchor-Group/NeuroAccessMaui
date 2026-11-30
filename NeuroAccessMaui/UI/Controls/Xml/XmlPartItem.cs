using System.Globalization;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A part as a row of a card: its name and a line about what is in it, with a number for an item of a list, and a
	/// chevron. A tap opens the part as the next level.
	/// </summary>
	/// <param name="Owner">The state of the XML view.</param>
	/// <param name="Part">The part.</param>
	public sealed partial class XmlPartItem(XmlViewState Owner, XmlPart Part) : XmlCardItem(Owner)
	{
		/// <summary>
		/// The part.
		/// </summary>
		public XmlPart Part { get; } = Part;

		/// <summary>
		/// The row's title: the part's name, or its preview for an item of a list with no main part in it.
		/// </summary>
		public string Title => this.Part.Title;

		/// <summary>
		/// The line under the title about what is in the part.
		/// </summary>
		public string Preview => this.Part.Preview;

		/// <summary>
		/// If the row shows a line under its title.
		/// </summary>
		public bool HasPreview => !this.Part.ShowsPreviewAsName && this.Part.Preview.Length > 0;

		/// <summary>
		/// If the title is the preview, which is drawn as text rather than as a name.
		/// </summary>
		public bool ShowsPreviewAsName => this.Part.ShowsPreviewAsName;

		/// <summary>
		/// If the row is an item of a list, with a number.
		/// </summary>
		public bool HasNumber => this.Part.Number > 0;

		/// <summary>
		/// The number of an item of a list.
		/// </summary>
		public string NumberText => this.Part.Number.ToString(CultureInfo.CurrentCulture);

		/// <summary>
		/// What screen readers read for the row: the number, the title and the preview.
		/// </summary>
		public string SpokenText
		{
			get
			{
				string Text = this.HasPreview ? this.Title + ", " + this.Preview : this.Title;
				return this.HasNumber ? this.NumberText + ". " + Text : Text;
			}
		}
	}
}
