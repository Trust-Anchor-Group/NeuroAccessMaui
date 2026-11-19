namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview
{
	/// <summary>
	/// Decides if the app may let the user confirm someone's ID application. The signature covers the whole application, so
	/// the page must be able to show everything it holds, exactly as the finished ID will show it. Anything else can only be
	/// answered with no.
	/// </summary>
	/// <remarks>
	/// Every way of opening a request to confirm someone's details goes through this check. Plain .NET without MAUI, so unit
	/// tests can link it.
	/// </remarks>
	public static class PeerReviewPolicy
	{
		private const string firstName = "FIRST";
		private const string middleNames = "MIDDLE";
		private const string lastNames = "LAST";
		private const string fullName = "FULLNAME";
		private const string birthDay = "BDAY";
		private const string birthMonth = "BMONTH";
		private const string birthYear = "BYEAR";

		/// <summary>
		/// The details the page shows, by their property names on an ID: the steps of <see cref="ReviewStep"/>, and the phone
		/// number, e-mail address, chat address and device the page lists before the signature.
		/// </summary>
		private static readonly HashSet<string> shownProperties = new(StringComparer.Ordinal)
		{
			firstName, middleNames, lastNames, fullName, "PNR",
			"ADDR", "ADDR2", "AREA", "CITY", "ZIP", "REGION", "COUNTRY",
			"NATIONALITY", "GENDER", birthDay, birthMonth, birthYear,
			"ORGNAME", "ORGNR", "ORGADDR", "ORGADDR2", "ORGAREA", "ORGCITY", "ORGZIP", "ORGREGION", "ORGCOUNTRY", "ORGDEPT", "ORGROLE",
			"DEVICE_ID", "JID", "PHONE", "EMAIL"
		};

		/// <summary>
		/// Gets if the page can show a detail of an ID.
		/// </summary>
		/// <param name="PropertyName">The detail's property name.</param>
		/// <returns>If the page shows it.</returns>
		public static bool IsShown(string? PropertyName)
		{
			return PropertyName is not null && shownProperties.Contains(PropertyName);
		}

		/// <summary>
		/// Gets if the page can show everything an application holds, as the finished ID will show it:
		/// <list type="bullet">
		/// <item>every detail is one the page shows, and none comes twice;</item>
		/// <item>a full name, if there is one, says the same as the first, middle and last names;</item>
		/// <item>the parts of a birth date, if there are any, make a real date;</item>
		/// <item>there is at most one attachment, and it is a photo.</item>
		/// </list>
		/// </summary>
		/// <param name="Properties">The application's details: their property names and values.</param>
		/// <param name="AttachmentContentTypes">The content types of the application's attachments.</param>
		/// <returns>If the page can show the whole application.</returns>
		public static bool HasOnlyShownContent(IEnumerable<KeyValuePair<string?, string?>> Properties, IEnumerable<string?> AttachmentContentTypes)
		{
			Dictionary<string, string> Values = new(StringComparer.Ordinal);

			foreach (KeyValuePair<string?, string?> Property in Properties)
			{
				if (Property.Key is null || !IsShown(Property.Key) || !Values.TryAdd(Property.Key, Property.Value?.Trim() ?? string.Empty))
					return false;
			}

			List<string?> Attachments = [.. AttachmentContentTypes];
			if (Attachments.Count > 1 || !Attachments.All(IsPhoto))
				return false;

			return NamesAgree(Values) && BirthDateIsValid(Values);
		}

		/// <summary>
		/// Gets if the user may confirm an application: the page can show everything it holds, see
		/// <see cref="HasOnlyShownContent"/>, and there is at least one detail to confirm.
		/// </summary>
		/// <param name="Properties">The application's details: their property names and values.</param>
		/// <param name="AttachmentContentTypes">The content types of the application's attachments.</param>
		/// <param name="Steps">The details the page asks about, as <see cref="PeerReviewChecklist"/> takes them.</param>
		/// <returns>If the user may confirm the application.</returns>
		public static bool CanBeReviewed(IEnumerable<KeyValuePair<string?, string?>> Properties, IEnumerable<string?> AttachmentContentTypes,
			IEnumerable<ReviewStep> Steps)
		{
			return HasOnlyShownContent(Properties, AttachmentContentTypes) && new PeerReviewChecklist(Steps).Total > 0;
		}

		/// <summary>
		/// Gets if a full name, when there is one, says the same as the first, middle and last names, ignoring case and spacing.
		/// </summary>
		/// <param name="Values">The details, by property name.</param>
		/// <returns>If the names agree, or there is nothing to compare.</returns>
		private static bool NamesAgree(Dictionary<string, string> Values)
		{
			string Full = Words(Values.GetValueOrDefault(fullName));
			string Parts = Words(string.Join(' ', Values.GetValueOrDefault(firstName), Values.GetValueOrDefault(middleNames),
				Values.GetValueOrDefault(lastNames)));

			return Full.Length == 0 || Parts.Length == 0 || string.Equals(Full, Parts, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if the parts of a birth date, when there are any, make a real date.
		/// </summary>
		/// <param name="Values">The details, by property name.</param>
		/// <returns>If the date is real, or there is none.</returns>
		private static bool BirthDateIsValid(Dictionary<string, string> Values)
		{
			string Day = Values.GetValueOrDefault(birthDay) ?? string.Empty;
			string Month = Values.GetValueOrDefault(birthMonth) ?? string.Empty;
			string Year = Values.GetValueOrDefault(birthYear) ?? string.Empty;

			if (Day.Length == 0 && Month.Length == 0 && Year.Length == 0)
				return true;

			return int.TryParse(Day, out int d) && int.TryParse(Month, out int m) && int.TryParse(Year, out int y) &&
				y >= 1 && y <= 9999 && m >= 1 && m <= 12 && d >= 1 && d <= DateTime.DaysInMonth(y, m);
		}

		/// <summary>
		/// Gets a text's words, each separated by one space.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The words.</returns>
		private static string Words(string? Text)
		{
			return string.Join(' ', (Text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
		}

		/// <summary>
		/// Gets if an attachment is a photo, which the page shows.
		/// </summary>
		/// <param name="ContentType">The attachment's content type.</param>
		/// <returns>If it is a photo.</returns>
		private static bool IsPhoto(string? ContentType)
		{
			return ContentType is not null && ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
		}
	}
}
