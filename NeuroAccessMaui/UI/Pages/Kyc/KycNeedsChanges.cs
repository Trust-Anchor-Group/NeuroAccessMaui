using System;
using System.Collections.Generic;
using System.IO;
using NeuroAccessMaui.Services.Identity;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Turns a review that asks for changes into what the user sees: one item per detail or photo the reviewer named, with
	/// the reviewer's reason, or the reviewer's message on its own when the review names no detail.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Details with reasons come first, then photos with reasons, then the details and photos the review only names. Each
	/// detail is listed once: the three birth date parts are one date, and a photo is known by its file name without the
	/// extension, which is the mapping of its field.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycNeedsChanges
	{
		/// <summary>
		/// The mapping of a birth date, which stands for its three parts.
		/// </summary>
		public const string BirthDateMapping = "BDATE";

		private const string representativeBirthDateMapping = "ORGREPBDATE";

		/// <summary>
		/// Builds what the user is asked to change.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <param name="FindLabel">Finds the label the form uses for a mapping, or returns null when the form has no such
		/// detail.</param>
		/// <param name="CanOpen">Tells if the form can open the detail with a mapping, so the user can change it.</param>
		/// <param name="FormatReason">Puts a reviewer's reason in words, for example in quotes. When null, the reason is
		/// shown as it is.</param>
		/// <returns>The details to change, or the message.</returns>
		public static KycNeedsChangesList Build(ApplicationReview? Review, Func<string, string?> FindLabel, Func<string, bool> CanOpen,
			Func<string, string>? FormatReason = null)
		{
			if (Review is null)
				return KycNeedsChangesList.Empty;

			List<KycReviewIssueItem> Items = new List<KycReviewIssueItem>();
			HashSet<string> Seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (ApplicationReviewClaimDetail? Detail in Review.InvalidClaimDetails ?? Array.Empty<ApplicationReviewClaimDetail>())
			{
				if (Detail is null)
					continue;

				string Mapping = NormalizeClaim(Detail.Claim);
				Add(Items, Seen, Mapping, Detail.DisplayName, Detail.Reason, false, FindLabel, CanOpen, FormatReason);
			}

			foreach (ApplicationReviewPhotoDetail? Detail in Review.InvalidPhotoDetails ?? Array.Empty<ApplicationReviewPhotoDetail>())
			{
				if (Detail is null)
					continue;

				string Mapping = PhotoMappingOf(Detail.FileName, Detail.DisplayName);
				string Fallback = string.IsNullOrWhiteSpace(Detail.DisplayName) ? Detail.FileName : Detail.DisplayName;
				Add(Items, Seen, Mapping, Fallback, Detail.Reason, true, FindLabel, CanOpen, FormatReason);
			}

			foreach (string? Claim in Review.InvalidClaims ?? Array.Empty<string>())
			{
				if (string.IsNullOrWhiteSpace(Claim))
					continue;

				string Mapping = NormalizeClaim(Claim);
				Add(Items, Seen, Mapping, Claim, null, false, FindLabel, CanOpen, FormatReason);
			}

			foreach (string? Photo in Review.InvalidPhotos ?? Array.Empty<string>())
			{
				if (string.IsNullOrWhiteSpace(Photo))
					continue;

				string Mapping = PhotoMappingOf(Photo, Photo);
				Add(Items, Seen, Mapping, Photo, null, true, FindLabel, CanOpen, FormatReason);
			}

			return new KycNeedsChangesList(Items, Review.Message);
		}

		/// <summary>
		/// Gets the mapping of a named claim: the claim itself, with the parts of a birth date taken as the whole date.
		/// </summary>
		/// <param name="Claim">The claim as the review names it, such as <c>ADDR</c> or <c>BYEAR</c>.</param>
		/// <returns>The mapping, or an empty string when the claim is empty.</returns>
		public static string NormalizeClaim(string? Claim)
		{
			string Key = Claim?.Trim() ?? string.Empty;

			if (Key.Equals("BDAY", StringComparison.OrdinalIgnoreCase) ||
				Key.Equals("BMONTH", StringComparison.OrdinalIgnoreCase) ||
				Key.Equals("BYEAR", StringComparison.OrdinalIgnoreCase))
			{
				return BirthDateMapping;
			}

			if (Key.Equals("ORGREPBDAY", StringComparison.OrdinalIgnoreCase) ||
				Key.Equals("ORGREPBMONTH", StringComparison.OrdinalIgnoreCase) ||
				Key.Equals("ORGREPBYEAR", StringComparison.OrdinalIgnoreCase))
			{
				return representativeBirthDateMapping;
			}

			return Key;
		}

		/// <summary>
		/// Gets the mapping of a named photo, which is its file name without the extension.
		/// </summary>
		/// <param name="FileName">The file name the review gives, such as <c>ProfilePhoto.jpg</c>.</param>
		/// <param name="DisplayName">The name the review shows, used when it gives no file name.</param>
		/// <returns>The mapping, or an empty string when neither name is given.</returns>
		public static string PhotoMappingOf(string? FileName, string? DisplayName)
		{
			string Candidate = !string.IsNullOrWhiteSpace(FileName) ? FileName.Trim() : DisplayName?.Trim() ?? string.Empty;
			if (Candidate.Length == 0)
				return string.Empty;

			string BaseName = Path.GetFileNameWithoutExtension(Candidate);
			return string.IsNullOrWhiteSpace(BaseName) ? Candidate : BaseName.Trim();
		}

		/// <summary>
		/// Adds a detail to change, unless it is listed already.
		/// </summary>
		/// <param name="Items">The details listed so far.</param>
		/// <param name="Seen">The mappings, or titles of details without a mapping, listed so far.</param>
		/// <param name="Mapping">The mapping of the detail, or an empty string.</param>
		/// <param name="Fallback">The name to show when the form has no label for the mapping.</param>
		/// <param name="Reason">The reviewer's reason, if any.</param>
		/// <param name="IsPhoto">If the detail is a photo.</param>
		/// <param name="FindLabel">Finds the label the form uses for a mapping.</param>
		/// <param name="CanOpen">Tells if the form can open the detail.</param>
		/// <param name="FormatReason">Puts the reason in words, or null to show it as it is.</param>
		private static void Add(List<KycReviewIssueItem> Items, HashSet<string> Seen, string Mapping, string? Fallback, string? Reason,
			bool IsPhoto, Func<string, string?> FindLabel, Func<string, bool> CanOpen, Func<string, string>? FormatReason)
		{
			string? Label = Mapping.Length > 0 ? FindLabel(Mapping) : null;
			string Title = !string.IsNullOrWhiteSpace(Label) ? Label.Trim() :
				!string.IsNullOrWhiteSpace(Fallback) ? Fallback.Trim() : Mapping;

			if (Title.Length == 0)
				return;

			string SeenKey = Mapping.Length > 0 ? Mapping : "title:" + Title;
			if (!Seen.Add(SeenKey))
				return;

			string Description = string.IsNullOrWhiteSpace(Reason) ? string.Empty : Reason.Trim();
			if (Description.Length > 0 && FormatReason is not null)
				Description = FormatReason(Description);

			bool Opens = Mapping.Length > 0 && CanOpen(Mapping);
			Items.Add(new KycReviewIssueItem(Title, Description, Mapping.Length > 0 ? Mapping : null, Opens, IsPhoto));
		}
	}
}
