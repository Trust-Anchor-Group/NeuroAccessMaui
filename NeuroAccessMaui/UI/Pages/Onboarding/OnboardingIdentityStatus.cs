namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Where the identity in the user's profile stands, as far as onboarding needs to know.
	/// </summary>
	public enum OnboardingIdentityStatus
	{
		/// <summary>
		/// The profile has no identity.
		/// </summary>
		None,

		/// <summary>
		/// The identity has been applied for and waits for the provider to approve it.
		/// </summary>
		Pending,

		/// <summary>
		/// The identity is approved.
		/// </summary>
		Approved,

		/// <summary>
		/// The identity is in another state, such as rejected or obsoleted, and is of no use to onboarding.
		/// </summary>
		Other
	}
}
