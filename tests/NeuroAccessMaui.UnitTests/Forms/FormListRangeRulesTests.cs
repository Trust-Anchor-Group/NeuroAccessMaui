using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks how the list ranges around a field's validation are unwrapped: every one applies, and a field wrapped too deep can't
/// be checked.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormListRangeRulesTests
{
	/// <summary>Gives no limits for no list range, and the limits of a single one.</summary>
	[TestMethod]
	public void Test_01_NoneOrOne()
	{
		Assert.IsTrue(FormFieldChecks.TryCombineRanges([], out int? Min, out int? Max));
		Assert.IsNull(Min);
		Assert.IsNull(Max);

		Assert.IsTrue(FormFieldChecks.TryCombineRanges([(1, 3)], out Min, out Max));
		Assert.AreEqual(1, Min);
		Assert.AreEqual(3, Max);

		Assert.IsTrue(FormFieldChecks.TryCombineRanges([(0, int.MaxValue)], out Min, out Max));
		Assert.IsNull(Min);
		Assert.IsNull(Max);
	}

	/// <summary>Applies every nested list range: the largest minimum and the smallest maximum.</summary>
	[TestMethod]
	public void Test_02_Nested_AllApply()
	{
		Assert.IsTrue(FormFieldChecks.TryCombineRanges([(1, 5), (2, 10)], out int? Min, out int? Max));
		Assert.AreEqual(2, Min);
		Assert.AreEqual(5, Max);

		Assert.IsTrue(FormFieldChecks.TryCombineRanges([(0, int.MaxValue), (0, 4), (3, int.MaxValue)], out Min, out Max));
		Assert.AreEqual(3, Min);
		Assert.AreEqual(4, Max);
	}

	/// <summary>Unwraps up to eight list ranges, and refuses more, so the page never hands such a field to the parser.</summary>
	[TestMethod]
	public void Test_03_TooDeep_CannotCheck()
	{
		List<(int Min, int Max)> Ranges = [];

		for (int i = 0; i < FormFieldChecks.MaxRangeDepth; i++)
			Ranges.Add((0, int.MaxValue));

		Assert.IsTrue(FormFieldChecks.TryCombineRanges(Ranges, out _, out _));

		Ranges.Add((0, int.MaxValue));
		Assert.IsFalse(FormFieldChecks.TryCombineRanges(Ranges, out int? Min, out int? Max));
		Assert.IsNull(Min);
		Assert.IsNull(Max);
	}
}
