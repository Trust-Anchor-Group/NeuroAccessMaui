using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// The heading of a list of parts of the same name: the label, how many there are, and a chevron. A tap folds the list
	/// away or shows it again.
	/// </summary>
	/// <param name="Owner">The state of the XML view.</param>
	/// <param name="Group">The list.</param>
	/// <param name="Rows">The rows of the list's parts.</param>
	public sealed partial class XmlGroupItem(XmlViewState Owner, XmlGroup Group, IReadOnlyList<XmlPartItem> Rows) : ObservableObject
	{
		/// <summary>
		/// The state of the XML view.
		/// </summary>
		public XmlViewState Owner { get; } = Owner;

		/// <summary>
		/// The list.
		/// </summary>
		public XmlGroup Group { get; } = Group;

		/// <summary>
		/// The rows of the list's parts.
		/// </summary>
		public IReadOnlyList<XmlPartItem> Rows { get; } = Rows;

		/// <summary>
		/// The label, such as "Entry".
		/// </summary>
		public string Label => this.Group.Label;

		/// <summary>
		/// How many parts the list has.
		/// </summary>
		public string CountText => this.Group.Parts.Count.ToString(CultureInfo.CurrentCulture);

		/// <summary>
		/// If the list is folded away.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(StateText))]
		private bool isFolded;

		/// <summary>
		/// What screen readers read for the heading: the label and how many parts the list has.
		/// </summary>
		public string SpokenText => this.Label + ", " + this.CountText;

		/// <summary>
		/// If the list is shown or folded away, for screen readers.
		/// </summary>
		public string StateText => this.IsFolded
			? ServiceRef.Localizer[nameof(AppResources.Collapsed)]
			: ServiceRef.Localizer[nameof(AppResources.Expanded)];
	}
}
