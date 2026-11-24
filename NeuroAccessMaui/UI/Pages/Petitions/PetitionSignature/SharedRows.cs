using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// Decides the lines of "They will get" on a signature request: first the details that are shared, then the photo and
	/// attached files, and for a website's ID, that its server gets the whole ID.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A website's sign-in request can name the properties and the attached files the website's page wants. The server gives
	/// the page only those, and a request that names no properties, or no files, gets them all. Names are matched exactly,
	/// with case, as the server does. A file is named by its file name without the extension. A request that names only
	/// properties still gets every file, the photo included. Only details and files the user's ID actually holds are listed.
	/// </para>
	/// <para>
	/// The names are followed only for a request from a website's ID that has the form of a sign-in, see
	/// <see cref="HonoursHints"/>. Anyone can send names with any request, and whoever asks gets the whole ID with the
	/// signature, so for every other request the whole ID is listed.
	/// </para>
	/// <para>
	/// The details are grouped into the lines the request pages already use, such as Name and Address. When the whole ID is
	/// listed, other details make one line; when a sign-in names a detail the app has no name for, it gets a line under the
	/// name the request used. For a website's ID, the last line says that the website's server gets the whole ID, since it
	/// gets it with the signature whatever its page gets. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class SharedRows
	{
		/// <summary>
		/// The details that have a line of their own, in the order the lines are shown, each with the properties it covers in the
		/// order their values are shown.
		/// </summary>
		private static readonly (SharedRowKind Kind, string[] Names)[] groups =
		{
			(SharedRowKind.Name, new string[] { "FIRST", "MIDDLE", "LAST", "FULLNAME" }),
			(SharedRowKind.BirthDate, new string[] { "BDAY", "BMONTH", "BYEAR" }),
			(SharedRowKind.PersonalNumber, new string[] { "PNR" }),
			(SharedRowKind.Address, new string[] { "ADDR", "ADDR2", "AREA", "ZIP", "CITY", "REGION", "COUNTRY" }),
			(SharedRowKind.Nationality, new string[] { "NATIONALITY" }),
			(SharedRowKind.Gender, new string[] { "GENDER" }),
			(SharedRowKind.Organization, new string[] { "ORGNAME", "ORGNR", "ORGROLE", "ORGDEPT", "ORGADDR", "ORGADDR2", "ORGAREA",
				"ORGZIP", "ORGCITY", "ORGREGION", "ORGCOUNTRY" }),
			(SharedRowKind.PhoneAndEmail, new string[] { "PHONE", "EMAIL" })
		};

		/// <summary>
		/// The names of all properties that have a line of their own.
		/// </summary>
		private static readonly HashSet<string> groupedNames = new(groups.SelectMany(Group => Group.Names), StringComparer.Ordinal);

		/// <summary>
		/// Properties every ID holds for the app itself, the chat address and the phone it was made on, which the list leaves
		/// out when the whole ID is shared, as the other request pages do.
		/// </summary>
		private static readonly HashSet<string> unlistedNames = new(StringComparer.Ordinal) { "JID", "DEVICE_ID" };

		/// <summary>
		/// Gets the lines of "They will get".
		/// </summary>
		/// <param name="IdProperties">The properties of the user's ID, as names and values.</param>
		/// <param name="IdAttachments">The files attached to the user's ID, as file names and content types.</param>
		/// <param name="RequestedProperties">The names of the properties the request names, or null when it names none, so the
		/// whole ID is shared.</param>
		/// <param name="RequestedAttachments">The names of the files the request names, without extensions, or null when it
		/// names none, so every file is shared.</param>
		/// <param name="PetitionId">The request's petition ID.</param>
		/// <param name="ContentToSign">What the request asks to have signed.</param>
		/// <param name="Requestor">Whether the one who asks has a website's ID, and the domain the page shows for it.</param>
		/// <returns>The lines, in the order the page shows them.</returns>
		public static IReadOnlyList<SharedRow> Of(IEnumerable<(string? Name, string? Value)> IdProperties,
			IEnumerable<(string? FileName, string? ContentType)> IdAttachments, IEnumerable<string?>? RequestedProperties,
			IEnumerable<string?>? RequestedAttachments, string? PetitionId, byte[]? ContentToSign, RequestorDomain Requestor)
		{
			List<SharedRow> Rows = [];
			bool UsesNames = HonoursHints(Requestor, PetitionId, ContentToSign);

			AddDetails(Rows, IdProperties, UsesNames ? RequestedProperties : null);
			AddFiles(Rows, IdAttachments, UsesNames ? RequestedAttachments : null);

			// For anyone else, the list above is already the whole ID.
			if (Requestor.IsDomainId)
			{
				if (Requestor.ShownDomain is not null)
					Rows.Add(new SharedRow(SharedRowKind.WholeId, [Requestor.ShownDomain]));
				else
					Rows.Add(new SharedRow(SharedRowKind.WholeIdToWebsite, []));
			}

			return Rows;
		}

		/// <summary>
		/// Gets if the list follows the names a request gives of the properties and files it wants: only for a website's ID
		/// asking to sign in, whose request has the form the server's sign-in gives, see
		/// <see cref="SignInRequest.IsSignInPetition"/>. Then the server gives the website's page only what is named.
		/// </summary>
		/// <param name="Requestor">Whether the one who asks has a website's ID.</param>
		/// <param name="PetitionId">The request's petition ID.</param>
		/// <param name="ContentToSign">What the request asks to have signed.</param>
		/// <returns>If the names are followed.</returns>
		public static bool HonoursHints(RequestorDomain Requestor, string? PetitionId, byte[]? ContentToSign)
		{
			return Requestor.IsDomainId && SignInRequest.IsSignInPetition(PetitionId, ContentToSign);
		}

		/// <summary>
		/// Adds the lines of the details that are shared.
		/// </summary>
		/// <param name="Rows">The lines so far.</param>
		/// <param name="IdProperties">The properties of the user's ID.</param>
		/// <param name="RequestedProperties">The names of the properties the request names, or null for the whole ID.</param>
		private static void AddDetails(List<SharedRow> Rows, IEnumerable<(string? Name, string? Value)> IdProperties,
			IEnumerable<string?>? RequestedProperties)
		{
			HashSet<string>? Asked = RequestedProperties is null
				? null
				: new HashSet<string>(RequestedProperties.OfType<string>(), StringComparer.Ordinal);
			HashSet<string> Seen = new(StringComparer.Ordinal);
			List<string> Shared = [];

			foreach ((string? Name, string? Value) in IdProperties)
			{
				if (string.IsNullOrEmpty(Name) || string.IsNullOrWhiteSpace(Value) || !Seen.Add(Name))
					continue;

				if (Asked is null || Asked.Contains(Name))
					Shared.Add(Name);
			}

			HashSet<string> SharedSet = new(Shared, StringComparer.Ordinal);

			foreach ((SharedRowKind Kind, string[] Names) in groups)
			{
				string[] Covered = [.. Names.Where(SharedSet.Contains)];
				if (Covered.Length > 0)
					Rows.Add(new SharedRow(Kind, Covered));
			}

			string[] Others = [.. Shared.Where(Name => !groupedNames.Contains(Name))];

			if (Asked is null)
			{
				string[] Listed = [.. Others.Where(Name => !unlistedNames.Contains(Name))];
				if (Listed.Length > 0)
					Rows.Add(new SharedRow(SharedRowKind.OtherDetails, Listed));
			}
			else
			{
				foreach (string Name in Others)
					Rows.Add(new SharedRow(SharedRowKind.AsRequested, [Name]));
			}
		}

		/// <summary>
		/// Adds the line of the photo and attached files that are shared, if any are.
		/// </summary>
		/// <param name="Rows">The lines so far.</param>
		/// <param name="IdAttachments">The files attached to the user's ID.</param>
		/// <param name="RequestedAttachments">The names of the files the request names, or null for every file.</param>
		private static void AddFiles(List<SharedRow> Rows, IEnumerable<(string? FileName, string? ContentType)> IdAttachments,
			IEnumerable<string?>? RequestedAttachments)
		{
			HashSet<string>? Asked = RequestedAttachments is null
				? null
				: new HashSet<string>(RequestedAttachments.OfType<string>(), StringComparer.Ordinal);
			List<string> Shared = [];
			bool HasPhoto = false;
			bool HasOtherFiles = false;

			foreach ((string? FileName, string? ContentType) in IdAttachments)
			{
				string Stem = Path.GetFileNameWithoutExtension(FileName ?? string.Empty);

				if (Asked is not null && !Asked.Contains(Stem))
					continue;

				if (SharedDetailRules.IsPhoto(ContentType))
					HasPhoto = true;
				else
					HasOtherFiles = true;

				Shared.Add(Stem);
			}

			if (HasPhoto && HasOtherFiles)
				Rows.Add(new SharedRow(SharedRowKind.PhotoAndFiles, Shared));
			else if (HasPhoto)
				Rows.Add(new SharedRow(SharedRowKind.Photo, Shared));
			else if (HasOtherFiles)
				Rows.Add(new SharedRow(SharedRowKind.AttachedFiles, Shared));
		}
	}
}
