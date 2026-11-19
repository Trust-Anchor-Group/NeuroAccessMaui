using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls;
using IServiceProvider = Waher.Networking.XMPP.Contracts.IServiceProvider;

namespace NeuroAccessMaui.UI.Pages.Wallet.AddMoney
{
	/// <summary>
	/// A payment service the user can add money with, as a row of a list drawn as one card.
	/// </summary>
	/// <remarks>
	/// The server tells the app a service's name and icon, and if it works through a purchase contract. It does not say
	/// what kind of payment it takes, its fees or its limits, so the row shows none of those.
	/// </remarks>
	public partial class PaymentServiceItem : ObservableObject, IListCardItem
	{
		/// <summary>
		/// Creates a row for a payment service.
		/// </summary>
		/// <param name="Provider">The payment service.</param>
		/// <param name="TemplateContractId">The ID of the service's purchase contract template, or null or empty when the
		/// service takes the payment on its own page.</param>
		public PaymentServiceItem(IServiceProvider Provider, string? TemplateContractId)
		{
			this.Provider = Provider;
			this.TemplateContractId = TemplateContractId;
			this.IconSource = IconSourceOf(Provider.IconUrl);
		}

		/// <summary>
		/// Where the row sits in the list's card.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition cardPosition;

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
		/// The line below the name: that a contract is signed, for services that use one.
		/// </summary>
		public string? Subtitle => this.UsesContract ? ServiceRef.Localizer[nameof(AppResources.WalletServiceUsesContract)].Value : null;

		/// <summary>
		/// The service's icon, loaded from its address, or null when it has none. The row then shows the wallet icon.
		/// </summary>
		public ImageSource? IconSource { get; }

		/// <summary>
		/// Makes an image source of a payment service's icon address.
		/// </summary>
		/// <param name="IconUrl">The address, or null or empty.</param>
		/// <returns>The image source, or null when there is no valid address.</returns>
		public static ImageSource? IconSourceOf(string? IconUrl)
		{
			if (string.IsNullOrEmpty(IconUrl) || !Uri.TryCreate(IconUrl, UriKind.Absolute, out Uri? Address))
				return null;

			return ImageSource.FromUri(Address);
		}
	}
}
