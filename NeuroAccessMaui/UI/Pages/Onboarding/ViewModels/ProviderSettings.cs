using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The provider settings in the profile, kept so they can be put back when an invitation that changed them can't be
	/// completed.
	/// </summary>
	/// <param name="Domain">The provider's domain.</param>
	/// <param name="DefaultConnectivity">If the domain is reached with the default host and port.</param>
	/// <param name="ApiKey">The key for making an account, or an empty string.</param>
	/// <param name="ApiSecret">The secret for making an account, or an empty string.</param>
	internal sealed record ProviderSettings(string Domain, bool DefaultConnectivity, string ApiKey, string ApiSecret)
	{
		/// <summary>
		/// Reads the provider settings from the profile.
		/// </summary>
		/// <returns>The settings.</returns>
		public static ProviderSettings FromProfile()
		{
			return new ProviderSettings(
				ServiceRef.TagProfile.Domain ?? string.Empty,
				ServiceRef.TagProfile.DefaultXmppConnectivity,
				ServiceRef.TagProfile.ApiKey ?? string.Empty,
				ServiceRef.TagProfile.ApiSecret ?? string.Empty);
		}

		/// <summary>
		/// Puts the settings back in the profile.
		/// </summary>
		public void Restore()
		{
			ServiceRef.TagProfile.SetDomain(this.Domain, this.DefaultConnectivity, this.ApiKey, this.ApiSecret);
		}
	}
}
