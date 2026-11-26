using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// Gives the account a new random password, one change at a time, so that the profile always ends up with a password the
	/// server accepts.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can run it with fakes.</para>
	/// <para>A new password is saved in the profile as a candidate before it is sent. If the answer is lost, the server may use
	/// either password, so no other change is sent until a login settles it: a login with the stored password shows that the
	/// server never took the candidate, and a refused login shows that it did. A change sent just after a login can still reach
	/// the server after that login, so a login settles only a candidate sent on an earlier connection. Logins are counted for
	/// this: a change notes how many logins came before it, and a login settles it once another login lies between them.</para>
	/// <para>A refused change makes the client reconnect, so after a refusal or a lost answer only the retry timer tries again.
	/// Each failed attempt doubles the wait before the next one, up to 32 times the first.</para>
	/// </remarks>
	public sealed class PasswordRotation : IDisposable
	{
		private const int maxRetryFactor = 32;

		private readonly IPasswordRotationHost host;
		private readonly TimeSpan answerLimit;
		private readonly TimeSpan retryDelay;
		private readonly SemaphoreSlim gate = new(1, 1);
		private long logins;
		private long candidateSentAfter = -1;
		private int retryFactor = 1;
		private bool retryOnly;

		/// <summary>
		/// Creates the routine.
		/// </summary>
		/// <param name="Host">The profile, the connection, the retry timer and the log.</param>
		/// <param name="AnswerLimit">How long to wait for the server's answer before treating it as lost.</param>
		/// <param name="RetryDelay">The wait before the first retry.</param>
		public PasswordRotation(IPasswordRotationHost Host, TimeSpan AnswerLimit, TimeSpan RetryDelay)
		{
			this.host = Host;
			this.answerLimit = AnswerLimit;
			this.retryDelay = RetryDelay;
		}

		/// <summary>
		/// Releases the lock that keeps changes one at a time.
		/// </summary>
		public void Dispose()
		{
			this.gate.Dispose();
		}

		/// <summary>
		/// Changes the password after a login, if the profile asks for a new one.
		/// </summary>
		/// <param name="Cancel">Stops waiting when the app stops.</param>
		/// <returns>How the step ended.</returns>
		public Task<PasswordRotationOutcome> RotateIfNeededAsync(CancellationToken Cancel) => this.RunAsync(false, false, Cancel);

		/// <summary>
		/// Changes the password when the retry timer fires, if the profile asks for a new one.
		/// </summary>
		/// <param name="Cancel">Stops waiting when the app stops.</param>
		/// <returns>How the step ended.</returns>
		public Task<PasswordRotationOutcome> RetryAsync(CancellationToken Cancel) => this.RunAsync(false, true, Cancel);

		/// <summary>
		/// Changes the password whether or not the profile asks for a new one, for example when the user changes the PIN.
		/// </summary>
		/// <param name="Cancel">Stops waiting when the app stops.</param>
		/// <returns>How the step ended.</returns>
		public Task<PasswordRotationOutcome> RotateAsync(CancellationToken Cancel) => this.RunAsync(true, false, Cancel);

		/// <summary>
		/// Settles a candidate after a login with the stored password worked: the server never took it, so it is dropped.
		/// </summary>
		/// <remarks>
		/// Call it when a login completes, before anything else is awaited: the login is counted before the first await.
		/// </remarks>
		/// <param name="Cancel">Stops waiting when the app stops.</param>
		/// <returns><see cref="PasswordRotationOutcome.CandidateDropped"/>; <see cref="PasswordRotationOutcome.Unsettled"/> if the
		/// candidate is kept because it may have been sent after this login; or <see cref="PasswordRotationOutcome.NotNeeded"/> if
		/// there is no candidate.</returns>
		public async Task<PasswordRotationOutcome> LoggedInAsync(CancellationToken Cancel)
		{
			long Login = Interlocked.Increment(ref this.logins);

			await this.gate.WaitAsync(Cancel);
			try
			{
				if (this.host.Candidate is null)
					return PasswordRotationOutcome.NotNeeded;

				// The change went out on the connection of login number candidateSentAfter, or of the next one if that login was
				// not counted yet. Only a change sent on an earlier connection than this login's is settled by it.
				if (this.candidateSentAfter > Login - 2)
					return PasswordRotationOutcome.Unsettled;

				this.host.SetState(null, true);
				string SaveError = await this.TrySaveAsync();
				this.host.Report(PasswordRotationOutcome.CandidateDropped, SaveError);
				return PasswordRotationOutcome.CandidateDropped;
			}
			finally
			{
				this.gate.Release();
			}
		}

		/// <summary>
		/// Settles a candidate after the server refused the stored password: the server took the candidate, so the profile
		/// adopts it and the client logs in with it.
		/// </summary>
		/// <param name="Cancel">Stops waiting when the app stops.</param>
		/// <returns><see cref="PasswordRotationOutcome.CandidateTaken"/>; <see cref="PasswordRotationOutcome.Unsettled"/> if the
		/// refusal can't be explained by the candidate; or <see cref="PasswordRotationOutcome.NotNeeded"/> if there is no
		/// candidate.</returns>
		public async Task<PasswordRotationOutcome> LoginRefusedAsync(CancellationToken Cancel)
		{
			long Logins = Interlocked.Read(ref this.logins);

			await this.gate.WaitAsync(Cancel);
			try
			{
				string? Candidate = this.host.Candidate;
				if (Candidate is null)
					return PasswordRotationOutcome.NotNeeded;

				// A login that worked after the refusal shows that the stored password still works, and a change sent after the
				// refusal can't be what made the server refuse it.
				if (Interlocked.Read(ref this.logins) != Logins || this.candidateSentAfter > Logins)
					return PasswordRotationOutcome.Unsettled;

				this.host.Adopt(Candidate);
				string SaveError = await this.TrySaveAsync();
				this.ResetRetry();
				this.host.Reconnect();
				this.host.Report(PasswordRotationOutcome.CandidateTaken, SaveError);
				return PasswordRotationOutcome.CandidateTaken;
			}
			finally
			{
				this.gate.Release();
			}
		}

		private async Task<PasswordRotationOutcome> RunAsync(bool Asked, bool IsRetry, CancellationToken Cancel)
		{
			await this.gate.WaitAsync(Cancel);
			try
			{
				return await this.RunLockedAsync(Asked, IsRetry, Cancel);
			}
			catch (Exception Ex) when (Ex is not OperationCanceledException)
			{
				this.ScheduleRetry();
				this.NoteFailure();
				this.host.Report(PasswordRotationOutcome.Failed, Describe(Ex));
				return PasswordRotationOutcome.Failed;
			}
			finally
			{
				this.gate.Release();
			}
		}

		private async Task<PasswordRotationOutcome> RunLockedAsync(bool Asked, bool IsRetry, CancellationToken Cancel)
		{
			if (this.host.Candidate is not null)
			{
				// Either password may be the one the server uses. A new login shows which, so nothing is sent until then.
				if (this.host.IsConnected)
					this.host.Reconnect();

				this.ScheduleRetry();
				return PasswordRotationOutcome.Unsettled;
			}

			if (!Asked && !this.host.IsNeeded)
			{
				this.ResetRetry();
				return PasswordRotationOutcome.NotNeeded;
			}

			if (!Asked && !IsRetry && this.retryOnly)
			{
				// A refused change makes the client reconnect, so trying again at every login could repeat it without a pause.
				// Building the client again cancels the retry, so it is scheduled anew.
				this.ScheduleRetry();
				return PasswordRotationOutcome.Postponed;
			}

			if (!this.host.IsConnected)
			{
				await this.MarkNeededAsync();
				this.ScheduleRetry();
				this.NoteFailure();
				return PasswordRotationOutcome.NotConnected;
			}

			string Password = this.host.CreatePassword();
			this.host.SetState(Password, true);
			try
			{
				// Saved before it is sent, so that a lost answer or a stop of the app can't lose a password the server took.
				await this.host.SaveAsync();
			}
			catch (Exception Ex) when (Ex is not OperationCanceledException)
			{
				this.host.SetState(null, true);
				this.ScheduleRetry();
				this.NoteFailure();
				this.host.Report(PasswordRotationOutcome.Failed, "The new password could not be saved, so it was not sent. " + Describe(Ex));
				return PasswordRotationOutcome.Failed;
			}

			this.candidateSentAfter = Interlocked.Read(ref this.logins);

			PasswordChangeResult Result;
			try
			{
				Result = await this.host.SendAsync(Password).WaitAsync(this.answerLimit, Cancel);
			}
			catch (TimeoutException)
			{
				Result = new PasswordChangeResult(PasswordChangeAnswer.Unknown, "No answer within " +
					this.answerLimit.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s.");
			}
			catch (Exception Ex) when (Ex is not OperationCanceledException)
			{
				Result = new PasswordChangeResult(PasswordChangeAnswer.Unknown, Describe(Ex));
			}

			// Changing the account clears the candidate, so this tells if the profile still holds the account the change was for.
			bool StillCandidate = string.Equals(this.host.Candidate, Password, StringComparison.Ordinal);

			switch (Result.Answer)
			{
				case PasswordChangeAnswer.Accepted:
					if (!StillCandidate)
					{
						this.host.Report(PasswordRotationOutcome.Failed, "The account in the profile changed before the answer came.");
						return PasswordRotationOutcome.Failed;
					}

					this.host.Adopt(Password);
					string AdoptSaveError = await this.TrySaveAsync();
					this.ResetRetry();

					// The client would log in again with the earlier password, so it is built again with the new one.
					this.host.Reconnect();
					this.host.Report(PasswordRotationOutcome.Changed, AdoptSaveError);
					return PasswordRotationOutcome.Changed;

				case PasswordChangeAnswer.Refused:
				case PasswordChangeAnswer.NotSent:
					string DropSaveError = string.Empty;
					if (StillCandidate)
					{
						this.host.SetState(null, true);
						DropSaveError = await this.TrySaveAsync();
					}

					this.ScheduleRetry();
					this.NoteFailure();

					if (Result.Answer == PasswordChangeAnswer.NotSent)
						return PasswordRotationOutcome.NotConnected;

					this.retryOnly = true;
					this.host.Report(PasswordRotationOutcome.Refused, Join(Result.Reason, DropSaveError));
					return PasswordRotationOutcome.Refused;

				default:
					this.retryOnly = true;
					if (StillCandidate && this.host.IsConnected)
						this.host.Reconnect();

					this.ScheduleRetry();
					this.NoteFailure();
					this.host.Report(PasswordRotationOutcome.AnswerLost, Result.Reason);
					return PasswordRotationOutcome.AnswerLost;
			}
		}

		private async Task MarkNeededAsync()
		{
			if (this.host.IsNeeded)
				return;

			this.host.SetState(null, true);
			await this.TrySaveAsync();
		}

		private async Task<string> TrySaveAsync()
		{
			try
			{
				await this.host.SaveAsync();
				return string.Empty;
			}
			catch (Exception Ex) when (Ex is not OperationCanceledException)
			{
				// The profile stays marked as changed, so a later save writes it.
				return "The profile could not be saved yet. " + Describe(Ex);
			}
		}

		private void ScheduleRetry()
		{
			this.host.ScheduleRetry(this.retryDelay * this.retryFactor);
		}

		private void NoteFailure()
		{
			this.retryFactor = Math.Min(this.retryFactor * 2, maxRetryFactor);
		}

		private void ResetRetry()
		{
			this.retryFactor = 1;
			this.retryOnly = false;
			this.host.CancelRetry();
		}

		private static string Describe(Exception Ex)
		{
			return Ex.GetType().Name + ": " + Ex.Message;
		}

		private static string Join(string First, string Second)
		{
			if (string.IsNullOrEmpty(First))
				return Second;
			else if (string.IsNullOrEmpty(Second))
				return First;
			else
				return First + " " + Second;
		}
	}
}
