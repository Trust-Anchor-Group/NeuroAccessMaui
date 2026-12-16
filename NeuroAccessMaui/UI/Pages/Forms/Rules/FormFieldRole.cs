namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// The part a field plays in a form, for deciding what goes back when it is sent.
	/// </summary>
	public enum FormFieldRole
	{
		/// <summary>
		/// An answer the user can see and, unless it is read-only, change.
		/// </summary>
		Editable,

		/// <summary>
		/// A hidden field: never shown, never changed, and always sent back as it came.
		/// </summary>
		Hidden,

		/// <summary>
		/// Fixed text, which isn't an answer.
		/// </summary>
		Fixed,

		/// <summary>
		/// An image, which isn't an answer.
		/// </summary>
		Media
	}
}
