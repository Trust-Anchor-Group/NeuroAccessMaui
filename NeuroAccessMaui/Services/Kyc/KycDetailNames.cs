using NeuroAccessMaui.Resources.Languages;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// The app's own names for the details and photos of an application, by their mapping, for a detail the form has no
	/// label for, such as one the app adds itself.
	/// </summary>
	/// <remarks>
	/// The names match those the application status page shows. Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class KycDetailNames
	{
		/// <summary>
		/// Gets the name of the localized text that names a detail or photo.
		/// </summary>
		/// <param name="Mapping">The mapping of the detail, such as <c>ADDR</c>, the whole birth date as <c>BDATE</c>, or the
		/// file name of a photo without its extension, such as <c>ProfilePhoto</c>.</param>
		/// <returns>The name of the text, or null when the app has no name of its own for the detail.</returns>
		public static string? KeyOf(string? Mapping)
		{
			if (string.IsNullOrWhiteSpace(Mapping))
				return null;

			return Mapping.Trim().ToUpperInvariant() switch
			{
				"FIRST" => nameof(AppResources.FirstName),
				"MIDDLE" => nameof(AppResources.MiddleNames),
				"LAST" => nameof(AppResources.LastNames),
				"BDATE" => nameof(AppResources.BirthDate),
				"AGEABOVE" => nameof(AppResources.AgeAbove),
				"PNR" => nameof(AppResources.PersonalNumber),
				"NATIONALITY" => nameof(AppResources.Nationality),
				"GENDER" => nameof(AppResources.Gender),
				"PHONE" => nameof(AppResources.PhoneNr),
				"EMAIL" => nameof(AppResources.EMail),
				"ADDR" => nameof(AppResources.Address),
				"ADDR2" => nameof(AppResources.Address2),
				"ZIP" => nameof(AppResources.ZipCode),
				"AREA" => nameof(AppResources.Area),
				"CITY" => nameof(AppResources.City),
				"REGION" => nameof(AppResources.Region),
				"COUNTRY" => nameof(AppResources.Country),
				"PROFILEPHOTO" => nameof(AppResources.Attachment_ProfilePhoto),
				"PASSPORT" => nameof(AppResources.Attachment_Passport),
				"IDCARDFRONT" => nameof(AppResources.Attachment_IdCardFront),
				"IDCARDBACK" => nameof(AppResources.Attachment_IdCardBack),
				_ => null
			};
		}
	}
}
