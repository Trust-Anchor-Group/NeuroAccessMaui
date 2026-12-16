using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks when the PIN step says that the repeated PIN is different.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PinEntryRulesTests
{
	/// <summary>Waits for a complete repeat or loss of focus before reporting a mismatch.</summary>
	/// <param name="Pin">The PIN.</param>
	/// <param name="Repeat">The PIN, repeated.</param>
	/// <param name="HasLeftRepeat">If the user has left the field for the repeated PIN.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("482913", "48291", false, false)]
	[DataRow("482913", "482914", false, true)]
	[DataRow("482913", "4829135", false, true)]
	[DataRow("482913", "48", true, true)]
	[DataRow("482913", "482913", true, false)]
	[DataRow("482913", "", true, false)]
	[DataRow(null, null, true, false)]
	public void Test_01_ShowsMismatch(string? Pin, string? Repeat, bool HasLeftRepeat, bool Expected)
	{
		Assert.AreEqual(Expected, PinEntryRules.ShowsMismatch(Pin, Repeat, HasLeftRepeat));
	}

	/// <summary>Counts two empty fields as matching, and is strict about case.</summary>
	[TestMethod]
	public void Test_05_Matches()
	{
		Assert.IsTrue(PinEntryRules.Matches(null, string.Empty));
		Assert.IsTrue(PinEntryRules.Matches("Ab12cd", "Ab12cd"));
		Assert.IsFalse(PinEntryRules.Matches("Ab12cd", "ab12cd"));
	}
}
