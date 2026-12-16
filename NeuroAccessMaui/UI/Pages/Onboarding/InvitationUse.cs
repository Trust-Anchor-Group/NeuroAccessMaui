namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// What the welcome step does with an invitation it has read.
	/// </summary>
	public enum InvitationUse
	{
		/// <summary>
		/// The invitation is used once the user agrees: it chooses the provider, and for a move from an old phone brings the
		/// account.
		/// </summary>
		Apply,

		/// <summary>
		/// The invitation moves an account from an old phone, and that account replaces the account an unfinished sign-up
		/// made on this phone, once the user agrees.
		/// </summary>
		ReplaceAccount,

		/// <summary>
		/// The invitation only chooses a provider, and an unfinished sign-up made an account with nothing approved. The user is
		/// offered to start over with that provider, which sets the unfinished sign-up aside.
		/// </summary>
		StartOver,

		/// <summary>
		/// The invitation is refused and nothing of it is applied.
		/// </summary>
		Refuse
	}
}
