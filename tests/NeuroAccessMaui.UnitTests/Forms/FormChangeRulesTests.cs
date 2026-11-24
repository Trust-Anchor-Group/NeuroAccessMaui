using NeuroAccessMaui.UI.Pages.Forms;
using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks when an answer counts as changed, when it is marked as changed, how many changes a send carries, and the checks
/// every kind of answer shares.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormChangeRulesTests
{
	/// <summary>Treats no values, null and a single empty value alike.</summary>
	[TestMethod]
	public void Test_01_Normalize()
	{
		Assert.AreEqual(0, FormChangeRules.Normalize(null).Count);
		Assert.AreEqual(0, FormChangeRules.Normalize([]).Count);
		Assert.AreEqual(0, FormChangeRules.Normalize([string.Empty]).Count);
		Assert.AreEqual(2, FormChangeRules.Normalize(["a", string.Empty]).Count);
	}

	/// <summary>Compares values in order, exactly, unless the order doesn't matter.</summary>
	[TestMethod]
	public void Test_02_IsChanged()
	{
		Assert.IsFalse(FormChangeRules.IsChanged(null, [string.Empty], false));
		Assert.IsFalse(FormChangeRules.IsChanged(["80"], ["80"], false));
		Assert.IsTrue(FormChangeRules.IsChanged(["80"], ["81"], false));
		Assert.IsTrue(FormChangeRules.IsChanged(["Normal"], ["normal"], false));
		Assert.IsTrue(FormChangeRules.IsChanged(["a", "b"], ["b", "a"], false));
		Assert.IsFalse(FormChangeRules.IsChanged(["a", "b"], ["b", "a"], true));
		Assert.IsTrue(FormChangeRules.IsChanged(["a", "b"], ["a"], true));
	}

	/// <summary>Marks every change when only changes are sent, and only changes to answers that came with a value when the
	/// whole form is sent.</summary>
	[TestMethod]
	public void Test_03_IsMarked()
	{
		Assert.IsTrue(FormChangeRules.IsMarked(FormSendMode.ChangedOnly, true, null));
		Assert.IsTrue(FormChangeRules.IsMarked(FormSendMode.ChangedOnly, true, ["1"]));
		Assert.IsFalse(FormChangeRules.IsMarked(FormSendMode.ChangedOnly, false, ["1"]));
		Assert.IsTrue(FormChangeRules.IsMarked(FormSendMode.WholeForm, true, ["1"]));
		Assert.IsFalse(FormChangeRules.IsMarked(FormSendMode.WholeForm, true, [string.Empty]));
		Assert.IsFalse(FormChangeRules.IsMarked(FormSendMode.WholeForm, false, ["1"]));
	}

	/// <summary>Counts only editable answers that are changed, as "Apply {n} changes" says.</summary>
	[TestMethod]
	public void Test_04_CountChanges()
	{
		(FormFieldRole, bool, bool)[] Fields =
		[
			(FormFieldRole.Editable, false, true),
			(FormFieldRole.Editable, false, true),
			(FormFieldRole.Editable, false, false),
			(FormFieldRole.Editable, true, true),
			(FormFieldRole.Hidden, false, true),
			(FormFieldRole.Fixed, false, true),
			(FormFieldRole.Media, false, true)
		];

		Assert.AreEqual(2, FormChangeRules.CountChanges(Fields));
		Assert.AreEqual(0, FormChangeRules.CountChanges([]));
	}

	/// <summary>Finds a missing required answer, and too few or too many values.</summary>
	[TestMethod]
	public void Test_05_SharedChecks()
	{
		Assert.IsTrue(FormFieldChecks.IsMissing(true, null));
		Assert.IsTrue(FormFieldChecks.IsMissing(true, [string.Empty]));
		Assert.IsFalse(FormFieldChecks.IsMissing(true, ["x"]));
		Assert.IsFalse(FormFieldChecks.IsMissing(false, null));

		Assert.AreEqual(FormFieldProblem.TooFew, FormFieldChecks.CheckCount(0, 1, null));
		Assert.AreEqual(FormFieldProblem.TooMany, FormFieldChecks.CheckCount(3, 1, 2));
		Assert.AreEqual(FormFieldProblem.None, FormFieldChecks.CheckCount(2, 1, 2));
		Assert.AreEqual(FormFieldProblem.None, FormFieldChecks.CheckCount(5, null, null));
	}

	/// <summary>Lists the changed editable answers with a name, in order, as a send and a send tried again both work it out;
	/// an answer changed back since the last send is no longer in the list.</summary>
	[TestMethod]
	public void Test_06_ChangedVars()
	{
		(string, FormFieldRole, bool, bool)[] FirstSend =
		[
			("power", FormFieldRole.Editable, false, true),
			("level", FormFieldRole.Editable, false, true),
			("name", FormFieldRole.Editable, false, false),
			("serial", FormFieldRole.Editable, true, true),
			(string.Empty, FormFieldRole.Editable, false, true),
			("token", FormFieldRole.Hidden, false, true)
		];

		CollectionAssert.AreEqual(new[] { "power", "level" }, FormChangeRules.ChangedVars(FirstSend).ToArray());

		(string, FormFieldRole, bool, bool)[] AfterUndo =
		[
			("power", FormFieldRole.Editable, false, false),
			("level", FormFieldRole.Editable, false, true)
		];

		CollectionAssert.AreEqual(new[] { "level" }, FormChangeRules.ChangedVars(AfterUndo).ToArray());
		Assert.AreEqual(0, FormChangeRules.ChangedVars([]).Count);
	}

	/// <summary>Puts "Changed" after a description without doubling its full stop, and after a question with a space.</summary>
	[TestMethod]
	public void Test_07_MarkedDescription()
	{
		static string WithMark(string Text) => Text + ". Changed";

		Assert.AreEqual("Shown in the app. Changed", FormChangeRules.MarkedDescription("Shown in the app.", "Changed", WithMark));
		Assert.AreEqual("Shown in the app. Changed", FormChangeRules.MarkedDescription("Shown in the app", "Changed", WithMark));
		Assert.AreEqual("Wait. Changed", FormChangeRules.MarkedDescription("Wait... ", "Changed", WithMark));
		Assert.AreEqual("Is it on? Changed", FormChangeRules.MarkedDescription("Is it on?", "Changed", WithMark));
		Assert.AreEqual("Careful! Changed", FormChangeRules.MarkedDescription("Careful!", "Changed", WithMark));
		Assert.AreEqual("Changed", FormChangeRules.MarkedDescription(string.Empty, "Changed", WithMark));
		Assert.AreEqual("Changed", FormChangeRules.MarkedDescription(".", "Changed", WithMark));
	}
}
