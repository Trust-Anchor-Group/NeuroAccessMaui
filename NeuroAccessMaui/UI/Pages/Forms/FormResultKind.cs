namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// What the form page does after a send.
	/// </summary>
	public enum FormResultKind
	{
		/// <summary>
		/// The page closes and shows the header's done toast, if any.
		/// </summary>
		Done,

		/// <summary>
		/// The page stays, reads the form again, shows it with a success banner and clears the changed marks.
		/// </summary>
		DoneAndReload,

		/// <summary>
		/// The page shows the next form in place of this one.
		/// </summary>
		NextForm,

		/// <summary>
		/// The page stays with a banner, field errors, and a way to try again or continue elsewhere. The user's values and
		/// changed marks are kept.
		/// </summary>
		Stay
	}
}
