using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A value as a row of the values card: its label, and its value beside it or under it, with lines under the value. A
	/// long value shows two lines and "Show all", and a value that holds a picture shows a small picture once it is read. A
	/// tap opens a link, the ID of a person who signed or a picture, or shows all of a long value, and a long press copies
	/// the value.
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
		/// Where a picture is in the XML, which identifies its row for tests, or null for other values.
		/// </summary>
		public string? PictureKey => this.Value.PictureKey;

		/// <summary>
		/// The small picture of a value that holds a picture, once it is read.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsTappable))]
		[NotifyPropertyChangedFor(nameof(Hint))]
		[NotifyPropertyChangedFor(nameof(SpokenText))]
		private XmlPicture? picture;

		/// <summary>
		/// If the picture of a value that holds one can't be shown, as it is outside the limits or can't be read, so the
		/// value shows as binary data.
		/// </summary>
		[ObservableProperty]
		private bool pictureFailed;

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
		/// If a tap does something: opens a link, a person's ID or a picture, or shows all of a long value.
		/// </summary>
		public bool IsTappable => this.Kind is XmlValueKind.Link || (this.Kind == XmlValueKind.Role && this.Value.LegalId is not null) ||
			this.Picture is not null || this.CanExpand;

		/// <summary>
		/// What screen readers say a tap does: "Open" for a picture, "Show all" or "Show less" for a long value, else
		/// nothing.
		/// </summary>
		public string Hint => this.Picture is not null
			? ServiceRef.Localizer[nameof(AppResources.Open)]
			: this.CanExpand ? this.ShowAllText : string.Empty;

		/// <summary>
		/// What screen readers read for the row: the label, the value, or what a picture is, and the lines under it.
		/// </summary>
		public string SpokenText
		{
			get
			{
				string Shown = this.Picture?.Spoken ?? this.Text;

				return this.HasCaptions
					? this.Label + ", " + Shown + ", " + string.Join(", ", this.Value.Captions)
					: this.Label + ", " + Shown;
			}
		}
	}
}
