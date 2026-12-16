namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// What the step that sets up the basic ID does with an application it sent before.
	/// </summary>
	public enum IdentityContinuation
	{
		/// <summary>
		/// The application still waits: it is marked ready for approval again.
		/// </summary>
		Continue,

		/// <summary>
		/// The provider approved the application meanwhile: it is taken in as it is, without marking it ready again.
		/// </summary>
		TakeIn,

		/// <summary>
		/// The application can't be used: a new one is sent, with new keys.
		/// </summary>
		ApplyAgain
	}
}
