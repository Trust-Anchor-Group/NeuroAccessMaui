using NeuroAccessMaui.Resources.Languages;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// Rules for files that a contract takes from its signers' IDs, such as a profile photo, and for files carried in tokens:
	/// which file of an ID the Neuron picks for a role parameter, what the app calls a file of an ID, and the short type
	/// shown for a file, such as "PDF".
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI or the contracts library, so unit tests can link it. Nothing here is tied to a template.
	/// </remarks>
	public static class ContractIdFileRules
	{
		/// <summary>
		/// The longest type shown for a file, such as "JPEG" or "DOCX". A longer one isn't shown.
		/// </summary>
		private const int maxTypeLength = 5;

		/// <summary>
		/// Finds the file of an ID that a role parameter takes when its signer signs, as the Neuron does: the first file, in
		/// the ID's order, whose name is the parameter's property, or whose name without its last extension is, decides. The
		/// file is taken if its content type matches the parameter's pattern, and otherwise no file is, without looking
		/// further. Names are compared without regard to case.
		/// </summary>
		/// <param name="Files">The ID's files, in the ID's order, as file name and content type.</param>
		/// <param name="Property">The parameter's property, such as <c>ProfilePhoto</c>.</param>
		/// <param name="ContentTypePattern">The parameter's content type, such as <c>image/*</c>. Empty matches any.</param>
		/// <returns>The index of the file taken, or -1 when none is.</returns>
		public static int Find(IReadOnlyList<(string? FileName, string? ContentType)> Files, string? Property,
			string? ContentTypePattern)
		{
			if (string.IsNullOrEmpty(Property))
				return -1;

			for (int i = 0; i < Files.Count; i++)
			{
				string FileName = Files[i].FileName ?? string.Empty;

				if (string.Equals(FileName, Property, StringComparison.OrdinalIgnoreCase) ||
					string.Equals(WithoutExtension(FileName), Property, StringComparison.OrdinalIgnoreCase))
				{
					return Matches(Files[i].ContentType, ContentTypePattern) ? i : -1;
				}
			}

			return -1;
		}

		/// <summary>
		/// Checks if a content type matches a role parameter's pattern, as the Neuron does: without a <c>*</c>, the whole
		/// content type must be the pattern; with one, each <c>*</c> stands for any characters, and the whole content type
		/// must match. Case doesn't matter. An empty pattern matches any content type.
		/// </summary>
		/// <param name="ContentType">The file's content type, such as <c>image/jpeg</c>.</param>
		/// <param name="Pattern">The pattern, such as <c>image/*</c>.</param>
		/// <returns>If the content type matches.</returns>
		public static bool Matches(string? ContentType, string? Pattern)
		{
			if (string.IsNullOrEmpty(Pattern))
				return true;

			string Type = ContentType ?? string.Empty;

			if (!Pattern.Contains('*'))
				return string.Equals(Type, Pattern, StringComparison.OrdinalIgnoreCase);

			return MatchesWildcard(Type, Pattern);
		}

		/// <summary>
		/// Gets the name of the app's text that names a file of an ID, such as <c>Attachment_ProfilePhoto</c> for
		/// <c>ProfilePhoto</c> or <c>ProfilePhoto.jpg</c>.
		/// </summary>
		/// <param name="Name">The file's name, or the property of a role parameter that refers to it.</param>
		/// <returns>The name of the text, or null when the app has no name of its own for the file.</returns>
		public static string? LabelKey(string? Name)
		{
			if (string.IsNullOrWhiteSpace(Name))
				return null;

			string Trimmed = Name.Trim();
			string Base = WithoutExtension(Trimmed) ?? Trimmed;

			return Base.ToUpperInvariant() switch
			{
				"PROFILEPHOTO" => nameof(AppResources.Attachment_ProfilePhoto),
				"PASSPORT" => nameof(AppResources.Attachment_Passport),
				"IDCARDFRONT" => nameof(AppResources.Attachment_IdCardFront),
				"IDCARDBACK" => nameof(AppResources.Attachment_IdCardBack),
				"DRIVERLICENSEFRONT" => nameof(AppResources.Attachment_DriverLicenseFront),
				"DRIVERLICENSEBACK" => nameof(AppResources.Attachment_DriverLicenseBack),
				"ORGAOA" => nameof(AppResources.Attachment_ArticleOfAssociation),
				_ => null
			};
		}

		/// <summary>
		/// Gets the short type of a file, as a file tile shows it, such as "PDF": the file name's extension, or else the
		/// content type's subtype, in capitals. A type that is long or has other characters than letters and digits isn't
		/// shown.
		/// </summary>
		/// <param name="ContentType">The file's content type, such as <c>application/pdf</c>.</param>
		/// <param name="FileName">The file's name, such as <c>Rules.pdf</c>.</param>
		/// <returns>The type, or an empty string when none can be shown.</returns>
		public static string TypeText(string? ContentType, string? FileName)
		{
			string? Extension = null;

			if (!string.IsNullOrEmpty(FileName))
			{
				int Dot = FileName.LastIndexOf('.');
				if (Dot > 0)
					Extension = FileName[(Dot + 1)..];
			}

			if (IsShortType(Extension))
				return Extension!.ToUpperInvariant();

			string Subtype = SubtypeOf(ContentType);
			return IsShortType(Subtype) ? Subtype.ToUpperInvariant() : string.Empty;
		}

		/// <summary>
		/// Checks if a content type is that of an image, which the app may show itself, such as <c>image/jpeg</c>. Whether it
		/// can be read is checked when it is shown.
		/// </summary>
		/// <param name="ContentType">The content type.</param>
		/// <returns>If it is an image's.</returns>
		public static bool IsImageType(string? ContentType)
		{
			return ContentType is not null && ContentType.Trim().StartsWith("image/", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets a file name without its last extension, as the Neuron reads it: the text before the last dot, when that dot
		/// isn't the first character.
		/// </summary>
		/// <param name="FileName">The file name.</param>
		/// <returns>The name without the extension, or null when it has none.</returns>
		private static string? WithoutExtension(string FileName)
		{
			int Dot = FileName.LastIndexOf('.');
			return Dot > 0 ? FileName[..Dot] : null;
		}

		/// <summary>
		/// Gets the subtype of a content type, without parameters, a structure suffix or an <c>x-</c> prefix, such as
		/// <c>pdf</c> for <c>application/pdf</c> or <c>svg</c> for <c>image/svg+xml</c>.
		/// </summary>
		/// <param name="ContentType">The content type.</param>
		/// <returns>The subtype, or an empty string.</returns>
		private static string SubtypeOf(string? ContentType)
		{
			if (string.IsNullOrEmpty(ContentType))
				return string.Empty;

			string Type = ContentType;
			int Semicolon = Type.IndexOf(';');
			if (Semicolon >= 0)
				Type = Type[..Semicolon];

			int Slash = Type.IndexOf('/');
			if (Slash < 0)
				return string.Empty;

			string Subtype = Type[(Slash + 1)..].Trim();
			int Plus = Subtype.IndexOf('+');
			if (Plus >= 0)
				Subtype = Subtype[..Plus];

			if (Subtype.StartsWith("x-", StringComparison.OrdinalIgnoreCase))
				Subtype = Subtype[2..];

			return Subtype;
		}

		/// <summary>
		/// Checks if a type is short enough to show, and only letters and digits.
		/// </summary>
		/// <param name="Type">The type.</param>
		/// <returns>If it can be shown.</returns>
		private static bool IsShortType(string? Type)
		{
			if (string.IsNullOrEmpty(Type) || Type.Length > maxTypeLength)
				return false;

			foreach (char Character in Type)
			{
				if (!char.IsAsciiLetterOrDigit(Character))
					return false;
			}

			return true;
		}

		/// <summary>
		/// Checks if a text matches a pattern where each <c>*</c> stands for any characters, from start to end, without
		/// regard to case.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Pattern">The pattern.</param>
		/// <returns>If the whole text matches.</returns>
		private static bool MatchesWildcard(string Text, string Pattern)
		{
			int i = 0;
			int j = 0;
			int StarAt = -1;
			int TextAtStar = 0;

			while (i < Text.Length)
			{
				if (j < Pattern.Length && Pattern[j] == '*')
				{
					// The star first stands for nothing. When the rest doesn't match, it takes one more character.
					StarAt = j++;
					TextAtStar = i;
				}
				else if (j < Pattern.Length && char.ToUpperInvariant(Pattern[j]) == char.ToUpperInvariant(Text[i]))
				{
					i++;
					j++;
				}
				else if (StarAt >= 0)
				{
					j = StarAt + 1;
					i = ++TextAtStar;
				}
				else
					return false;
			}

			while (j < Pattern.Length && Pattern[j] == '*')
				j++;

			return j == Pattern.Length;
		}
	}
}
