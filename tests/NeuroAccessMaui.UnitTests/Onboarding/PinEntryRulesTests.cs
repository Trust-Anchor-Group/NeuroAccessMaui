using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks when the PIN step says that the repeated PIN is different.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PinEntryRulesTests
{
	/// <summary>Says nothing while the repeat is shorter than the PIN and the user is still in the field.</summary>
	[TestMethod]
	public void Test_01_ShorterRepeat_NoMessage()
	{
		Assert.IsFalse(PinEntryRules.ShowsMismatch("482913", "4", false));
		Assert.IsFalse(PinEntryRules.ShowsMismatch("482913", "48291", false));
	}

	/// <summary>Says it once the repeat is as long as the PIN and differs.</summary>
	[TestMethod]
	public void Test_02_FullRepeat_Differs_Message()
	{
		Assert.IsTrue(PinEntryRules.ShowsMismatch("482913", "482914", false));
		Assert.IsTrue(PinEntryRules.ShowsMismatch("482913", "4829135", false));
	}

	/// <summary>Says it for a shorter repeat once the user has left the field.</summary>
	[TestMethod]
	public void Test_03_LeftField_Message()
	{
		Assert.IsTrue(PinEntryRules.ShowsMismatch("482913", "48", true));
	}

	/// <summary>Says nothing when the PINs match, or nothing is repeated.</summary>
	[TestMethod]
	public void Test_04_MatchOrEmpty_NoMessage()
	{
		Assert.IsFalse(PinEntryRules.ShowsMismatch("482913", "482913", true));
		Assert.IsFalse(PinEntryRules.ShowsMismatch("482913", string.Empty, true));
		Assert.IsFalse(PinEntryRules.ShowsMismatch(null, null, true));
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
