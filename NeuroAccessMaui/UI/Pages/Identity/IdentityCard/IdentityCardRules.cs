using System.Globalization;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;

namespace NeuroAccessMaui.UI.Pages.Identity.IdentityCard
{
	/// <summary>
	/// Decides the parts of the shared ID card that are more than a value read from the ID: if it says who verified the ID,
	/// the date of birth it shows, and the country code of the nationality.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. <see cref="IdentityCardBuilder"/> uses it for Your ID and Show my
	/// ID alike.
	/// </remarks>
	public static class IdentityCardRules
	{
		/// <summary>
		/// Gets if the card says who verified the ID: for an ID checked now, in a state that can be used, from a provider the
		/// ID names. An ID checked only before, while the app is offline, or one the app could not check, never says so.
		/// </summary>
		/// <param name="State">The state of the ID.</param>
		/// <param name="Check">What the check of the ID found; the user's own ID counts as checked.</param>
		/// <param name="ProviderName">The name of the provider that verified the ID, if the ID names one.</param>
		/// <returns>If the card says who verified the ID.</returns>
		public static bool ShowsVerifiedBy(IdCardState State, IdCheck Check, string? ProviderName)
		{
			return IdentityViewRules.UsesAccentCard(State, Check) && !string.IsNullOrWhiteSpace(ProviderName);
		}

		/// <summary>
		/// Gets the date of birth in an ID, from its day, month and year, as the ID writes them.
		/// </summary>
		/// <param name="DayText">The day of the month, if any.</param>
		/// <param name="MonthText">The month, from 1 to 12, if any.</param>
		/// <param name="YearText">The year, if any.</param>
		/// <returns>The date, or null when a part is missing or the parts make no valid date.</returns>
		public static DateTime? BirthDateOf(string? DayText, string? MonthText, string? YearText)
		{
			if (!int.TryParse(DayText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int Day) ||
				!int.TryParse(MonthText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int Month) ||
				!int.TryParse(YearText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int Year))
			{
				return null;
			}

			if (Year < 1 || Year > 9999 || Month < 1 || Month > 12 || Day < 1 || Day > DateTime.DaysInMonth(Year, Month))
				return null;

			return new DateTime(Year, Month, Day);
		}

		/// <summary>
		/// Gets the country code of the nationality in an ID, as the card names the country.
		/// </summary>
		/// <param name="Nationality">The nationality, as the ID writes it, if any.</param>
		/// <returns>The code, without white space around it, or null when the ID has none.</returns>
		public static string? NationalityCodeOf(string? Nationality)
		{
			return string.IsNullOrWhiteSpace(Nationality) ? null : Nationality.Trim();
		}
	}
}
