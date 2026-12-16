using DevTestPlatform.Catalog;
using NeuroAccessMaui.UI.Pages.Onboarding;

namespace DevTestPlatform.Fixtures
{
	/// <summary>Describes a frozen code entry without running production requests or timers.</summary>
	/// <param name="Digits">The digits shown in the entry.</param>
	/// <param name="State">The result shown by the production step.</param>
	/// <param name="SecondsLeft">The remaining wait before another code can be sent.</param>
	internal sealed record VerificationFixture(string Digits, CodeEntryState State, int SecondsLeft)
	{
		/// <summary>Distinguishes a destination from the code entered after a successful send.</summary>
		/// <param name="Scenario">The selected catalog entry.</param>
		/// <returns>The code fixture, or null while the destination is still being edited.</returns>
		internal static VerificationFixture? For(ScenarioDefinition Scenario)
		{
			if (Scenario is { ScreenKey: "onboarding.phone", Key: "code-sent" })
				return new(string.Empty, CodeEntryState.Entering, 30);

			if (Scenario.ScreenKey is not ("verification.phone-code" or "verification.email-code"))
				return null;

			CodeEntryState State = Scenario.Key switch
			{
				"verifying" => CodeEntryState.Checking,
				"verified" => CodeEntryState.Accepted,
				"wrong" => CodeEntryState.Wrong,
				"expired" => CodeEntryState.Expired,
				"backend-error" => CodeEntryState.Failed,
				_ => CodeEntryState.Entering
			};
			int Seconds = Scenario.Key is "empty" or "verified" ? 0 : CodeEntryRules.SecondsLeftAfterCheck(State, 30);
			return new(Scenario.Value, State, Seconds);
		}
	}
}
