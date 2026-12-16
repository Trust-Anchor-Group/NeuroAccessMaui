using System.Collections.Generic;
using System.Linq;
using NeuroAccessMaui.Services.Kyc.Models;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Counts what the user still has to change before an application that needs changes is sent again: each detail or
	/// photo the reviewer named, that the form can open, and whose fields the user has not changed since the review.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A detail the form can't open, such as one read from the document's chip, can't be changed here, so it never holds the
	/// application back. When the app can't tell what changed, because it kept no fingerprints of the values the provider
	/// reviewed, nothing is counted and nothing is held back.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycFixProgress
	{
		/// <summary>
		/// Counts the details and photos left to change.
		/// </summary>
		/// <param name="Items">What the reviewer asked the user to change.</param>
		/// <param name="FieldMappings">The mappings of each field of the form, by field identifier.</param>
		/// <param name="ChangedFieldIds">The fields whose value changed since the review, or null when that is not known.</param>
		/// <returns>The number left, or null when it is not known.</returns>
		public static int? Left(IEnumerable<KycReviewIssueItem> Items, IEnumerable<KeyValuePair<string, IReadOnlyCollection<string>>> FieldMappings,
			ISet<string>? ChangedFieldIds)
		{
			if (ChangedFieldIds is null)
				return null;

			List<KeyValuePair<string, IReadOnlyCollection<string>>> Fields = FieldMappings.ToList();
			int Count = 0;

			foreach (KycReviewIssueItem Item in Items)
			{
				if (!Item.CanOpen || string.IsNullOrWhiteSpace(Item.Mapping))
					continue;

				bool Changed = Fields.Any(Field =>
					ChangedFieldIds.Contains(Field.Key) &&
					Field.Value.Any(Mapping => Matches(Item.Mapping, Mapping)));

				if (!Changed)
					Count++;
			}

			return Count;
		}

		/// <summary>
		/// Gets if a field holds the detail a review names, with the same matcher the form uses to open the detail
		/// (<see cref="KycMappingMatcher"/>), so a detail the form can open is also one whose change is seen.
		/// </summary>
		/// <param name="IssueMapping">The mapping the review names, such as <c>ADDR</c>, <c>BDATE</c> or a photo's tag.</param>
		/// <param name="FieldMapping">One of the field's mappings, such as <c>ADDR</c> or <c>BYEAR</c>.</param>
		/// <returns>If the field holds the detail.</returns>
		public static bool Matches(string IssueMapping, string FieldMapping)
		{
			return KycMappingMatcher.Matches(IssueMapping, FieldMapping);
		}
	}
}
