using System;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// What <see cref="PasswordRotation"/> needs from the app: the profile, the connection, the retry timer and the log.
	/// </summary>
	public interface IPasswordRotationHost
	{
		/// <summary>
		/// If the client is logged in, so a request can be sent.
		/// </summary>
		bool IsConnected { get; }

		/// <summary>
		/// If the profile asks for a new password.
		/// </summary>
		bool IsNeeded { get; }

		/// <summary>
		/// A new password that was sent, or is about to be sent, before the server's answer settled it, or null.
		/// </summary>
		string? Candidate { get; }

		/// <summary>
		/// Creates a new random password.
		/// </summary>
		/// <returns>The password.</returns>
		string CreatePassword();

		/// <summary>
		/// Sets the candidate and if a new password is needed, in the profile in memory.
		/// </summary>
		/// <param name="Candidate">The candidate, or null.</param>
		/// <param name="Needed">If a new password is needed.</param>
		void SetState(string? Candidate, bool Needed);

		/// <summary>
		/// Makes a password the account's stored password in the profile in memory, drops the candidate, and marks that no new
		/// password is needed.
		/// </summary>
		/// <param name="Password">The password the server uses.</param>
		void Adopt(string Password);

		/// <summary>
		/// Saves the profile.
		/// </summary>
		/// <exception cref="Exception">If the profile could not be saved.</exception>
		Task SaveAsync();

		/// <summary>
		/// Asks the server to change the account's password.
		/// </summary>
		/// <param name="Password">The new password.</param>
		/// <returns>The server's answer. The task may never end if the answer is lost.</returns>
		Task<PasswordChangeResult> SendAsync(string Password);

		/// <summary>
		/// Runs <see cref="PasswordRotation.RetryAsync"/> once after a while, replacing a retry already scheduled.
		/// </summary>
		/// <param name="Delay">How long to wait.</param>
		void ScheduleRetry(TimeSpan Delay);

		/// <summary>
		/// Cancels a scheduled retry.
		/// </summary>
		void CancelRetry();

		/// <summary>
		/// Builds the client again with the profile's stored password, without waiting, so that it logs in anew.
		/// </summary>
		void Reconnect();

		/// <summary>
		/// Writes an outcome to the log.
		/// </summary>
		/// <param name="Outcome">How the step ended.</param>
		/// <param name="Reason">The error behind it, or an empty string. It never holds a password.</param>
		void Report(PasswordRotationOutcome Outcome, string Reason);
	}
}
