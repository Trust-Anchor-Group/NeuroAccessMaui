namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// The details a basic ID is applied for with: the confirmed phone number, email address and country.
	/// </summary>
	/// <param name="Phone">The phone number, in international form, or an empty string.</param>
	/// <param name="Email">The email address, or an empty string.</param>
	/// <param name="Country">The country's two-letter code, or an empty string.</param>
	public sealed record ApplicationDetails(string Phone, string Email, string Country);
}
