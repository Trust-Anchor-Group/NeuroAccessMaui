using System.Globalization;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks number answers: numbers typed the way the app's culture writes them, whole numbers, the range a form gives and the
/// bounds of each kind, and the minus and plus buttons.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormNumberRulesTests
{
	private static readonly CultureInfo sweden = CultureInfo.GetCultureInfo("sv-SE");
	private static readonly CultureInfo unitedStates = CultureInfo.GetCultureInfo("en-US");

	/// <summary>Reads decimals with the app's culture, and goes back with the invariant culture.</summary>
	[TestMethod]
	public void Test_01_Decimals()
	{
		NumberReading Reading = StrictNumber.Read("12,5", sweden, true);

		Assert.AreEqual(FormFieldProblem.None, FormNumberRules.Check(Reading, FormValueKind.Decimal, null, null));
		Assert.AreEqual("12.5", FormValueFormat.FormatNumber(Reading.Value));
		Assert.AreEqual(FormFieldProblem.Number, FormNumberRules.Check(StrictNumber.Read("12.5", sweden, true), FormValueKind.Decimal, null, null));
		Assert.AreEqual(FormFieldProblem.None, FormNumberRules.Check(StrictNumber.Read(string.Empty, sweden, true), FormValueKind.Decimal, null, null));
	}

	/// <summary>Refuses fractions for whole numbers.</summary>
	[TestMethod]
	public void Test_02_WholeNumbers()
	{
		Assert.AreEqual(FormFieldProblem.None, FormNumberRules.Check(StrictNumber.Read("-42", unitedStates, true), FormValueKind.Int, null, null));
		Assert.AreEqual(FormFieldProblem.WholeNumber, FormNumberRules.Check(StrictNumber.Read("4.2", unitedStates, true), FormValueKind.Int, null, null));
		Assert.AreEqual(FormFieldProblem.WholeNumber, FormNumberRules.Check(StrictNumber.Read("four", unitedStates, true), FormValueKind.Long, null, null));
		Assert.IsTrue(FormNumberRules.IsWholeNumber(FormValueKind.Integer));
		Assert.IsFalse(FormNumberRules.IsWholeNumber(FormValueKind.Double));
		Assert.IsTrue(FormNumberRules.IsNumber(FormValueKind.Double));
		Assert.IsFalse(FormNumberRules.IsNumber(FormValueKind.Text));
	}

	/// <summary>Keeps numbers within the form's range and within the bounds of their kind.</summary>
	[TestMethod]
	public void Test_03_Range()
	{
		Assert.AreEqual(FormFieldProblem.Range, FormNumberRules.Check(StrictNumber.Read("140", unitedStates, true), FormValueKind.Int, 0, 100));
		Assert.AreEqual(FormFieldProblem.None, FormNumberRules.Check(StrictNumber.Read("100", unitedStates, true), FormValueKind.Int, 0, 100));
		Assert.AreEqual(FormFieldProblem.Range, FormNumberRules.Check(StrictNumber.Read("128", unitedStates, true), FormValueKind.Byte, null, null));
		Assert.AreEqual(FormFieldProblem.None, FormNumberRules.Check(StrictNumber.Read("-128", unitedStates, true), FormValueKind.Byte, null, null));

		(decimal? Min, decimal? Max) = FormNumberRules.RangeOf(FormValueKind.Byte, -1000, 50);
		Assert.AreEqual(-128m, Min);
		Assert.AreEqual(50m, Max);

		(Min, Max) = FormNumberRules.RangeOf(FormValueKind.Integer, null, null);
		Assert.IsNull(Min);
		Assert.IsNull(Max);
	}

	/// <summary>Steps by one within the range, and starts from the lowest number allowed, or zero, when there is no number.</summary>
	[TestMethod]
	public void Test_04_Step()
	{
		Assert.AreEqual(81m, FormNumberRules.Step(80, 1, 0, 100));
		Assert.AreEqual(79m, FormNumberRules.Step(80, -1, 0, 100));
		Assert.AreEqual(100m, FormNumberRules.Step(100, 1, 0, 100));
		Assert.AreEqual(0m, FormNumberRules.Step(0, -1, 0, 100));
		Assert.AreEqual(100m, FormNumberRules.Step(140, -1, 0, 100));
		Assert.AreEqual(10m, FormNumberRules.Step(null, 1, 10, 20));
		Assert.AreEqual(0m, FormNumberRules.Step(null, -1, null, null));
	}

	/// <summary>Needs a minus key when there is no lowest number, or the lowest is below zero.</summary>
	[TestMethod]
	public void Test_05_AllowsNegative()
	{
		Assert.IsTrue(FormNumberRules.AllowsNegative(null));
		Assert.IsTrue(FormNumberRules.AllowsNegative(-10m));
		Assert.IsFalse(FormNumberRules.AllowsNegative(0m));
		Assert.IsFalse(FormNumberRules.AllowsNegative(5m));

		decimal? ByteMin = FormNumberRules.RangeOf(FormValueKind.Byte, null, null).Min;
		Assert.IsTrue(FormNumberRules.AllowsNegative(ByteMin));
	}
}
