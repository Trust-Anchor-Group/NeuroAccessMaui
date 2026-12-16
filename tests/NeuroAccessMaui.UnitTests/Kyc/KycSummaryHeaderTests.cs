using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the card at the top of "Check and send": the name and the line under it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycSummaryHeaderTests
{
	/// <summary>Joins the parts of the name that are given, and gives nothing when the form has no name, so the card hides.</summary>
	[TestMethod]
	public void Test_01_NameOf_JoinsGivenParts()
	{
		Assert.AreEqual("Elin Berg", KycSummaryHeader.NameOf(" Elin ", null, "Berg"));
		Assert.AreEqual("Elin Maria Berg", KycSummaryHeader.NameOf("Elin", "Maria", "Berg"));
		Assert.AreEqual(string.Empty, KycSummaryHeader.NameOf(null, " ", null));
	}

	/// <summary>Joins the parts of a line with commas, never with a middle dot, and leaves out the empty ones.</summary>
	[TestMethod]
	public void Test_03_LineOf_JoinsWithCommas()
	{
		Assert.AreEqual("Born 4 June 1990, Sweden", KycSummaryHeader.LineOf("Born 4 June 1990", "Sweden"));
		Assert.AreEqual("Sweden", KycSummaryHeader.LineOf(string.Empty, "Sweden"));
		Assert.AreEqual(string.Empty, KycSummaryHeader.LineOf(null, " "));
	}
}
