using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using IServiceProvider = Waher.Networking.XMPP.Contracts.IServiceProvider;

namespace NeuroAccessMaui.UI.Pages.Wallet.AddMoney
{
	/// <summary>
	/// A payment service the user can add or cash out money with, shown as a card of its own.
	/// </summary>
	/// <remarks>
	/// The server tells the app a service's name, the address of its logo with the logo's width and height, and if the
	/// service works through a contract. It does not say what kind of payment it takes, its fees or its limits, so the card
	/// shows none of those.
	/// </remarks>
	public class PaymentServiceItem
	{
		/// <summary>
		/// Creates an item for a payment service.
		/// </summary>
		/// <param name="Provider">The payment service.</param>
		/// <param name="TemplateContractId">The ID of the service's purchase contract template, or null or empty when the
		/// service takes the payment on its own page.</param>
		public PaymentServiceItem(IServiceProvider Provider, string? TemplateContractId)
		{
			this.Provider = Provider;
			this.TemplateContractId = TemplateContractId;
		}

		/// <summary>
		/// The payment service.
		/// </summary>
		public IServiceProvider Provider { get; }

		/// <summary>
		/// The ID of the service's purchase contract template, or null or empty when it has none.
		/// </summary>
		public string? TemplateContractId { get; }

		/// <summary>
		/// A stable key of the row, from the service's type and ID.
		/// </summary>
		public string Key => this.Provider.Type + "|" + this.Provider.Id;

		/// <summary>
		/// The service's name.
		/// </summary>
		public string Name => this.Provider.Name;

		/// <summary>
		/// If the user fills in and signs a purchase contract to use the service.
		/// </summary>
		public bool UsesContract => !string.IsNullOrEmpty(this.TemplateContractId);

		/// <summary>
		/// The line below the name: that the service uses a purchase contract, for services that use one.
		/// </summary>
		public string? Subtitle => this.UsesContract ? ServiceRef.Localizer[nameof(AppResources.WalletServiceUsesContract)].Value : null;

		/// <summary>
		/// The web address of the service's logo, or null or empty when it has none.
		/// </summary>
		public string? LogoUrl => this.Provider.IconUrl;

		/// <summary>
		/// The logo's width, in pixels, as the service declares it, or 0 when it doesn't.
		/// </summary>
		public int LogoWidth => this.Provider.IconWidth;

		/// <summary>
		/// The logo's height, in pixels, as the service declares it, or 0 when it doesn't.
		/// </summary>
		public int LogoHeight => this.Provider.IconHeight;
	}
}
