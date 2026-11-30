namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// The path at the top of a deeper level of the details of XML, from the root down to the level shown, such as
	/// "Bundle › Entry 1".
	/// </summary>
	/// <param name="Crumbs">The steps, the root first.</param>
	public sealed class XmlCrumbsItem(IReadOnlyList<XmlCrumb> Crumbs)
	{
		/// <summary>
		/// The steps, the root first.
		/// </summary>
		public IReadOnlyList<XmlCrumb> Crumbs { get; } = Crumbs;
	}
}
