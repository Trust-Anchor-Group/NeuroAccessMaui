using System;
using System.Threading.Tasks;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Sends the application for the basic ID, and keeps track of it between attempts: whether keys were made for it, and
	/// which application was sent, so a lost answer neither sends a second application nor replaces one that was approved
	/// meanwhile.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can run it with fakes.</para>
	/// <para>Each round of an attempt first stops when the profile already holds an identity, as when the provider's
	/// answer arrived another way, and when the step no longer shows. It then reads the application it sent before, if any,
	/// and <see cref="IdentityContinuationRules"/> decides: an approved one is taken in without marking it ready again, a
	/// waiting one is marked ready again, and anything else is replaced by a new application with new keys. Without an
	/// earlier application it applies, with new keys the first time in a visit, and marks the application ready. An
	/// application is kept in the profile only while the profile holds none, and nothing is ever removed from the profile
	/// here.</para>
	/// </remarks>
	public sealed class IdentitySetupRunner
	{
		private bool keysMade;
		private string? sentId;

		/// <summary>
		/// The identifier of the application sent and not yet in the profile, or null.
		/// </summary>
		public string? SentApplicationId => this.sentId;

		/// <summary>
		/// What went wrong last in the latest attempt, as the error's type and message, or an empty string.
		/// </summary>
		public string LastError { get; private set; } = string.Empty;

		/// <summary>
		/// Starts a visit of the step: its first new application gets new keys. An application sent before and not yet in the
		/// profile is still looked at first, so one approved meanwhile is not replaced.
		/// </summary>
		public void StartVisit()
		{
			this.keysMade = false;
		}

		/// <summary>
		/// Forgets the application sent before, once the provider turned it down, and starts a visit.
		/// </summary>
		public void Forget()
		{
			this.sentId = null;
			this.StartVisit();
		}

		/// <summary>
		/// Sends the application, or uses the one sent before, until it is in the profile, the step no longer shows, or the
		/// time is up.
		/// </summary>
		/// <param name="Host">The profile, the step and the provider.</param>
		/// <param name="Scenario">The onboarding scenario.</param>
		/// <param name="Confirmed">The phone number, email address and country just confirmed, as the application carries them.</param>
		/// <param name="PauseAsync">Waits between rounds; returns false when the time is up.</param>
		/// <returns>How the attempt ended.</returns>
		public async Task<IdentitySetupOutcome> RunAsync(IIdentitySetupHost Host, OnboardingScenario Scenario, ApplicationDetails Confirmed,
			Func<Task<bool>> PauseAsync)
		{
			this.LastError = string.Empty;

			while (true)
			{
				if (Host.ProfileHoldsIdentity)
					return this.Done(IdentitySetupOutcome.InProfile);

				if (!Host.IsStepShown)
					return IdentitySetupOutcome.Stopped;

				try
				{
					IdentitySetupOutcome? Outcome = await this.RoundAsync(Host, Scenario, Confirmed);
					if (Outcome.HasValue)
						return Outcome.Value;
				}
				catch (Exception Ex)
				{
					this.LastError = Ex.GetType().Name + ": " + Ex.Message;
				}

				if (!await PauseAsync())
					return IdentitySetupOutcome.TimedOut;
			}
		}

		/// <summary>
		/// One round: uses the application sent before if it may be used, and otherwise applies.
		/// </summary>
		/// <param name="Host">The profile, the step and the provider.</param>
		/// <param name="Scenario">The onboarding scenario.</param>
		/// <param name="Confirmed">The details just confirmed.</param>
		/// <returns>How the attempt ended, or null when the round leaves nothing done, as when the provider couldn't be asked.</returns>
		private async Task<IdentitySetupOutcome?> RoundAsync(IIdentitySetupHost Host, OnboardingScenario Scenario, ApplicationDetails Confirmed)
		{
			if (this.sentId is string SentId)
			{
				WaitingApplication? Sent = await Host.ReadAsync(SentId);
				IdentityContinuation Next = Sent is null
					? IdentityContinuation.ApplyAgain
					: IdentityContinuationRules.Decide(Scenario, SentId, Sent, Confirmed);

				switch (Next)
				{
					case IdentityContinuation.TakeIn:
						return await this.KeepAsync(Host, SentId, IdentitySetupOutcome.TakenIn);

					case IdentityContinuation.Continue:
						await Host.ReadyAsync(SentId);
						return await this.KeepAsync(Host, SentId, IdentitySetupOutcome.Sent);

					default:
						this.sentId = null;
						this.keysMade = false;
						Host.OnRestarted();
						break;
				}

				// Reading took a while: the provider's answer may have arrived, or the user may have left.
				if (Host.ProfileHoldsIdentity)
					return this.Done(IdentitySetupOutcome.InProfile);

				if (!Host.IsStepShown)
					return IdentitySetupOutcome.Stopped;
			}

			string AppliedId = await Host.ApplyAsync(!this.keysMade);

			// The keys are in use once an application carries them, so a retry within the visit keeps them.
			this.keysMade = true;
			this.sentId = AppliedId;

			await Host.ReadyAsync(AppliedId);
			return await this.KeepAsync(Host, AppliedId, IdentitySetupOutcome.Sent);
		}

		/// <summary>
		/// Keeps an application in the profile, unless the provider's answer has put an identity there meanwhile.
		/// </summary>
		/// <param name="Host">The profile, the step and the provider.</param>
		/// <param name="ApplicationId">The application's identifier.</param>
		/// <param name="Outcome">How the attempt ends when the application is kept.</param>
		/// <returns>How the attempt ended.</returns>
		private async Task<IdentitySetupOutcome> KeepAsync(IIdentitySetupHost Host, string ApplicationId, IdentitySetupOutcome Outcome)
		{
			bool Kept = await Host.KeepAsync(ApplicationId);
			return this.Done(Kept ? Outcome : IdentitySetupOutcome.InProfile);
		}

		/// <summary>
		/// Ends an attempt with an identity in the profile, which follows it from here.
		/// </summary>
		/// <param name="Outcome">How the attempt ended.</param>
		/// <returns>The outcome.</returns>
		private IdentitySetupOutcome Done(IdentitySetupOutcome Outcome)
		{
			this.sentId = null;
			return Outcome;
		}
	}
}
