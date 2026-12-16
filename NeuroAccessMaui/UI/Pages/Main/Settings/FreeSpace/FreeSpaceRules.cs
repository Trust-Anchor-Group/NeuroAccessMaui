using System.Globalization;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace
{
	/// <summary>
	/// Decides what Free up space removes from the phone and what it keeps, and how it says so. It removes saved pictures and
	/// attachments, which download again when they are opened. It keeps the pictures of the user's own ID, which Show my ID
	/// needs also without a connection, the provider's branding and downloaded ID forms, which the app refreshes on its own,
	/// and it never removes an ID application: an unfinished one is only deleted when the user asks for it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Saved files are told apart by the parent id they are saved under:
	/// the user's ID pictures under the ID's id, branding under the provider's publish-subscribe address, the note that a
	/// provider has no branding under its domain, and ID forms under <see cref="IdFormsParentPrefix"/> and the domain.
	/// </remarks>
	public static class FreeSpaceRules
	{
		/// <summary>
		/// The start of the parent id that downloaded ID forms are saved under. The provider's domain follows it.
		/// </summary>
		public const string IdFormsParentPrefix = "KycProcess:";

		private const long kilobyte = 1024;
		private const long megabyte = kilobyte * 1024;
		private const double unitStep = 1024;

		/// <summary>
		/// Gets the kind of a saved file from the parent id it is saved under.
		/// </summary>
		/// <param name="ParentId">The parent id the file is saved under, if any.</param>
		/// <param name="BrandingParentId">The parent id the provider's branding is saved under: the provider's
		/// publish-subscribe address, or null if it is not known.</param>
		/// <param name="Domain">The provider's domain, or null if it is not known.</param>
		/// <param name="IdentityId">The id of the user's ID in use, or null if there is none.</param>
		/// <param name="ApplicationId">The id of the user's ID application in use, or null if there is none.</param>
		/// <returns>The kind of data. A file that is none of the others is a picture or an attachment.</returns>
		public static SavedDataKind KindOf(string? ParentId, string? BrandingParentId, string? Domain, string? IdentityId, string? ApplicationId)
		{
			if (string.IsNullOrWhiteSpace(ParentId))
				return SavedDataKind.ImagesAndFiles;

			if (ParentId.StartsWith(IdFormsParentPrefix, StringComparison.OrdinalIgnoreCase))
				return SavedDataKind.IdForms;

			if (SameId(ParentId, IdentityId) || SameId(ParentId, ApplicationId))
				return SavedDataKind.OwnIdPictures;

			if (SameId(ParentId, BrandingParentId) || SameId(ParentId, Domain))
				return SavedDataKind.Branding;

			return SavedDataKind.ImagesAndFiles;
		}

		/// <summary>
		/// Checks if Free up space removes a kind of data.
		/// </summary>
		/// <param name="Kind">The kind of data.</param>
		/// <returns>true only for pictures and attachments.</returns>
		public static bool Removes(SavedDataKind Kind)
		{
			return Kind == SavedDataKind.ImagesAndFiles;
		}

		/// <summary>
		/// Checks if Free up space shows the user's latest ID application, with the choice to continue or delete it. It does
		/// for an application that is saved on the phone and not sent; one that is sent belongs to the provider's review.
		/// </summary>
		/// <param name="Stage">Where the latest application is, as the ID card sees it.</param>
		/// <returns>true for an unfinished application.</returns>
		public static bool ShowsApplication(IdCardApplicationStage Stage)
		{
			return Stage == IdCardApplicationStage.Draft;
		}

		/// <summary>
		/// Checks, just before deleting, that the application the user chose to delete is still the unfinished one the page
		/// showed. It may have been sent, or replaced, since the page read it.
		/// </summary>
		/// <param name="Stage">Where the latest application is now, as the ID card sees it.</param>
		/// <param name="CurrentObjectId">The stored id of the latest application now, if any.</param>
		/// <param name="ShownObjectId">The stored id of the application the page showed.</param>
		/// <returns>true if the latest application is still unsent and is the one shown.</returns>
		public static bool MayDeleteApplication(IdCardApplicationStage Stage, string? CurrentObjectId, string? ShownObjectId)
		{
			return ShowsApplication(Stage) &&
				!string.IsNullOrEmpty(ShownObjectId) &&
				string.Equals(CurrentObjectId, ShownObjectId, StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets how far the user got in an application, in whole percent.
		/// </summary>
		/// <param name="Progress">The progress, from 0 to 1.</param>
		/// <returns>The percent, from 0 to 100. An unknown progress counts as 0.</returns>
		public static int PercentOf(double Progress)
		{
			if (!double.IsFinite(Progress))
				return 0;

			return (int)Math.Round(Math.Clamp(Progress, 0, 1) * 100, MidpointRounding.AwayFromZero);
		}

		/// <summary>
		/// Gets a size in bytes as people read it: whole kilobytes below a megabyte, megabytes with one decimal below ten
		/// megabytes and whole ones above, and gigabytes with one decimal. A few bytes count as one kilobyte, so something saved
		/// never reads as nothing, and a value that rounds up to 1024 is written in the next unit, so it reads "1 MB" rather
		/// than "1024 KB".
		/// </summary>
		/// <param name="Bytes">The size in bytes.</param>
		/// <param name="Culture">The culture whose digits and decimal separator are used.</param>
		/// <returns>The number and its unit.</returns>
		public static SizeAmount SizeOf(long Bytes, IFormatProvider Culture)
		{
			if (Bytes <= 0)
				return new SizeAmount(0.ToString(Culture), SizeUnit.Kilobytes);

			long Kilobytes = Math.Max(1, (Bytes + kilobyte - 1) / kilobyte);
			if (Kilobytes < unitStep)
				return new SizeAmount(Kilobytes.ToString(Culture), SizeUnit.Kilobytes);

			double Megabytes = RoundForReading((double)Bytes / megabyte);
			if (Megabytes < unitStep)
				return new SizeAmount(Megabytes.ToString("0.#", Culture), SizeUnit.Megabytes);

			double Gigabytes = Math.Round((double)Bytes / megabyte / unitStep, 1, MidpointRounding.AwayFromZero);
			return new SizeAmount(Gigabytes.ToString("0.#", Culture), SizeUnit.Gigabytes);
		}

		/// <summary>
		/// Rounds a number of megabytes as it is shown: to one decimal below ten, and to whole numbers above.
		/// </summary>
		/// <param name="Value">The number.</param>
		/// <returns>The rounded number.</returns>
		private static double RoundForReading(double Value)
		{
			return Value < 10
				? Math.Round(Value, 1, MidpointRounding.AwayFromZero)
				: Math.Round(Value, MidpointRounding.AwayFromZero);
		}

		/// <summary>
		/// Checks if two ids are the same, ignoring case, as the saved files compare them.
		/// </summary>
		/// <param name="Id">An id.</param>
		/// <param name="Other">The other id, if known.</param>
		/// <returns>true if both are known and the same.</returns>
		private static bool SameId(string Id, string? Other)
		{
			return !string.IsNullOrWhiteSpace(Other) && string.Equals(Id.Trim(), Other.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}
}
