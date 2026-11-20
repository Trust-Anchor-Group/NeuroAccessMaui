namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Distinct onboarding scenarios.
	/// </summary>
	public enum OnboardingScenario
	{
		/// <summary>
		/// First start of app: full journey (account, 2FA, identity creation, PIN, biometrics, finalize).
		/// </summary>
		FullSetup = 0,

		/// <summary>
		/// Only change PIN (redefine local/password credentials).
		/// </summary>
		ChangePin = 1,

		/// <summary>
		/// Redo 2FA for acquiring a new identity (phone/email + identity finalize).
		/// </summary>
		ReverifyIdentity = 2
	}
}
