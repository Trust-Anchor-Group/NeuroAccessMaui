using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// A review service the provider offers to confirm the user's details, as the application status page lists it.
	/// </summary>
	public sealed class KycServiceItem
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycServiceItem"/> class.
		/// </summary>
		/// <param name="Provider">The review service, as the provider lists it.</param>
		/// <param name="Subtitle">The line under the service's name.</param>
		public KycServiceItem(ServiceProviderWithLegalId Provider, string Subtitle)
		{
			this.Provider = Provider;
			this.Subtitle = Subtitle;
		}

		/// <summary>
		/// Gets the review service, as the provider lists it.
		/// </summary>
		public ServiceProviderWithLegalId Provider { get; }

		/// <summary>
		/// Gets a stable key of the service, from its type and identifier, for automation ids.
		/// </summary>
		public string Key => string.IsNullOrEmpty(this.Provider.Type) ? this.Provider.Id : this.Provider.Type + "." + this.Provider.Id;

		/// <summary>
		/// Gets the service's name.
		/// </summary>
		public string Name => this.Provider.Name;

		/// <summary>
		/// Gets the line under the service's name, which says it may open a web page or another app.
		/// </summary>
		public string Subtitle { get; }

		/// <summary>
		/// Gets the address of the service's logo, or null when it has none.
		/// </summary>
		public string? LogoUrl => string.IsNullOrWhiteSpace(this.Provider.IconUrl) ? null : this.Provider.IconUrl;

		/// <summary>
		/// Gets the width the service gives for its logo, or 0 when it gives none.
		/// </summary>
		public int LogoWidth => this.Provider.IconWidth;

		/// <summary>
		/// Gets the height the service gives for its logo, or 0 when it gives none.
		/// </summary>
		public int LogoHeight => this.Provider.IconHeight;
	}
}
