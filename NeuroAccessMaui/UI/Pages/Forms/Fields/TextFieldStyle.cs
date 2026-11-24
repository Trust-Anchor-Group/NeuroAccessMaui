namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// What a one-line text answer holds, which decides its keyboard and buttons.
	/// </summary>
	public enum TextFieldStyle
	{
		/// <summary>
		/// Any text.
		/// </summary>
		Plain,

		/// <summary>
		/// A web address.
		/// </summary>
		Web,

		/// <summary>
		/// A secret, typed masked, with a button that shows it.
		/// </summary>
		Secret,

		/// <summary>
		/// A chat address, with a button that picks a contact.
		/// </summary>
		ChatAddress
	}
}
