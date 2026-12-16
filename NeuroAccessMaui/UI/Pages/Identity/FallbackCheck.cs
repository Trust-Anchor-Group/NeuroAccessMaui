namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// What the check of an ID the user may go back to after stopping a Personal ID found. Decided by
	/// <see cref="OwnIdLifecycleRules.CheckOf"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum FallbackCheck
	{
		/// <summary>
		/// The ID can be used: it holds the user's address, its signatures check out now, the copy is approved and valid now,
		/// and the phone can sign with it.
		/// </summary>
		Usable,

		/// <summary>
		/// The ID can't be used, for a reason that won't change by trying again: it holds another address, its signatures
		/// don't check out, or the copy is not approved and valid now.
		/// </summary>
		Refused,

		/// <summary>
		/// The ID is not known to be usable: it could not be checked now, for example when its provider did not answer, or it
		/// is the user's own and valid now but the phone can't sign with it, so it may still be the ID the server uses.
		/// </summary>
		Unknown
	}
}
