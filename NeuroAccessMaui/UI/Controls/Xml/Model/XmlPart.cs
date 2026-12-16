namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A part in the details of XML: an element with elements in it, shown as a row that opens it as the next level.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlPart
	{
		/// <summary>
		/// The row's name, such as "Identifier", or for an item of a list, the main part in it, such as "Service request".
		/// </summary>
		public required string Name { get; init; }

		/// <summary>
		/// One line about what is in the part: its first values, such as "ORD-2025-55501, active, order", or for parts in
		/// parts, their path, such as "Membership › Layout 2D".
		/// </summary>
		public required string Preview { get; init; }

		/// <summary>
		/// The number of an item of a list, from 1, or 0 for a part that isn't in a list.
		/// </summary>
		public int Number { get; init; }

		/// <summary>
		/// If the row shows its preview as its name: an item of a list with no main part in it and something to preview.
		/// </summary>
		public bool ShowsPreviewAsName { get; init; }

		/// <summary>
		/// The level the row opens.
		/// </summary>
		public required XmlLevel Target { get; init; }

		/// <summary>
		/// The line of the XML the part starts on, counted from 1.
		/// </summary>
		public int Line { get; init; }

		/// <summary>
		/// The row's title as it is shown: the preview for an item with no main part, else the name.
		/// </summary>
		public string Title => this.ShowsPreviewAsName ? this.Preview : this.Name;
	}
}
