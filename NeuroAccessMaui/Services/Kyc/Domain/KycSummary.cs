using System.Collections.Generic;
using System.Linq;
using NeuroAccessMaui.Services.Identity;

namespace NeuroAccessMaui.Services.Kyc.Domain
{
	/// <summary>
	/// Summary section representation (pure domain model).
	/// </summary>
	internal sealed record KycSummarySection(string Id, IReadOnlyList<DisplayQuad> Items);

	/// <summary>
	/// Root summary model composed of ordered sections.
	/// </summary>
	internal sealed record KycSummaryModel(IReadOnlyList<KycSummarySection> Sections)
	{
		public KycSummarySection? Get(string id) => this.Sections.FirstOrDefault(s => string.Equals(s.Id, id, System.StringComparison.OrdinalIgnoreCase));
	}

	internal static class KycSummary
	{
		// Section identifiers (match previous ViewModel collections)
		public const string Personal = "Personal";
		public const string Address = "Address";
		public const string Attachments = "Attachments";
		public const string CompanyInfo = "CompanyInfo";
		public const string CompanyAddress = "CompanyAddress";
		public const string CompanyRepresentative = "CompanyRepresentative";

		/// <summary>
		/// Builds invalid mapping key set from a <see cref="KycReference"/>.
		/// </summary>
		public static ISet<string> BuildInvalidMappingSet(KycReference? reference)
		{
			HashSet<string> Invalid = new(System.StringComparer.OrdinalIgnoreCase);
			if (reference is null) return Invalid;
			ApplicationReview? Review = reference.ApplicationReview;
			foreach (string Claim in Review?.InvalidClaims ?? System.Array.Empty<string>())
			{
				if (string.IsNullOrWhiteSpace(Claim)) continue;
				string Key = Claim.Trim(); Invalid.Add(Key);
				if (Key.Equals(Constants.XmppProperties.BirthDay, System.StringComparison.OrdinalIgnoreCase) || Key.Equals(Constants.XmppProperties.BirthMonth, System.StringComparison.OrdinalIgnoreCase) || Key.Equals(Constants.XmppProperties.BirthYear, System.StringComparison.OrdinalIgnoreCase) || Key.Equals(Constants.CustomXmppProperties.BirthDate, System.StringComparison.OrdinalIgnoreCase)) Invalid.Add(Constants.CustomXmppProperties.BirthDate);
				if (Key.StartsWith("ORGREP", System.StringComparison.OrdinalIgnoreCase)) Invalid.Add("ORGREPBDATE");
			}
			foreach (string Photo in Review?.InvalidPhotos ?? System.Array.Empty<string>())
			{
				if (string.IsNullOrWhiteSpace(Photo)) continue; Invalid.Add(Photo.Trim());
			}
			return Invalid;
		}
	}
}
