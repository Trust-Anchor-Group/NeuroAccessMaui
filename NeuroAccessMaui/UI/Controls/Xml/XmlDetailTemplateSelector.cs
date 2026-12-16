namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// Picks the template of a row of the details of XML by its kind: the path, the heading, a value, a part, the heading of
	/// a list, a line of text, or a search match.
	/// </summary>
	public class XmlDetailTemplateSelector : DataTemplateSelector
	{
		/// <summary>
		/// The template of the path at the top of a deeper level.
		/// </summary>
		public DataTemplate? Crumbs { get; set; }

		/// <summary>
		/// The template of the heading of a level.
		/// </summary>
		public DataTemplate? Heading { get; set; }

		/// <summary>
		/// The template of a value.
		/// </summary>
		public DataTemplate? Value { get; set; }

		/// <summary>
		/// The template of a part.
		/// </summary>
		public DataTemplate? Part { get; set; }

		/// <summary>
		/// The template of the heading of a list of parts.
		/// </summary>
		public DataTemplate? Group { get; set; }

		/// <summary>
		/// The template of a short line, such as how many matches a search found.
		/// </summary>
		public DataTemplate? Note { get; set; }

		/// <summary>
		/// The template of a search match.
		/// </summary>
		public DataTemplate? Match { get; set; }

		/// <inheritdoc/>
		protected override DataTemplate? OnSelectTemplate(object Item, BindableObject Container)
		{
			return Item switch
			{
				XmlCrumbsItem => this.Crumbs,
				XmlHeadingItem => this.Heading,
				XmlValueItem => this.Value,
				XmlPartItem => this.Part,
				XmlGroupItem => this.Group,
				XmlMatchItem => this.Match,
				_ => this.Note
			};
		}
	}
}
