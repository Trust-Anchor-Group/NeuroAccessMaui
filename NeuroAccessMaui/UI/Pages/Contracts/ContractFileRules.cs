using System.Globalization;
using System.Net;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// Rules for files uploaded to a contract to fill its file parameters: if a chosen file fits a parameter, which of the
	/// contract's files fills a parameter, which required files are missing, how a file's size reads, and how a file opens.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A file parameter's value is the name of a file uploaded to the same contract. Only the contract's creator can upload
	/// files, after creating the contract and before anyone signs it. The Neuron keeps a file under its name as a web
	/// address encodes it, so a space comes back as <c>+</c>; names are compared after decoding.
	/// </para>
	/// <para>
	/// The Neuron checks only that a required value is there and that its extension fits the content type, so the app checks
	/// the rest, such as the size, itself. Plain .NET without MAUI or the contracts library, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class ContractFileRules
	{
		/// <summary>
		/// Checks if a file fits a file parameter: it has content, its type is one the parameter takes, it is no larger than
		/// the user's server and the parameter take and no smaller than the parameter takes, and a picture is within the
		/// parameter's width and height.
		/// </summary>
		/// <param name="ContentType">The file's content type, such as <c>text/xml</c>.</param>
		/// <param name="Size">The file's size, in bytes.</param>
		/// <param name="Width">A picture's width in pixels, or null when the file isn't a picture that can be read.</param>
		/// <param name="Height">A picture's height in pixels, or null when the file isn't a picture that can be read.</param>
		/// <param name="Limits">What the parameter and the server take.</param>
		/// <returns>If the file fits, or the first thing that doesn't.</returns>
		public static ContractFileFit Check(string? ContentType, long Size, int? Width, int? Height, ContractFileLimits Limits)
		{
			if (Size <= 0)
				return ContractFileFit.Empty;

			if (!ContractIdFileRules.Matches(ContentType, Limits.ContentType))
				return ContractFileFit.WrongType;

			if (Limits.ServerMaxSize is long ServerMax && ServerMax > 0 && Size > ServerMax)
				return ContractFileFit.TooLargeToSend;

			if (Limits.MaxSize is int MaxSize && Size > MaxSize)
				return ContractFileFit.TooLarge;

			if (Limits.MinSize is int MinSize && Size < MinSize)
				return ContractFileFit.TooSmall;

			if (!Limits.LimitsPictureSize)
				return ContractFileFit.Fits;

			if (Width is not int PictureWidth || Height is not int PictureHeight || PictureWidth <= 0 || PictureHeight <= 0)
				return ContractFileFit.PictureUnreadable;

			if (Limits.MinWidth is int MinWidth && PictureWidth < MinWidth)
				return ContractFileFit.TooNarrow;

			if (Limits.MaxWidth is int MaxWidth && PictureWidth > MaxWidth)
				return ContractFileFit.TooWide;

			if (Limits.MinHeight is int MinHeight && PictureHeight < MinHeight)
				return ContractFileFit.TooShort;

			if (Limits.MaxHeight is int MaxHeight && PictureHeight > MaxHeight)
				return ContractFileFit.TooTall;

			return ContractFileFit.Fits;
		}

		/// <summary>
		/// Gets a file's name as the user named it, from the name the Neuron keeps it under, where a web address's encoding
		/// turned a space into <c>+</c> and other signs into <c>%</c> and two hexadecimal digits.
		/// </summary>
		/// <param name="StoredName">The name the Neuron keeps the file under.</param>
		/// <returns>The decoded name, or an empty string.</returns>
		public static string DecodeName(string? StoredName)
		{
			if (string.IsNullOrEmpty(StoredName))
				return string.Empty;

			try
			{
				return WebUtility.UrlDecode(StoredName);
			}
			catch (Exception)
			{
				return StoredName;
			}
		}

		/// <summary>
		/// Finds the contract's file that fills a file parameter: the first whose decoded name is the parameter's value.
		/// Case doesn't matter.
		/// </summary>
		/// <param name="StoredNames">The names the Neuron keeps the contract's files under, in the contract's order.</param>
		/// <param name="Value">The parameter's value, the file's name.</param>
		/// <returns>The file's position, or -1 when none fills the parameter.</returns>
		public static int FindFile(IReadOnlyList<string?> StoredNames, string? Value)
		{
			if (string.IsNullOrEmpty(Value))
				return -1;

			for (int i = 0; i < StoredNames.Count; i++)
			{
				if (string.Equals(DecodeName(StoredNames[i]), Value, StringComparison.OrdinalIgnoreCase))
					return i;
			}

			return -1;
		}

		/// <summary>
		/// Checks if a file parameter is missing its file: a required parameter with no value, or a value no file of the
		/// contract has.
		/// </summary>
		/// <param name="Required">If the parameter requires a file.</param>
		/// <param name="Value">The parameter's value, the file's name.</param>
		/// <param name="StoredNames">The names the Neuron keeps the contract's files under.</param>
		/// <returns>If a required file is missing.</returns>
		public static bool IsRequiredFileMissing(bool Required, string? Value, IReadOnlyList<string?> StoredNames)
		{
			return Required && FindFile(StoredNames, Value) < 0;
		}

		/// <summary>
		/// Checks if files can still be added to a contract: only by its creator, before anyone has signed it, while it is
		/// proposed or approved.
		/// </summary>
		/// <param name="IsCreator">If the user created the contract.</param>
		/// <param name="IsProposedOrApproved">If the contract is proposed or approved.</param>
		/// <param name="SignatureCount">How many have signed it.</param>
		/// <returns>If the user can add files.</returns>
		public static bool CanAddFiles(bool IsCreator, bool IsProposedOrApproved, int SignatureCount)
		{
			return IsCreator && IsProposedOrApproved && SignatureCount == 0;
		}

		/// <summary>
		/// Checks if a file is opened in the app's XML viewer, rather than in another app: XML, by its content type.
		/// </summary>
		/// <param name="ContentType">The file's content type.</param>
		/// <returns>If the file is XML.</returns>
		public static bool OpensAsXml(string? ContentType)
		{
			if (string.IsNullOrWhiteSpace(ContentType))
				return false;

			string Type = ContentType.Trim();
			int Semicolon = Type.IndexOf(';');
			if (Semicolon >= 0)
				Type = Type[..Semicolon].Trim();

			return string.Equals(Type, "text/xml", StringComparison.OrdinalIgnoreCase) ||
				string.Equals(Type, "application/xml", StringComparison.OrdinalIgnoreCase) ||
				Type.EndsWith("+xml", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Writes a size in bytes for people: bytes below a kilobyte, kilobytes below a megabyte, then megabytes, with one
		/// decimal below ten and none above, as "512 B", "17 KB", "1.5 MB" or "20 MB".
		/// </summary>
		/// <param name="Bytes">The size, in bytes.</param>
		/// <param name="Culture">The culture whose decimal sign is used.</param>
		/// <returns>The size as text.</returns>
		public static string FormatSize(long Bytes, CultureInfo Culture)
		{
			const double Kilobyte = 1024;
			const double Megabyte = Kilobyte * 1024;

			if (Bytes < Kilobyte)
				return Math.Max(0, Bytes).ToString(Culture) + " B";

			if (Bytes < Megabyte)
				return FormatUnits(Bytes / Kilobyte, Culture) + " KB";

			return FormatUnits(Bytes / Megabyte, Culture) + " MB";
		}

		/// <summary>
		/// Writes a number of units with one decimal below ten and none above, without a trailing zero.
		/// </summary>
		/// <param name="Units">The number.</param>
		/// <param name="Culture">The culture whose decimal sign is used.</param>
		/// <returns>The number as text.</returns>
		private static string FormatUnits(double Units, CultureInfo Culture)
		{
			return Units < 10
				? Math.Round(Units, 1, MidpointRounding.AwayFromZero).ToString("0.#", Culture)
				: Math.Round(Units, MidpointRounding.AwayFromZero).ToString("0", Culture);
		}
	}
}
