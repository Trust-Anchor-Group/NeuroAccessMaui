namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// How a step of <see cref="PasswordRotation"/> ended.
	/// </summary>
	public enum PasswordRotationOutcome
	{
		/// <summary>
		/// The profile did not ask for a new password.
		/// </summary>
		NotNeeded,

		/// <summary>
		/// The server took the new password, and the profile holds it.
		/// </summary>
		Changed,

		/// <summary>
		/// The server refused the new password and still uses the earlier one. A retry follows.
		/// </summary>
		Refused,

		/// <summary>
		/// The client was not logged in, so nothing was sent. A retry follows.
		/// </summary>
		NotConnected,

		/// <summary>
		/// The answer was lost. The new password is kept as a candidate until the next login shows which one the server uses.
		/// </summary>
		AnswerLost,

		/// <summary>
		/// An earlier change is still unsettled, so no new one was sent. The next login settles it.
		/// </summary>
		Unsettled,

		/// <summary>
		/// An earlier change was refused or lost its answer, so this login does not send one. The retry timer does.
		/// </summary>
		Postponed,

		/// <summary>
		/// Something failed before the server could answer, for example saving the profile. A retry follows.
		/// </summary>
		Failed,

		/// <summary>
		/// A login with the stored password worked, so the server never took the candidate, and it was dropped.
		/// </summary>
		CandidateDropped,

		/// <summary>
		/// The server refused the stored password, so it took the candidate, which the profile now holds.
		/// </summary>
		CandidateTaken
	}
}
