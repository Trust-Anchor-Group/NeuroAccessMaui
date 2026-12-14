using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the one matcher that tells which fields hold a detail, so the form opens the same fields whose change the fix
/// count sees.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycMappingMatcherTests
{
	/// <summary>Matches complete mappings and their date or representative components.</summary>
	/// <param name="Mapping">The mapping that names the detail, such as <c>ADDR</c>, <c>BDATE</c> or a photo's tag.</param>
	/// <param name="FieldMapping">One of the field's mappings, such as <c>ADDR</c> or <c>BYEAR</c>.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("ADDR", "addr", true)]
	[DataRow("ADDR", "ADDR2", false)]
	[DataRow(null, "ADDR", false)]
	[DataRow("ADDR", " ", false)]
	[DataRow("BDATE", "BDAY", true)]
	[DataRow("BDATE", "BMONTH", true)]
	[DataRow("BDATE", "BYEAR", true)]
	[DataRow("BDATE", "AGEABOVE", false)]
	[DataRow("ORGREPBDATE", "ORGREPBYEAR", true)]
	[DataRow("ORGREPNAME", "ORGREPFIRST", true)]
	[DataRow("ORGREPNAME", "ORGNAME", false)]
	public void Test_01_Matches(string? Mapping, string? FieldMapping, bool Expected)
	{
		Assert.AreEqual(Expected, KycMappingMatcher.Matches(Mapping, FieldMapping));
	}

	/// <summary>Counts a representative detail as fixed once a representative field changed, so Send is not held back for good
	/// when no field has the very mapping the review names.</summary>
	[TestMethod]
	public void Test_04_FixProgress_UsesTheSameMatcher()
	{
		KycReviewIssueItem[] Items = [new("Representative", string.Empty, "ORGREPBDATE", true)];
		KeyValuePair<string, IReadOnlyCollection<string>>[] Fields =
		[
			new("repBirth", new[] { "ORGREPBDAY", "ORGREPBMONTH", "ORGREPBYEAR" })
		];

		Assert.AreEqual(1, KycFixProgress.Left(Items, Fields, new HashSet<string>()));
		Assert.AreEqual(0, KycFixProgress.Left(Items, Fields, new HashSet<string> { "repBirth" }));
	}
}
