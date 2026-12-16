namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Which ID the user goes back to after stopping a Personal ID. Decided by <see cref="OwnIdLifecycleRules.FallbackFrom"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum FallbackOutcome
	{
		/// <summary>
		/// There is no ID to go back to, so the user confirms the phone number and email address to get a new basic ID.
		/// </summary>
		None,

		/// <summary>
		/// The user goes back to an ID that was checked now.
		/// </summary>
		Usable,

		/// <summary>
		/// An ID could not be checked now, so nothing is changed and the user tries again.
		/// </summary>
		Unknown
	}
}
