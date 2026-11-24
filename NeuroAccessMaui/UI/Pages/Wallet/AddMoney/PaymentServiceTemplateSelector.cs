namespace NeuroAccessMaui.UI.Pages.Wallet.AddMoney
{
	/// <summary>
	/// Picks how Add money draws a payment service: as a card with the service's logo for a service that takes the payment
	/// on its own page, or as a row with an icon tile for a service that works through a purchase contract.
	/// </summary>
	public class PaymentServiceTemplateSelector : DataTemplateSelector
	{
		/// <summary>
		/// The template of a service that takes the payment on its own page: a card with the service's logo.
		/// </summary>
		public DataTemplate? LogoTemplate { get; set; }

		/// <summary>
		/// The template of a service that works through a purchase contract: a row with an icon tile.
		/// </summary>
		public DataTemplate? ContractTemplate { get; set; }

		/// <inheritdoc/>
		protected override DataTemplate? OnSelectTemplate(object Item, BindableObject Container)
		{
			if (Item is PaymentServiceItem { UsesContract: true })
				return this.ContractTemplate;

			return this.LogoTemplate;
		}
	}
}
