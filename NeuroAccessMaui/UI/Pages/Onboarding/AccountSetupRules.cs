namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides which state the step that sets up the basic ID shows, and when the user can try again.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. A problem comes first, then being offline, then waiting for the
	/// provider, then taking longer than usual.
	/// </remarks>
	public static class AccountSetupRules
	{
		/// <summary>
		/// The seconds after which setting up counts as taking longer than usual.
		/// </summary>
		public const int SlowAfterSeconds = 30;

		/// <summary>
		/// Gets the state to show.
		/// </summary>
		/// <param name="HasFailed">If the application could not be sent, or the provider turned it down.</param>
		/// <param name="IsOnline">If the phone is online.</param>
		/// <param name="IsWaitingForApproval">If the application is sent and waits for the provider.</param>
		/// <param name="IsTakingLong">If <see cref="SlowAfterSeconds"/> have passed without the application being sent.</param>
		/// <returns>The state.</returns>
		public static AccountSetupState StateOf(bool HasFailed, bool IsOnline, bool IsWaitingForApproval, bool IsTakingLong)
		{
			if (HasFailed)
				return AccountSetupState.Failed;

			if (!IsOnline)
				return AccountSetupState.Offline;

			if (IsWaitingForApproval)
				return AccountSetupState.Waiting;

			return IsTakingLong ? AccountSetupState.Slow : AccountSetupState.Working;
		}

		/// <summary>
		/// Gets if the user is offered to try again. While the app works on it, or the provider checks the application, there
		/// is nothing to try again.
		/// </summary>
		/// <param name="State">The state shown.</param>
		/// <returns>If Try again is shown.</returns>
		public static bool CanRetry(AccountSetupState State)
		{
			return State is AccountSetupState.Slow or AccountSetupState.Offline or AccountSetupState.Failed;
		}

		/// <summary>
		/// Gets if the spinner is shown: while the app works on it, also when it takes longer than usual.
		/// </summary>
		/// <param name="State">The state shown.</param>
		/// <returns>If the spinner shows.</returns>
		public static bool ShowsProgress(AccountSetupState State)
		{
			return State is AccountSetupState.Working or AccountSetupState.Slow;
		}
	}
}
