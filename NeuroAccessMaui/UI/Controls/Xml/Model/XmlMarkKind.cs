namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// How a piece of a line of XML is marked by a search.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum XmlMarkKind
	{
		/// <summary>
		/// Not marked.
		/// </summary>
		None,

		/// <summary>
		/// A match of the search.
		/// </summary>
		Match,

		/// <summary>
		/// The match the search is at, such as the first of "1 of 2".
		/// </summary>
		Current
	}
}
