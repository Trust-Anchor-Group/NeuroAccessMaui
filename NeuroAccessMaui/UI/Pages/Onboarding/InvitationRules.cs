namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides what the welcome step does with an invitation, from what it brings and what the profile already holds.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can link it.</para>
	/// <para>Without an account, any valid invitation is used. Once an unfinished sign-up has made an account, the provider
	/// is where that account is, so an invitation that only chooses a provider is refused; one that moves an account from
	/// an old phone is used, and its account replaces the one on this phone. Once the profile holds an approved ID, no
	/// invitation is used here.</para>
	/// </remarks>
	public static class InvitationRules
	{
		/// <summary>
		/// Decides what is done with an invitation.
		/// </summary>
		/// <param name="IsTransfer">If the invitation moves an account from an old phone.</param>
		/// <param name="HasAccount">If the profile already has an account.</param>
		/// <param name="HasApprovedIdentity">If the profile holds an approved ID.</param>
		/// <returns>What is done with the invitation.</returns>
		public static InvitationUse Decide(bool IsTransfer, bool HasAccount, bool HasApprovedIdentity)
		{
			if (HasApprovedIdentity)
				return InvitationUse.Refuse;

			if (!HasAccount)
				return InvitationUse.Apply;

			return IsTransfer ? InvitationUse.ReplaceAccount : InvitationUse.Refuse;
		}
	}
}
