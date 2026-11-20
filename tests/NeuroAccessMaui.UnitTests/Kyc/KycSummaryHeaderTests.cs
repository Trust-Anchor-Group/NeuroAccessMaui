using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the card at the top of "Check and send": the name, the line under it, and the kind of document read.</summary>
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

	/// <summary>Tells a passport from an ID card by the first letter of the machine-readable lines.</summary>
	[TestMethod]
	public void Test_02_DocumentKind_FromTheMrz()
	{
		Assert.IsTrue(KycSummaryHeader.IsPassport("P<SWEBERG<<ELIN"));
		Assert.IsFalse(KycSummaryHeader.IsIdCard("P<SWEBERG<<ELIN"));
		Assert.IsTrue(KycSummaryHeader.IsIdCard("I<SWE1234567"));
		Assert.IsTrue(KycSummaryHeader.IsIdCard("A<SWE1234567"));
		Assert.IsFalse(KycSummaryHeader.IsPassport(null));
		Assert.IsFalse(KycSummaryHeader.IsIdCard(string.Empty));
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
