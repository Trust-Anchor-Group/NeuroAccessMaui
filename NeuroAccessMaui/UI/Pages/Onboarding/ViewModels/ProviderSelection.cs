using System;
using System.Threading.Tasks;
using NeuroAccessMaui.Services;
using Waher.Networking.XMPP;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// Selects the provider in the profile during sign-up: its domain, and the key and secret for making an account there.
	/// </summary>
	internal static class ProviderSelection
	{
		/// <summary>
		/// Selects a provider.
		/// </summary>
		/// <param name="Domain">The provider's domain.</param>
		/// <param name="Key">The key for making an account, or an empty string.</param>
		/// <param name="Secret">The secret for making an account, or an empty string.</param>
		/// <param name="ClearServices">If the addresses of the earlier provider's services are cleared, so they are found again on
		/// this provider.</param>
		/// <returns>A task that completes when the provider is selected.</returns>
		public static async Task SelectAsync(string Domain, string Key, string Secret, bool ClearServices)
		{
			bool DefaultConnectivity;
			try
			{
				(string HostName, int PortNumber, bool _) = await ServiceRef.NetworkService.LookupXmppHostnameAndPort(Domain);
				DefaultConnectivity = HostName == Domain && PortNumber == XmppCredentials.DefaultPort;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				DefaultConnectivity = false;
			}

			if (ClearServices)
				ClearServiceAddresses();

			ServiceRef.TagProfile.SetDomain(Domain, DefaultConnectivity, Key, Secret);
			ServiceRef.LogService.LogInformational("Domain selection stored in TagProfile.");
		}

		/// <summary>
		/// Gets if a domain is another provider than the one the profile uses.
		/// </summary>
		/// <param name="Domain">The domain.</param>
		/// <returns>If it is another provider.</returns>
		public static bool IsOtherProvider(string Domain)
		{
			return !string.Equals(ServiceRef.TagProfile.Domain ?? string.Empty, Domain, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Clears the addresses of the provider's services from the profile, so service discovery runs again.
		/// </summary>
		public static void ClearServiceAddresses()
		{
			ServiceRef.TagProfile.LegalJid = string.Empty;
			ServiceRef.TagProfile.RegistryJid = null;
			ServiceRef.TagProfile.ProvisioningJid = null;
			ServiceRef.TagProfile.SetFileUploadParameters(string.Empty, 0);
			ServiceRef.TagProfile.LogJid = null;
			ServiceRef.TagProfile.EDalerJid = null;
			ServiceRef.TagProfile.NeuroFeaturesJid = null;
			ServiceRef.TagProfile.PubSubJid = null;
			ServiceRef.TagProfile.TrustProviderId = null;
			ServiceRef.TagProfile.SupportsPushNotification = false;
		}
	}
}
