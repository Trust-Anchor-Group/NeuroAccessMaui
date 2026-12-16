using System.Globalization;
using System.Text;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// Chooses how a detail of a contract is marked where the contract's text shows it: an encrypted value, a value that
	/// isn't saved in the contract, a value from a signer's ID and a place each get a mark of their own. Also names the
	/// details that are taken from IDs, such as "Seller's name".
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI or the contracts library, so unit tests can link it. Nothing here is tied to a template.
	/// </remarks>
	public static class ContractDetailMarkRules
	{
		/// <summary>
		/// Chooses how a detail is marked.
		/// </summary>
		/// <param name="Facts">What is known about the detail.</param>
		/// <returns>How the detail is marked.</returns>
		public static ContractDetailMarkKind KindOf(ContractDetailFacts Facts)
		{
			// A value from an ID is in the clear for everyone once its signer has signed, whatever protects the parameter.
			if (Facts.IsRoleReference)
			{
				if (!Facts.HasValue)
					return ContractDetailMarkKind.RoleUnsigned;

				return Facts.IsFile ? ContractDetailMarkKind.RoleFile : ContractDetailMarkKind.RoleSigned;
			}

			switch (Facts.Protection)
			{
				case ContractDetailProtection.Encrypted:
					if (Facts.HasValue)
						return ContractDetailMarkKind.EncryptedValue;

					// Only a value that is there, but can't be read without the key, is hidden. One nobody filled in is a blank:
					// it is encrypted too, so with the key it reads as empty.
					return !Facts.IsCreating && Facts.HasProtectedValue && !Facts.HasKey
						? ContractDetailMarkKind.EncryptedHidden
						: ContractDetailMarkKind.Missing;

				case ContractDetailProtection.Transient:
					// Once the contract exists, nobody can see the value, not even the person who created it.
					if (!Facts.IsCreating)
						return ContractDetailMarkKind.TransientNotSaved;

					return Facts.HasValue ? ContractDetailMarkKind.TransientValue : ContractDetailMarkKind.Missing;

				default:
					if (!Facts.HasValue)
						return ContractDetailMarkKind.Missing;

					return Facts.IsPlace ? ContractDetailMarkKind.Geo : ContractDetailMarkKind.Plain;
			}
		}

		/// <summary>
		/// Checks if a detail can get a mark of its own at all, before what is known about it is worked out: a value from a
		/// signer's ID, an encrypted value, a value that isn't saved, and a place can. Any other detail is shown as it is.
		/// </summary>
		/// <param name="IsRoleReference">If the value is taken from a signer's ID.</param>
		/// <param name="Protection">How the value is kept in the contract.</param>
		/// <param name="IsPlace">If the value is a place.</param>
		/// <returns>If the detail can be marked.</returns>
		public static bool CanBeMarked(bool IsRoleReference, ContractDetailProtection Protection, bool IsPlace)
		{
			return IsRoleReference || Protection != ContractDetailProtection.Normal || IsPlace;
		}

		/// <summary>
		/// Chooses how a detail is marked, with the words for the mark and for the sheet a tap on it opens.
		/// </summary>
		/// <param name="Facts">What is known about the detail.</param>
		/// <param name="Wording">The words, in the user's language.</param>
		/// <returns>The mark.</returns>
		public static ContractDetailMark Choose(ContractDetailFacts Facts, ContractDetailWording Wording)
		{
			ContractDetailMarkKind Kind = KindOf(Facts);
			string Label = Facts.Label;
			string Value = Facts.Value ?? string.Empty;
			string Role = Facts.Role ?? string.Empty;

			// The person creating the contract invites the others, who get the key with the invitation. Anyone reading the
			// contract later only learns that the key is needed.
			string EncryptedNote = Facts.IsCreating ? Wording.EncryptedNote : Wording.EncryptedNoteReader;

			return Kind switch
			{
				ContractDetailMarkKind.EncryptedValue => new ContractDetailMark(Facts.Name, Kind, Value,
					Format(Wording.EncryptedSpoken, Label), Format(Wording.TitleWithValue, Label, Value), Wording.OnlyPeopleInContract,
					EncryptedNote),

				ContractDetailMarkKind.EncryptedHidden => new ContractDetailMark(Facts.Name, Kind, Wording.Hidden,
					Format(Wording.HiddenSpoken, Label), Label, Wording.HiddenFromYou, EncryptedNote),

				ContractDetailMarkKind.TransientValue => new ContractDetailMark(Facts.Name, Kind, Value,
					Format(Wording.NotSavedSpoken, Label), Format(Wording.TitleWithValue, Label, Value), Wording.NotSavedInContract,
					Wording.TransientNote),

				ContractDetailMarkKind.TransientNotSaved => new ContractDetailMark(Facts.Name, Kind, Wording.NotSaved,
					Format(Wording.NotSavedSpoken, Label), Label, Wording.NotSavedInContract, Wording.TransientNote),

				ContractDetailMarkKind.RoleUnsigned => new ContractDetailMark(Facts.Name, Kind, Label,
					Format(Wording.RoleSpoken, Label), Label, Format(Wording.WhenRoleSigns, Role), Format(Wording.RoleNote, Role)),

				ContractDetailMarkKind.RoleSigned => new ContractDetailMark(Facts.Name, Kind, Value,
					Format(Wording.RoleSpoken, Label), Format(Wording.TitleWithValue, Label, Value), Format(Wording.FromRoleId, Role),
					Format(Wording.RoleNote, Role)),

				// A file shows what it is in the text, and a tap opens the file itself.
				ContractDetailMarkKind.RoleFile => new ContractDetailMark(Facts.Name, Kind, Label,
					Facts.IsImageFile ? Format(Wording.ImageFileSpoken, Label) : Format(Wording.OtherFileSpoken, Label, Facts.FileType ?? string.Empty),
					Label, Format(Wording.FromRoleId, Role), Format(Wording.RoleNote, Role)),

				ContractDetailMarkKind.Geo => ChoosePlace(Facts, Value, Wording),

				ContractDetailMarkKind.Plain => new ContractDetailMark(Facts.Name, Kind, Value, Value, Label, string.Empty,
					string.Empty),

				_ => new ContractDetailMark(Facts.Name, Kind, Label, Label, Label, string.Empty, string.Empty)
			};
		}

		/// <summary>
		/// Makes the mark of a place: the coordinates as the text shows them, said with the label and the coordinates, and a
		/// map sheet titled with the label.
		/// </summary>
		/// <remarks>
		/// The line under the sheet's title is the coordinates as <see cref="ContractGeoText.FormatCoordinates"/> writes them,
		/// which is also what the sheet copies and where it puts the map's pin.
		/// <see cref="ContractGeoText.TryParseCoordinates"/> reads them back.
		/// </remarks>
		/// <param name="Facts">What is known about the place.</param>
		/// <param name="Value">The place as the text shows it.</param>
		/// <param name="Wording">The words, in the user's language.</param>
		/// <returns>The mark.</returns>
		private static ContractDetailMark ChoosePlace(ContractDetailFacts Facts, string Value, ContractDetailWording Wording)
		{
			(double Latitude, double Longitude) = Facts.Place ?? (0.0, 0.0);
			string Coordinates = ContractGeoText.FormatCoordinates(Latitude, Longitude);

			return new ContractDetailMark(Facts.Name, ContractDetailMarkKind.Geo, Value,
				Format(Wording.GeoSpoken, Facts.Label, Coordinates), Facts.Label, Coordinates, string.Empty);
		}

		/// <summary>
		/// Gets the name of the app's text that names a property of an ID, such as "Name" for <c>FULLNAME</c>, or a file of an
		/// ID, such as "Photo of face" for <c>ProfilePhoto</c>, for the details a contract takes from its signers' IDs.
		/// </summary>
		/// <param name="Property">The property, such as <c>FIRST</c>, <c>FULLADDR</c>, <c>ORGNAME</c> or
		/// <c>ProfilePhoto</c>.</param>
		/// <returns>The name of the text, or null when the app has no name of its own for the property.</returns>
		public static string? PropertyLabelKey(string? Property)
		{
			if (string.IsNullOrWhiteSpace(Property))
				return null;

			string Name = Property.Trim().ToUpperInvariant();

			string? Key = Name switch
			{
				"FULLNAME" => nameof(AppResources.Name),
				"JID" => nameof(AppResources.ContactChatAddress),
				"FULLADDR" => nameof(AppResources.Address),
				"FULLORGADDR" => nameof(AppResources.OrgAddress),
				"ORGNAME" => nameof(AppResources.OrgName),
				"ORGNR" => nameof(AppResources.OrgNumber),
				"ORGDEPT" => nameof(AppResources.OrgDepartment),
				"ORGROLE" => nameof(AppResources.OrgRole),
				"ORGADDR" => nameof(AppResources.OrgAddress),
				"ORGADDR2" => nameof(AppResources.OrgAddress2),
				"ORGAREA" => nameof(AppResources.OrgArea),
				"ORGCITY" => nameof(AppResources.OrgCity),
				"ORGZIP" => nameof(AppResources.OrgZipCode),
				"ORGREGION" => nameof(AppResources.OrgRegion),
				"ORGCOUNTRY" => nameof(AppResources.OrgCountry),
				_ => null
			};

			return Key ?? KycDetailNames.KeyOf(Name) ?? ContractIdFileRules.LabelKey(Property);
		}

		/// <summary>
		/// Writes a label in sentence case, to stand in the middle of a phrase such as "Seller's name": each capitalised word
		/// gets a small first letter. Words with other capitals, such as "ID" or "E-Mail", are kept, and so is the label in a
		/// language that writes nouns with a capital letter.
		/// </summary>
		/// <param name="Label">The label, such as "Zip or Postal Code".</param>
		/// <param name="Culture">The language the label is in.</param>
		/// <returns>The label in sentence case, such as "zip or postal code".</returns>
		public static string SentenceCase(string Label, CultureInfo Culture)
		{
			if (string.IsNullOrEmpty(Label) || KeepsNounCapitals(Culture))
				return Label;

			StringBuilder Result = new(Label.Length);
			int i = 0;

			while (i < Label.Length)
			{
				if (char.IsWhiteSpace(Label[i]))
				{
					Result.Append(Label[i++]);
					continue;
				}

				int Start = i;
				while (i < Label.Length && !char.IsWhiteSpace(Label[i]))
					i++;

				Result.Append(LowerIfCapitalised(Label[Start..i], Culture));
			}

			return Result.ToString();
		}

		/// <summary>
		/// Checks if the value of a detail from a role's ID is taken from the user's own ID: when the user signs in the role,
		/// as its first signer. The person creating a contract signs it first, so they are the first signer of their role.
		/// </summary>
		/// <param name="SignsInRole">If the user signs in the role.</param>
		/// <param name="Index">Which signer of the role the value is taken from, from 1.</param>
		/// <returns>If the value is taken from the user's own ID.</returns>
		public static bool IsFromOwnId(bool SignsInRole, int Index)
		{
			return SignsInRole && Index <= 1;
		}

		/// <summary>
		/// Checks if the user is warned that their ID lacks a detail a role requires.
		/// </summary>
		/// <param name="IsFromOwnId">If the detail is taken from the user's own ID.</param>
		/// <param name="Required">If the role requires the detail.</param>
		/// <param name="IdHasDetail">If the user's ID has the detail.</param>
		/// <returns>If the user is warned.</returns>
		public static bool WarnsMissing(bool IsFromOwnId, bool Required, bool IdHasDetail)
		{
			return IsFromOwnId && Required && !IdHasDetail;
		}

		/// <summary>
		/// Checks if a language writes nouns with a capital letter, as German does, so labels keep their capitals.
		/// </summary>
		/// <param name="Culture">The language.</param>
		/// <returns>If nouns keep their capitals.</returns>
		private static bool KeepsNounCapitals(CultureInfo Culture)
		{
			return string.Equals(Culture.TwoLetterISOLanguageName, "de", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gives a word a small first letter when only its first letter is a capital.
		/// </summary>
		/// <param name="Word">The word.</param>
		/// <param name="Culture">The language the word is in.</param>
		/// <returns>The word.</returns>
		private static string LowerIfCapitalised(string Word, CultureInfo Culture)
		{
			if (!char.IsUpper(Word[0]))
				return Word;

			for (int i = 1; i < Word.Length; i++)
			{
				if (char.IsUpper(Word[i]))
					return Word;
			}

			return char.ToLower(Word[0], Culture) + Word[1..];
		}

		/// <summary>
		/// Fills in a format with the user's culture.
		/// </summary>
		/// <param name="Template">The format.</param>
		/// <param name="Args">The values.</param>
		/// <returns>The text.</returns>
		private static string Format(string Template, params object[] Args)
		{
			return string.Format(CultureInfo.CurrentCulture, Template, Args);
		}
	}
}
