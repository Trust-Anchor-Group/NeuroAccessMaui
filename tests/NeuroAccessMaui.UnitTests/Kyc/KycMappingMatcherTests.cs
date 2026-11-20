using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the one matcher that tells which fields hold a detail, so the form opens the same fields whose change the fix
/// count sees.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycMappingMatcherTests
{
	/// <summary>Matches the same mapping without regard to case, and nothing else.</summary>
	[TestMethod]
	public void Test_01_SameMapping_Matches()
	{
		Assert.IsTrue(KycMappingMatcher.Matches("ADDR", "addr"));
		Assert.IsFalse(KycMappingMatcher.Matches("ADDR", "ADDR2"));
		Assert.IsFalse(KycMappingMatcher.Matches(null, "ADDR"));
		Assert.IsFalse(KycMappingMatcher.Matches("ADDR", " "));
	}

	/// <summary>Holds a birth date in any of its three parts.</summary>
	[TestMethod]
	public void Test_02_BirthDate_MatchesItsParts()
	{
		Assert.IsTrue(KycMappingMatcher.Matches("BDATE", "BDAY"));
		Assert.IsTrue(KycMappingMatcher.Matches("BDATE", "BMONTH"));
		Assert.IsTrue(KycMappingMatcher.Matches("BDATE", "BYEAR"));
		Assert.IsFalse(KycMappingMatcher.Matches("BDATE", "AGEABOVE"));
	}

	/// <summary>Holds any representative detail in any representative field, as the form opens it.</summary>
	[TestMethod]
	public void Test_03_Representative_MatchesAnyRepresentativeField()
	{
		Assert.IsTrue(KycMappingMatcher.Matches("ORGREPBDATE", "ORGREPBYEAR"));
		Assert.IsTrue(KycMappingMatcher.Matches("ORGREPNAME", "ORGREPFIRST"));
		Assert.IsFalse(KycMappingMatcher.Matches("ORGREPNAME", "ORGNAME"));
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
