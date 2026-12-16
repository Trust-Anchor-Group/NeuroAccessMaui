using System.Threading.Tasks;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// What <see cref="IdentitySetupRunner"/> needs from the app: the profile, the step, and the provider. The app implements
	/// it with the profile and the XMPP service; unit tests with fakes.
	/// </summary>
	public interface IIdentitySetupHost
	{
		/// <summary>
		/// If the profile already holds an identity.
		/// </summary>
		bool ProfileHoldsIdentity { get; }

		/// <summary>
		/// If the step that sets up the basic ID still shows.
		/// </summary>
		bool IsStepShown { get; }

		/// <summary>
		/// Applies for the basic ID with the confirmed details, without marking the application ready for approval.
		/// </summary>
		/// <param name="MakeNewKeys">If new keys are made first.</param>
		/// <returns>The application's identifier.</returns>
		/// <exception cref="System.Exception">If the provider could not be reached or refused the application.</exception>
		Task<string> ApplyAsync(bool MakeNewKeys);

		/// <summary>
		/// Marks an application ready for approval.
		/// </summary>
		/// <param name="ApplicationId">The application's identifier.</param>
		/// <returns>A task that completes when the provider has answered.</returns>
		/// <exception cref="System.Exception">If no answer came, which doesn't tell whether the provider got the request.</exception>
		Task ReadyAsync(string ApplicationId);

		/// <summary>
		/// Reads an application from the provider.
		/// </summary>
		/// <param name="ApplicationId">The application's identifier.</param>
		/// <returns>What is known about the application, or null when the provider no longer has it.</returns>
		/// <exception cref="System.Exception">If the provider could not be asked.</exception>
		Task<WaitingApplication?> ReadAsync(string ApplicationId);

		/// <summary>
		/// Keeps an application in the profile, unless the profile already holds an identity.
		/// </summary>
		/// <param name="ApplicationId">The application's identifier, as last applied for or read.</param>
		/// <returns>If it was kept; false when the profile already held an identity, which is left as it is.</returns>
		Task<bool> KeepAsync(string ApplicationId);

		/// <summary>
		/// Tells the step that the application sent before can't be used, so a new one is sent.
		/// </summary>
		void OnRestarted();
	}
}
