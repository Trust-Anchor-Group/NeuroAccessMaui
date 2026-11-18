namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The theme keys of each <see cref="Tint"/>, so controls can follow the theme and operator branding with dynamic
	/// resources.
	/// </summary>
	public static class TintKeys
	{
		/// <summary>
		/// The theme key of a tint's background colour.
		/// </summary>
		/// <param name="Value">The tint.</param>
		/// <returns>The key, such as <c>TintTealbgWL</c>.</returns>
		public static string Background(Tint Value)
		{
			return "Tint" + Value.ToString() + "bgWL";
		}

		/// <summary>
		/// The theme key of the colour of text and icons on a tint's background.
		/// </summary>
		/// <param name="Value">The tint.</param>
		/// <returns>The key, such as <c>TintTealContentWL</c>.</returns>
		public static string Content(Tint Value)
		{
			return "Tint" + Value.ToString() + "ContentWL";
		}
	}
}
