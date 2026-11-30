using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A value as a row of the values card: its label, and its value beside it or under it, with lines under the value. A
	/// long value shows two lines and "Show all". A tap opens a link or the ID of a person who signed, or shows all of a
	/// long value, and a long press copies the value.
	/// </summary>
	/// <param name="Owner">The state of the XML view.</param>
	/// <param name="Value">The value.</param>
	public sealed partial class XmlValueItem(XmlViewState Owner, XmlValue Value) : XmlCardItem(Owner)
	{
		/// <summary>
		/// The value.
		/// </summary>
		public XmlValue Value { get; } = Value;

		/// <summary>
		/// The label, such as "Authored on".
		/// </summary>
		public string Label => this.Value.Label;

		/// <summary>
		/// The value as it is shown.
		/// </summary>
		public string Text => this.Value.Text;

		/// <summary>
		/// What the value is, which decides how it is drawn.
		/// </summary>
		public XmlValueKind Kind => this.Value.Kind;

		/// <summary>
		/// The lines under the value, one under the other.
		/// </summary>
		public string CaptionsText => string.Join("\n", this.Value.Captions);

		/// <summary>
		/// If there are lines under the value.
		/// </summary>
		public bool HasCaptions => this.Value.Captions.Count > 0;

		/// <summary>
		/// If the value is long text, which shows two lines and "Show all".
		/// </summary>
		public bool CanExpand => this.Value.IsLong && this.Kind is XmlValueKind.Text or XmlValueKind.Parameter;

		/// <summary>
		/// If all of a long value is shown.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowAllText))]
		[NotifyPropertyChangedFor(nameof(Hint))]
		private bool isExpanded;

		/// <summary>
		/// The link under a long value: "Show all", or "Show less" once all of it is shown.
		/// </summary>
		public string ShowAllText => this.IsExpanded
			? ServiceRef.Localizer[nameof(AppResources.ShowLess)]
			: ServiceRef.Localizer[nameof(AppResources.XmlViewShowAll)];

		/// <summary>
		/// If a tap does something: opens a link or a person's ID, or shows all of a long value.
		/// </summary>
		public bool IsTappable => this.Kind is XmlValueKind.Link || (this.Kind == XmlValueKind.Role && this.Value.LegalId is not null) ||
			this.CanExpand;

		/// <summary>
		/// What screen readers say a tap does: "Show all" or "Show less" for a long value, else nothing.
		/// </summary>
		public string Hint => this.CanExpand ? this.ShowAllText : string.Empty;

		/// <summary>
		/// What screen readers read for the row: the label, the value and the lines under it.
		/// </summary>
		public string SpokenText => this.HasCaptions
			? this.Label + ", " + this.Text + ", " + string.Join(", ", this.Value.Captions)
			: this.Label + ", " + this.Text;
	}
}
