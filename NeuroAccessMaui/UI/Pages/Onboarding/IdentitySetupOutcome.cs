namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// How an attempt to set up the basic ID ended.
	/// </summary>
	public enum IdentitySetupOutcome
	{
		/// <summary>
		/// An application was marked ready for approval and kept in the profile.
		/// </summary>
		Sent,

		/// <summary>
		/// The application sent before was approved meanwhile, and was kept in the profile as it is.
		/// </summary>
		TakenIn,

		/// <summary>
		/// The profile already holds an identity, as when the provider's answer arrived another way. It was left as it is.
		/// </summary>
		InProfile,

		/// <summary>
		/// The step no longer shows, so nothing more was sent.
		/// </summary>
		Stopped,

		/// <summary>
		/// No application could be sent in time.
		/// </summary>
		TimedOut
	}
}
