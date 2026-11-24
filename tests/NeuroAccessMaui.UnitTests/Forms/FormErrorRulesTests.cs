using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks that the form parser's English error texts are named as problems the page says in the user's language, and that
/// other texts are kept as they are.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormErrorRulesTests
{
	/// <summary>Names the parser's fixed texts.</summary>
	[TestMethod]
	public void Test_01_FixedTexts()
	{
		Assert.AreEqual(FormFieldProblem.None, FormErrorRules.ProblemOf(null, out _));
		Assert.AreEqual(FormFieldProblem.None, FormErrorRules.ProblemOf(string.Empty, out _));
		Assert.AreEqual(FormFieldProblem.Required, FormErrorRules.ProblemOf("Required field.", out _));
		Assert.AreEqual(FormFieldProblem.Format, FormErrorRules.ProblemOf("Invalid input.", out _));
		Assert.AreEqual(FormFieldProblem.Format, FormErrorRules.ProblemOf("Invalid boolean value.", out _));
		Assert.AreEqual(FormFieldProblem.Format, FormErrorRules.ProblemOf("Only one value allowed.", out _));
		Assert.AreEqual(FormFieldProblem.Range, FormErrorRules.ProblemOf("Value out of range.", out _));
		Assert.AreEqual(FormFieldProblem.NotAnOption, FormErrorRules.ProblemOf("Value not in allowed set of options.", out _));
		Assert.AreEqual(FormFieldProblem.ChatAddress, FormErrorRules.ProblemOf("Invalid JID.", out _));
	}

	/// <summary>Reads the number of values from the parser's list-range texts.</summary>
	[TestMethod]
	public void Test_02_CountTexts()
	{
		Assert.AreEqual(FormFieldProblem.TooFew, FormErrorRules.ProblemOf("At least 1 value needs to be provided.", out int Count));
		Assert.AreEqual(1, Count);
		Assert.AreEqual(FormFieldProblem.TooFew, FormErrorRules.ProblemOf("At least 3 values need to be provided.", out Count));
		Assert.AreEqual(3, Count);
		Assert.AreEqual(FormFieldProblem.TooMany, FormErrorRules.ProblemOf("At most 1 value can be provided.", out Count));
		Assert.AreEqual(1, Count);
		Assert.AreEqual(FormFieldProblem.TooMany, FormErrorRules.ProblemOf("At most 4 values can be provided.", out Count));
		Assert.AreEqual(4, Count);
	}

	/// <summary>Leaves a text the sender wrote as one the page shows as it is.</summary>
	[TestMethod]
	public void Test_03_OtherTexts()
	{
		Assert.AreEqual(FormFieldProblem.Other, FormErrorRules.ProblemOf("The lamp didn't accept this value", out int Count));
		Assert.AreEqual(0, Count);
	}
}
