namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// What reading the ID to go back to again from its provider found, right before the phone takes it into use after a
	/// Personal ID was stopped. Decided by <see cref="OwnIdLifecycleRules.FreshReadOf"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum FreshFallbackRead
	{
		/// <summary>
		/// The provider's own copy, with signatures that check out, is the user's, approved and valid now, so it is taken into
		/// use.
		/// </summary>
		Usable,

		/// <summary>
		/// The provider answered that the ID is gone, gave a copy of it that says it has ended or expired, checked or not, or
		/// gave an authentic copy that can't be used otherwise, so the user gets a new basic ID.
		/// </summary>
		Refused,

		/// <summary>
		/// The ID could not be read, or the answer could not be checked, for example when offline or when the provider did not
		/// answer in time. The read is tried again, and then the copy checked just before the stop is used.
		/// </summary>
		NotRead
	}
}
