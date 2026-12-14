using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks what a username may contain, and the username suggested when it has characters it can't have.</summary>
[TestClass, TestCategory("Unit")]
public sealed class UsernameRulesTests
{
	/// <summary>Sees nothing typed as empty, not as wrong.</summary>
	[TestMethod]
	public void Test_01_Check_Empty()
	{
		Assert.AreEqual(UsernameCheck.Empty, UsernameRules.Check(null));
		Assert.AreEqual(UsernameCheck.Empty, UsernameRules.Check(string.Empty));
	}

	/// <summary>Accepts letters, digits, dots, dashes and letters with accents.</summary>
	[TestMethod]
	public void Test_02_Check_Valid()
	{
		Assert.AreEqual(UsernameCheck.Valid, UsernameRules.Check("elin"));
		Assert.AreEqual(UsernameCheck.Valid, UsernameRules.Check("elin.berg"));
		Assert.AreEqual(UsernameCheck.Valid, UsernameRules.Check("elin-berg_2"));
		Assert.AreEqual(UsernameCheck.Valid, UsernameRules.Check("émile"));
	}

	/// <summary>Refuses spaces, control characters and the signs an account's address uses for other things.</summary>
	[TestMethod]
	public void Test_03_Check_NotAllowed()
	{
		string[] Names = ["elin berg", "elin@home", "a/b", "a:b", "a\"b", "a&b", "a'b", "a<b", "a>b", "a|b", "a*b", "a?b", "a\\b", "a\tb", "a\u0001b"];

		foreach (string Name in Names)
			Assert.AreEqual(UsernameCheck.NotAllowed, UsernameRules.Check(Name), Name);
	}

	/// <summary>Builds a valid username with a four-digit suffix when a usable name exists.</summary>
	/// <param name="Source">What the user typed.</param>
	/// <param name="Number">A number from 0 to 9999, usually random, put at the end with four digits.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("Elin Berg", 42, "elin.berg0042")]
	[DataRow("anna@home", 7, "annahome0007")]
	[DataRow("a..b c", 1, "a.b.c0001")]
	[DataRow(null, 1, "")]
	[DataRow("   ", 1, "")]
	[DataRow("@ / :", 1, "")]
	[DataRow("elin", 12345, "elin2345")]
	[DataRow("elin", -5, "elin0000")]
	public void Test_04_Suggest(string? Source, int Number, string Expected)
	{
		Assert.AreEqual(Expected, UsernameRules.Suggest(Source, Number));
	}

	/// <summary>Always suggests a username that can be asked for.</summary>
	[TestMethod]
	public void Test_08_Suggest_IsAllowed()
	{
		string[] Sources = ["Elin Berg", "anna@home", "x/y:z", "Ölund & Co", "tab\there"];

		foreach (string Source in Sources)
			Assert.AreEqual(UsernameCheck.Valid, UsernameRules.Check(UsernameRules.Suggest(Source, 1234)), Source);
	}
}
