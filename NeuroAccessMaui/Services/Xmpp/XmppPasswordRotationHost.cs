using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NeuroAccessMaui.Services.Tag;

namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// Connects <see cref="PasswordRotation"/> to the profile, the XMPP client, the retry timer and the log.
	/// </summary>
	/// <param name="Service">The XMPP service whose client sends the change.</param>
	internal sealed class XmppPasswordRotationHost(XmppService Service) : IPasswordRotationHost
	{
		private readonly XmppService service = Service;

		/// <inheritdoc/>
		public bool IsConnected => this.service.IsLoggedIn;

		/// <inheritdoc/>
		public bool IsNeeded => ServiceRef.TagProfile.GetXmppPasswordNeedsUpdating();

		/// <inheritdoc/>
		public string? Candidate => ServiceRef.TagProfile.XmppPasswordCandidate;

		/// <inheritdoc/>
		public string CreatePassword() => ServiceRef.CryptoService.CreateRandomPassword();

		/// <inheritdoc/>
		public void SetState(string? Candidate, bool Needed)
		{
			ITagProfile Profile = ServiceRef.TagProfile;
			Profile.SetXmppPasswordCandidate(Candidate);
			Profile.SetXmppPasswordNeedsUpdating(Needed);
		}

		/// <inheritdoc/>
		public void Adopt(string Password)
		{
			ITagProfile Profile = ServiceRef.TagProfile;
			string? Account = Profile.Account;
			if (string.IsNullOrEmpty(Account))
				throw new InvalidOperationException("The profile holds no account.");

			Profile.SetAccount(Account, Password, string.Empty);
			Profile.SetXmppPasswordCandidate(null);
			Profile.SetXmppPasswordNeedsUpdating(false);
		}

		/// <inheritdoc/>
		public async Task SaveAsync()
		{
			App? Current = App.Current;
			if (Current is null)
				throw new InvalidOperationException("The app is not running.");

			await Current.ForceSaveAsync();
		}

		/// <inheritdoc/>
		public Task<PasswordChangeResult> SendAsync(string Password) => this.service.SendPasswordChangeAsync(Password);

		/// <inheritdoc/>
		public void ScheduleRetry(TimeSpan Delay) => this.service.SchedulePasswordRetry(Delay);

		/// <inheritdoc/>
		public void CancelRetry() => this.service.CancelPasswordRetry();

		/// <inheritdoc/>
		public void Reconnect() => this.service.RebuildClient();

		/// <inheritdoc/>
		public void Report(PasswordRotationOutcome Outcome, string Reason)
		{
			KeyValuePair<string, object?>[] Tags =
			[
				new KeyValuePair<string, object?>(nameof(Outcome), Outcome.ToString()),
				new KeyValuePair<string, object?>(nameof(Reason), Reason)
			];

			switch (Outcome)
			{
				case PasswordRotationOutcome.Changed:
					if (string.IsNullOrEmpty(Reason))
						ServiceRef.LogService.LogInformational("The account's password was changed.", Tags);
					else
						ServiceRef.LogService.LogWarning("The account's password was changed, but the profile could not be saved yet.", Tags);
					break;

				case PasswordRotationOutcome.CandidateDropped:
					ServiceRef.LogService.LogInformational("A login with the stored password worked, so the unconfirmed new password was dropped.", Tags);
					break;

				case PasswordRotationOutcome.CandidateTaken:
					ServiceRef.LogService.LogInformational("The server refused the stored password, so the profile now holds the unconfirmed new password.", Tags);
					break;

				case PasswordRotationOutcome.Refused:
					ServiceRef.LogService.LogWarning("The server refused to change the account's password.", Tags);
					break;

				case PasswordRotationOutcome.AnswerLost:
					ServiceRef.LogService.LogWarning("No answer came to a change of the account's password. The next login shows which password the server uses.", Tags);
					break;

				case PasswordRotationOutcome.Failed:
					ServiceRef.LogService.LogWarning("Changing the account's password failed.", Tags);
					break;

				default:
					// Steps that sent nothing are not logged, so that retries while offline don't fill the log.
					break;
			}
		}
	}
}
