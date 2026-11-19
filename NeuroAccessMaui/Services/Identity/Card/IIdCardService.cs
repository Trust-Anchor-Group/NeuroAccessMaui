namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// Works out what the user's ID card shows, from the identity in use and the latest application for a Personal ID. Home
	/// shows the card, and Profile and Your ID use the same service.
	/// </summary>
	/// <remarks>
	/// The service keeps no state, so callers ask again when something changes: the profile's
	/// <see cref="NeuroAccessMaui.Services.Tag.ITagProfile.Changed"/>, the XMPP service's identity and identity application
	/// events, and <see cref="NeuroAccessMaui.Services.Kyc.IKycService.ApplicationReviewUpdated"/>.
	/// </remarks>
	public interface IIdCardService
	{
		/// <summary>
		/// Works out the ID card now.
		/// </summary>
		/// <returns>What the card shows.</returns>
		Task<IdCard> GetAsync();
	}
}
