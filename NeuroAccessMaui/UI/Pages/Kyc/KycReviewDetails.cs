using System;
using System.Collections.Generic;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Turns the automatic check of an application into what the user sees while details are still open: the details and
	/// photos it could not confirm, and those it confirmed, by the names the form uses.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Each detail is listed once: the three birth date parts are one date, and a photo is known by its file name without the
	/// extension, which is the mapping of its field. A detail that is open is never also listed as confirmed. The chat address
	/// and the device the app adds, and the ID's own attributes the server adds, such as its state, are technical, not
	/// details the user gave, so they are left out (<see cref="IdCardStateMapper.TechnicalClaims"/>), as they are when deciding
	/// if details are open.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycReviewDetails
	{
		/// <summary>
		/// Builds the details still open and those confirmed.
		/// </summary>
		/// <param name="Review">The automatic check's review, if any.</param>
		/// <param name="NameOf">Gets the friendly name of a detail by its mapping, and if it is a photo. Returns null when it
		/// knows none, and the mapping is shown.</param>
		/// <returns>The details.</returns>
		public static KycReviewDetailList Build(ApplicationReview? Review, Func<string, bool, string?> NameOf)
		{
			if (Review is null)
				return KycReviewDetailList.Empty;

			HashSet<string> Seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			List<KycReviewDetailItem> Open = new List<KycReviewDetailItem>();
			List<KycReviewDetailItem> Confirmed = new List<KycReviewDetailItem>();

			AddClaims(Open, Seen, Review.UnvalidatedClaims, NameOf);
			AddPhotos(Open, Seen, Review.UnvalidatedPhotos, NameOf);
			AddClaims(Confirmed, Seen, Review.ValidatedClaims, NameOf);
			AddPhotos(Confirmed, Seen, Review.ValidatedPhotos, NameOf);

			return new KycReviewDetailList(Open, Confirmed);
		}

		/// <summary>
		/// Adds details by their claims, unless they are listed already or technical.
		/// </summary>
		/// <param name="Items">The list to add to.</param>
		/// <param name="Seen">The mappings listed so far.</param>
		/// <param name="Claims">The claims.</param>
		/// <param name="NameOf">Gets the friendly name of a detail.</param>
		private static void AddClaims(List<KycReviewDetailItem> Items, HashSet<string> Seen, string[]? Claims, Func<string, bool, string?> NameOf)
		{
			foreach (string? Claim in Claims ?? Array.Empty<string>())
			{
				if (!IdCardStateMapper.IsUserDetail(Claim))
					continue;

				Add(Items, Seen, KycNeedsChanges.NormalizeClaim(Claim), false, NameOf);
			}
		}

		/// <summary>
		/// Adds photos by their file names, unless they are listed already.
		/// </summary>
		/// <param name="Items">The list to add to.</param>
		/// <param name="Seen">The mappings listed so far.</param>
		/// <param name="Photos">The file names.</param>
		/// <param name="NameOf">Gets the friendly name of a photo.</param>
		private static void AddPhotos(List<KycReviewDetailItem> Items, HashSet<string> Seen, string[]? Photos, Func<string, bool, string?> NameOf)
		{
			foreach (string? Photo in Photos ?? Array.Empty<string>())
			{
				if (string.IsNullOrWhiteSpace(Photo))
					continue;

				Add(Items, Seen, KycNeedsChanges.PhotoMappingOf(Photo, Photo), true, NameOf);
			}
		}

		/// <summary>
		/// Adds a detail, unless it is listed already.
		/// </summary>
		/// <param name="Items">The list to add to.</param>
		/// <param name="Seen">The mappings listed so far.</param>
		/// <param name="Mapping">The mapping of the detail.</param>
		/// <param name="IsPhoto">If the detail is a photo.</param>
		/// <param name="NameOf">Gets the friendly name of a detail.</param>
		private static void Add(List<KycReviewDetailItem> Items, HashSet<string> Seen, string Mapping, bool IsPhoto, Func<string, bool, string?> NameOf)
		{
			if (Mapping.Length == 0 || !Seen.Add(Mapping))
				return;

			string? Name = NameOf(Mapping, IsPhoto);
			string Title = string.IsNullOrWhiteSpace(Name) ? Mapping : Name.Trim();
			Items.Add(new KycReviewDetailItem(Title, Mapping, IsPhoto));
		}
	}
}
