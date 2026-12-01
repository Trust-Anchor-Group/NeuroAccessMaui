namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// What the check of the server's answer to a change of one of the user's IDs found, such as a stop or a misuse report.
	/// Decided by <see cref="OwnIdRules.AnswerCheckOf"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum AnswerCheck
	{
		/// <summary>
		/// The answer is the ID asked about, in a state the change leads to, and its signatures check out now.
		/// </summary>
		Accepted,

		/// <summary>
		/// The answer is the ID asked about, in a state the change leads to, but its signatures could not be checked, also
		/// after trying again, for example when its provider did not answer.
		/// </summary>
		Unverified,

		/// <summary>
		/// The answer is not the ID asked about, not in a state the change leads to, or its signatures don't check out.
		/// </summary>
		Refused
	}
}
