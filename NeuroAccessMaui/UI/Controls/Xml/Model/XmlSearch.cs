namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Searches XML: its details for values and parts whose label or text has a term, and its lines for each place the term
	/// is written. Case doesn't matter.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class XmlSearch
	{
		/// <summary>
		/// The most matches a search finds, so a short term in a large file stays quick.
		/// </summary>
		public const int MaxMatches = 500;

		/// <summary>
		/// Finds the values and parts whose label or text has a term, level by level from the root, in the order they are
		/// shown.
		/// </summary>
		/// <param name="Root">The root level.</param>
		/// <param name="Term">The term.</param>
		/// <returns>The matches, at most <see cref="MaxMatches"/>.</returns>
		public static IReadOnlyList<XmlSearchMatch> FindDetails(XmlLevel Root, string Term)
		{
			List<XmlSearchMatch> Matches = [];
			string Trimmed = Term.Trim();

			if (Trimmed.Length > 0)
				Visit(Root, Trimmed, Matches);

			return Matches;
		}

		/// <summary>
		/// Finds each place a term is written in the lines of XML.
		/// </summary>
		/// <param name="Lines">The lines, as they are shown.</param>
		/// <param name="Term">The term.</param>
		/// <returns>The matches in the order of the text, at most <see cref="MaxMatches"/>.</returns>
		public static IReadOnlyList<XmlLineMatch> FindLines(IReadOnlyList<string> Lines, string Term)
		{
			List<XmlLineMatch> Matches = [];
			string Trimmed = Term.Trim();

			if (Trimmed.Length == 0)
				return Matches;

			for (int i = 0; i < Lines.Count && Matches.Count < MaxMatches; i++)
			{
				string Line = Lines[i];
				int Start = Line.IndexOf(Trimmed, StringComparison.OrdinalIgnoreCase);

				while (Start >= 0 && Matches.Count < MaxMatches)
				{
					Matches.Add(new XmlLineMatch(i + 1, Start, Trimmed.Length));
					Start = Line.IndexOf(Trimmed, Start + Trimmed.Length, StringComparison.OrdinalIgnoreCase);
				}
			}

			return Matches;
		}

		/// <summary>
		/// Checks if a text has a term, without regard to case.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Term">The term.</param>
		/// <returns>If the text has the term.</returns>
		public static bool Has(string Text, string Term)
		{
			return Text.Contains(Term, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Adds the matches of a level, then of the levels its rows open.
		/// </summary>
		/// <param name="Level">The level.</param>
		/// <param name="Term">The term.</param>
		/// <param name="Matches">The matches so far.</param>
		private static void Visit(XmlLevel Level, string Term, List<XmlSearchMatch> Matches)
		{
			foreach (XmlValue Value in Level.Values)
			{
				if (Matches.Count >= MaxMatches)
					return;

				if (Has(Value.Label, Term) || Has(Value.Text, Term))
					Matches.Add(new XmlSearchMatch(Level, Value.Label, Value.Text, Value, null));
			}

			List<XmlPart> Rows = [.. Level.Parts];
			foreach (XmlGroup Group in Level.Groups)
				Rows.AddRange(Group.Parts);

			foreach (XmlPart Part in Rows)
			{
				if (Matches.Count >= MaxMatches)
					return;

				if (!Part.ShowsPreviewAsName && Has(Part.Name, Term))
					Matches.Add(new XmlSearchMatch(Level, Part.Name, Part.Preview, null, Part));
			}

			foreach (XmlPart Part in Rows)
				Visit(Part.Target, Term, Matches);
		}
	}
}
