namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// Tells what the language of a code block in markdown stands for.
	/// </summary>
	public static class MarkdownCodeLanguages
	{
		private const string layout = "layout";

		/// <summary>
		/// Checks if a code block holds a two-dimensional layout, a picture described in XML, which a server normally draws
		/// before it sends the text. The language is <c>layout</c>, optionally followed by a colon and a title. As on the
		/// server, only the part before the colon counts, without spaces around it.
		/// </summary>
		/// <param name="Language">The code block's language, if any.</param>
		/// <returns>If the code block holds a layout.</returns>
		public static bool IsLayout(string? Language)
		{
			if (string.IsNullOrEmpty(Language))
				return false;

			int Colon = Language.IndexOf(':');
			string Name = (Colon < 0 ? Language : Language[..Colon]).Trim();

			return string.Equals(Name, layout, StringComparison.OrdinalIgnoreCase);
		}
	}
}
