using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// A step of the path at the top of a deeper level of the details of XML. A step above the current level is a link that
	/// opens that level.
	/// </summary>
	/// <param name="Owner">The state of the XML view.</param>
	/// <param name="Level">The level the step stands for.</param>
	/// <param name="IsCurrent">If the step is the level shown.</param>
	/// <param name="HasSeparator">If a separator comes before the step.</param>
	public sealed class XmlCrumb(XmlViewState Owner, XmlLevel Level, bool IsCurrent, bool HasSeparator)
	{
		/// <summary>
		/// The state of the XML view.
		/// </summary>
		public XmlViewState Owner { get; } = Owner;

		/// <summary>
		/// The level the step stands for.
		/// </summary>
		public XmlLevel Level { get; } = Level;

		/// <summary>
		/// The step's name, such as "Bundle" or "Entry 1".
		/// </summary>
		public string Text => this.Level.Crumb;

		/// <summary>
		/// If the step is the level shown, which isn't a link.
		/// </summary>
		public bool IsCurrent { get; } = IsCurrent;

		/// <summary>
		/// If the step is a link to a level above.
		/// </summary>
		public bool IsLink => !this.IsCurrent;

		/// <summary>
		/// If a separator comes before the step.
		/// </summary>
		public bool HasSeparator { get; } = HasSeparator;

		/// <summary>
		/// The separator before the step.
		/// </summary>
		public string Separator => XmlLabels.PathSeparator.Trim();
	}
}
