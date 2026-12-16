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
				"FIRST" => "FirstName",
				"MIDDLE" => "MiddleNames",
				"LAST" => "LastNames",
				"BDATE" => "BirthDate",
				"AGEABOVE" => "AgeAbove",
				"PNR" => "PersonalNumber",
				"NATIONALITY" => "Nationality",
				"GENDER" => "Gender",
				"PHONE" => "PhoneNr",
				"EMAIL" => "EMail",
				"ADDR" => "Address",
				"ADDR2" => "Address2",
				"ZIP" => "ZipCode",
				"AREA" => "Area",
				"CITY" => "City",
				"REGION" => "Region",
				"COUNTRY" => "Country",
				"PROFILEPHOTO" => "Attachment_ProfilePhoto",
				"PASSPORT" => "Attachment_Passport",
				"IDCARDFRONT" => "Attachment_IdCardFront",
				"IDCARDBACK" => "Attachment_IdCardBack",
				_ => null
			};
		}
	}
}
