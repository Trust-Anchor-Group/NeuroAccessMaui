namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides what the welcome step does with an invitation, from what it brings and what the profile already holds.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can link it.</para>
	/// <para>Without an account, any valid invitation is used. Once an unfinished sign-up has made an account, an invitation
	/// that moves an account from an old phone is used, and its account replaces the one on this phone; one that only
	/// chooses a provider offers to start over with that provider, which sets the unfinished sign-up aside. Once the profile
	/// holds an approved ID, no invitation is used here. The welcome step decides again, on the profile as it is then,
	/// after the user agrees and before anything is applied.</para>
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

			return IsTransfer ? InvitationUse.ReplaceAccount : InvitationUse.StartOver;
		}

		/// <summary>
		/// Gets if the phone number on file is forgotten after an account was moved here from an old phone. It is once the move
		/// is done: a number on file was confirmed for the sign-up the move set aside, whether or not that sign-up had made an
		/// account yet, so the phone step starts empty rather than locking that number for the moved account.
		/// </summary>
		/// <param name="Outcome">How the move ended.</param>
		/// <returns>If the number is forgotten.</returns>
		public static bool ForgetsPhoneAfterMove(AccountMoveOutcome Outcome)
		{
			return Outcome is AccountMoveOutcome.Moved or AccountMoveOutcome.MovedCleanupFailed;
		}
	}
}
