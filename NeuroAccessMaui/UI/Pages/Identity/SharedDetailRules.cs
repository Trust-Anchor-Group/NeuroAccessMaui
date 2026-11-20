namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Decides what the list of what someone gets with the user's ID must mention beyond the details it names one by one:
	/// details of other kinds, and files that are not photos.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The list itself is made by
	/// <see cref="NeuroAccessMaui.UI.Pages.Petitions.IdDetail.SharedBy"/>, the one list every sheet and page uses.
	/// </remarks>
	public static class SharedDetailRules
	{
		/// <summary>
		/// The names of the details the list names one by one, or that every ID holds: the name, date of birth, personal
		/// number, address, nationality, gender, organization, phone and email, and the chat address and phone the ID was
		/// made on.
		/// </summary>
		private static readonly HashSet<string> namedDetails = new(StringComparer.OrdinalIgnoreCase)
		{
			"FIRST", "MIDDLE", "LAST", "FULLNAME",
			"BDAY", "BMONTH", "BYEAR",
			"PNR",
			"ADDR", "ADDR2", "AREA", "ZIP", "CITY", "REGION", "COUNTRY",
			"NATIONALITY", "GENDER",
			"ORGNAME", "ORGNR", "ORGROLE", "ORGDEPT", "ORGADDR", "ORGADDR2", "ORGAREA", "ORGZIP", "ORGCITY", "ORGREGION", "ORGCOUNTRY",
			"PHONE", "EMAIL",
			"JID", "DEVICE_ID"
		};

		/// <summary>
		/// Gets if an ID holds details the list does not name one by one, so the list says that other details are included.
		/// </summary>
		/// <param name="DetailNames">The names of the details the ID holds a value for.</param>
		/// <returns>If any of them is of another kind.</returns>
		public static bool HasOtherDetails(IEnumerable<string?> DetailNames)
		{
			ArgumentNullException.ThrowIfNull(DetailNames);

			return DetailNames.Any(Name => !string.IsNullOrWhiteSpace(Name) && !namedDetails.Contains(Name.Trim()));
		}

		/// <summary>
		/// Gets if a file attached to an ID is a photo.
		/// </summary>
		/// <param name="ContentType">The file's content type, such as <c>image/jpeg</c>.</param>
		/// <returns>If it is a photo.</returns>
		public static bool IsPhoto(string? ContentType)
		{
			return ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false;
		}

		/// <summary>
		/// Gets if an ID has attached files that are not photos, such as a scanned document, so the list says that files are
		/// included.
		/// </summary>
		/// <param name="ContentTypes">The content types of the files attached to the ID.</param>
		/// <returns>If any of them is not a photo.</returns>
		public static bool HasOtherFiles(IEnumerable<string?> ContentTypes)
		{
			ArgumentNullException.ThrowIfNull(ContentTypes);

			return ContentTypes.Any(ContentType => !IsPhoto(ContentType));
		}
	}
}
