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

	/// <summary>Suggests the words in lower case, joined by dots, with a number of four digits at the end.</summary>
	[TestMethod]
	public void Test_04_Suggest_WordsJoinedWithNumber()
	{
		Assert.AreEqual("elin.berg0042", UsernameRules.Suggest("Elin Berg", 42));
	}

	/// <summary>Leaves out the characters a username can't have.</summary>
	[TestMethod]
	public void Test_05_Suggest_LeavesOutNotAllowed()
	{
		Assert.AreEqual("annahome0007", UsernameRules.Suggest("anna@home", 7));
		Assert.AreEqual("a.b.c0001", UsernameRules.Suggest("a..b c", 1));
	}

	/// <summary>Suggests nothing when nothing usable was typed.</summary>
	[TestMethod]
	public void Test_06_Suggest_NothingUsable_Empty()
	{
		Assert.AreEqual(string.Empty, UsernameRules.Suggest(null, 1));
		Assert.AreEqual(string.Empty, UsernameRules.Suggest("   ", 1));
		Assert.AreEqual(string.Empty, UsernameRules.Suggest("@ / :", 1));
	}

	/// <summary>Keeps the number at four digits.</summary>
	[TestMethod]
	public void Test_07_Suggest_NumberAlwaysFourDigits()
	{
		Assert.AreEqual("elin2345", UsernameRules.Suggest("elin", 12345));
		Assert.AreEqual("elin0000", UsernameRules.Suggest("elin", -5));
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
