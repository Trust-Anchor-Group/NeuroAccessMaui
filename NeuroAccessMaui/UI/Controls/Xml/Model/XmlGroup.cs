namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Parts of the same name side by side in XML, such as the entries of a bundle, shown as a numbered list under one
	/// heading that folds.
	/// </summary>
	/// <param name="Label">The parts' label, such as "Entry".</param>
	/// <param name="Parts">The parts, numbered from 1, in the order of the XML.</param>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlGroup(string Label, IReadOnlyList<XmlPart> Parts)
	{
		/// <summary>
		/// The parts' label, such as "Entry".
		/// </summary>
		public string Label { get; } = Label;

		/// <summary>
		/// The parts, numbered from 1, in the order of the XML.
		/// </summary>
		public IReadOnlyList<XmlPart> Parts { get; } = Parts;
	}
}
