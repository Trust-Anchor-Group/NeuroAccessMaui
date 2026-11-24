namespace NeuroAccessMaui.UI.Pages.Things.ControlForm
{
	/// <summary>
	/// What came of the changes the user sent from a thing's control form.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ThingControlOutcomeKind
	{
		/// <summary>
		/// Every change was applied. The form is read back from the thing, and the page says so in its own words.
		/// </summary>
		Applied,

		/// <summary>
		/// The owner allowed only some of the changes, or none of them.
		/// </summary>
		Partial,

		/// <summary>
		/// The thing refused a value. Changes before it may already be applied.
		/// </summary>
		NotAccepted,

		/// <summary>
		/// The user may not change the thing.
		/// </summary>
		Forbidden,

		/// <summary>
		/// The thing could not be reached. The user can try again.
		/// </summary>
		Unreachable,

		/// <summary>
		/// The thing no longer has the node or a parameter of the form, so the form is out of date. Sending it again can't help,
		/// so the user is asked to open the controls again.
		/// </summary>
		OutOfDate,

		/// <summary>
		/// The thing failed in another way. Some changes may already be applied, and the user can try again.
		/// </summary>
		Failed
	}
}
