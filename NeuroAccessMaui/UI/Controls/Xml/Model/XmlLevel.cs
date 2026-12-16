namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A level of the details of XML: the root element, or a part opened from a row. It has a heading and a caption, one
	/// card of values, one card of rows for the parts in it, and a folding list for each set of parts of the same name.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. <see cref="XmlModelBuilder"/> fills the lists.
	/// </remarks>
	public sealed class XmlLevel
	{
		private readonly List<XmlValue> values = [];
		private readonly List<XmlPart> parts = [];
		private readonly List<XmlGroup> groups = [];

		/// <summary>
		/// Creates a level.
		/// </summary>
		/// <param name="Heading">The heading, such as "Service request".</param>
		/// <param name="Caption">The caption under the heading, such as "Entry 1 of 5", or an empty string.</param>
		/// <param name="Crumb">The level's name in the path at the top of deeper levels, such as "Entry 1".</param>
		/// <param name="PathSegment">The level's step in the path of a search match, such as "Entry 1 › Service request",
		/// or an empty string for the root.</param>
		/// <param name="Line">The line of the XML the element shown starts on, counted from 1.</param>
		/// <param name="Parent">The level above, or null for the root.</param>
		internal XmlLevel(string Heading, string Caption, string Crumb, string PathSegment, int Line, XmlLevel? Parent)
		{
			this.Heading = Heading;
			this.Caption = Caption;
			this.Crumb = Crumb;
			this.PathSegment = PathSegment;
			this.Line = Line;
			this.Parent = Parent;
			this.Depth = Parent is null ? 0 : Parent.Depth + 1;
		}

		/// <summary>
		/// The heading, such as "Service request".
		/// </summary>
		public string Heading { get; }

		/// <summary>
		/// The caption under the heading: the namespace at the root, such as "hl7.org/fhir", the number of an item of a
		/// list, such as "Entry 1 of 5", or an empty string.
		/// </summary>
		public string Caption { get; }

		/// <summary>
		/// The level's name in the path at the top of deeper levels, such as "Bundle" or "Entry 1".
		/// </summary>
		public string Crumb { get; }

		/// <summary>
		/// The level's step in the path of a search match, such as "Entry 1 › Service request", or an empty string for the
		/// root.
		/// </summary>
		public string PathSegment { get; }

		/// <summary>
		/// The line of the XML the element shown starts on, counted from 1.
		/// </summary>
		public int Line { get; }

		/// <summary>
		/// The level above, or null for the root.
		/// </summary>
		public XmlLevel? Parent { get; }

		/// <summary>
		/// How deep the level is: 0 for the root.
		/// </summary>
		public int Depth { get; }

		/// <summary>
		/// The values, in the order of the XML.
		/// </summary>
		public IReadOnlyList<XmlValue> Values => this.values;

		/// <summary>
		/// The parts that aren't in a list, in the order of the XML.
		/// </summary>
		public IReadOnlyList<XmlPart> Parts => this.parts;

		/// <summary>
		/// The lists of parts of the same name, in the order of the XML.
		/// </summary>
		public IReadOnlyList<XmlGroup> Groups => this.groups;

		/// <summary>
		/// The path of the level for a search match, such as "Entry 1 › Service request › Reason 1": the steps of the levels
		/// below the root down to this one, or the root's heading for the root itself.
		/// </summary>
		public string Path
		{
			get
			{
				List<string> Steps = [];

				for (XmlLevel? Level = this; Level is not null; Level = Level.Parent)
				{
					if (Level.PathSegment.Length > 0)
						Steps.Insert(0, Level.PathSegment);
				}

				return Steps.Count > 0 ? string.Join(XmlLabels.PathSeparator, Steps) : this.Heading;
			}
		}

		/// <summary>
		/// The levels from the root down to this one.
		/// </summary>
		/// <returns>The levels, the root first.</returns>
		public IReadOnlyList<XmlLevel> Trail()
		{
			List<XmlLevel> Levels = [];

			for (XmlLevel? Level = this; Level is not null; Level = Level.Parent)
				Levels.Insert(0, Level);

			return Levels;
		}

		/// <summary>
		/// Adds a value.
		/// </summary>
		/// <param name="Value">The value.</param>
		internal void Add(XmlValue Value)
		{
			this.values.Add(Value);
		}

		/// <summary>
		/// Adds values, before the level's own values.
		/// </summary>
		/// <param name="Values">The values.</param>
		internal void InsertFirst(IEnumerable<XmlValue> Values)
		{
			this.values.InsertRange(0, Values);
		}

		/// <summary>
		/// Adds a part that isn't in a list.
		/// </summary>
		/// <param name="Part">The part.</param>
		internal void Add(XmlPart Part)
		{
			this.parts.Add(Part);
		}

		/// <summary>
		/// Adds a list of parts of the same name.
		/// </summary>
		/// <param name="Group">The list.</param>
		internal void Add(XmlGroup Group)
		{
			this.groups.Add(Group);
		}
	}
}
