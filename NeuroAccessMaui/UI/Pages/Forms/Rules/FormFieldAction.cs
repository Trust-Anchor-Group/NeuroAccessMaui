namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// What the page does with a field just before the form is sent.
	/// </summary>
	public enum FormFieldAction
	{
		/// <summary>
		/// The field goes back as the form serializes it, with the values it came with.
		/// </summary>
		Leave,

		/// <summary>
		/// The field gets the user's values and goes back with them.
		/// </summary>
		Send,

		/// <summary>
		/// The field is left out of what is sent.
		/// </summary>
		Exclude,

		/// <summary>
		/// A hidden field the form would leave out, because it is marked read-only or uncertain, is replaced by a plain copy
		/// with the values it came with, so it still goes back unchanged.
		/// </summary>
		RestoreHidden
	}
}
