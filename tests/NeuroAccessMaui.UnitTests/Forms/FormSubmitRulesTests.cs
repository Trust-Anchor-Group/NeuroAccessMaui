using NeuroAccessMaui.UI.Pages.Forms;
using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks what the form page does with each field before a send: hidden fields always go back as they came, changed
/// answers are set, and unchanged answers are excluded when only changes are sent.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormSubmitRulesTests
{
	/// <summary>Leaves a plain hidden field to the serializer, which sends it as it came.</summary>
	[TestMethod]
	public void Test_01_PlainHidden_IsLeft()
	{
		foreach (FormSendMode Mode in Enum.GetValues<FormSendMode>())
		{
			Assert.AreEqual(FormFieldAction.Leave, FormSubmitRules.ActionFor(FormFieldRole.Hidden, false, false, false, false, Mode));
			Assert.AreEqual(FormFieldAction.Leave, FormSubmitRules.ActionFor(FormFieldRole.Hidden, false, false, false, true, Mode));
		}
	}

	/// <summary>Restores a hidden field the serializer would drop, because it came marked read-only or uncertain.</summary>
	[TestMethod]
	public void Test_02_MarkedHidden_IsRestored()
	{
		foreach (FormSendMode Mode in Enum.GetValues<FormSendMode>())
		{
			Assert.AreEqual(FormFieldAction.RestoreHidden, FormSubmitRules.ActionFor(FormFieldRole.Hidden, true, false, false, false, Mode));
			Assert.AreEqual(FormFieldAction.RestoreHidden, FormSubmitRules.ActionFor(FormFieldRole.Hidden, false, true, true, false, Mode));
			Assert.AreEqual(FormFieldAction.RestoreHidden, FormSubmitRules.ActionFor(FormFieldRole.Hidden, true, true, true, false, Mode));
		}
	}

	/// <summary>Sends a hidden field back with exactly the values it came with, none included.</summary>
	[TestMethod]
	public void Test_03_HiddenValues_RoundTrip()
	{
		string[] Original = ["eyJ0eXAi.J9 & more", string.Empty, "second"];
		string[]? Copy = FormSubmitRules.HiddenValues(Original);

		Assert.IsNotNull(Copy);
		Assert.AreNotSame(Original, Copy);
		CollectionAssert.AreEqual(Original, Copy);
		Assert.IsNull(FormSubmitRules.HiddenValues(null));
		Assert.AreEqual(0, FormSubmitRules.HiddenValues([])!.Length);
	}

	/// <summary>Mirrors the serializer, which leaves out fields marked read-only or uncertain.</summary>
	[TestMethod]
	public void Test_04_Serialized()
	{
		Assert.IsTrue(FormSubmitRules.IsSerialized(false, false));
		Assert.IsFalse(FormSubmitRules.IsSerialized(true, false));
		Assert.IsFalse(FormSubmitRules.IsSerialized(false, true));
	}

	/// <summary>Sets and sends a changed answer in both modes.</summary>
	[TestMethod]
	public void Test_05_Changed_IsSent()
	{
		Assert.AreEqual(FormFieldAction.Send, FormSubmitRules.ActionFor(FormFieldRole.Editable, false, false, false, true, FormSendMode.WholeForm));
		Assert.AreEqual(FormFieldAction.Send, FormSubmitRules.ActionFor(FormFieldRole.Editable, false, true, true, true, FormSendMode.ChangedOnly));
	}

	/// <summary>Excludes every unchanged answer when only changes are sent.</summary>
	[TestMethod]
	public void Test_06_ChangedOnly_ExcludesUnchanged()
	{
		Assert.AreEqual(FormFieldAction.Exclude, FormSubmitRules.ActionFor(FormFieldRole.Editable, false, true, true, false, FormSendMode.ChangedOnly));
		Assert.AreEqual(FormFieldAction.Exclude, FormSubmitRules.ActionFor(FormFieldRole.Editable, false, false, true, false, FormSendMode.ChangedOnly));
		Assert.AreEqual(FormFieldAction.Exclude, FormSubmitRules.ActionFor(FormFieldRole.Editable, false, false, false, false, FormSendMode.ChangedOnly));
	}

	/// <summary>Sends an unchanged answer as it came when the whole form is sent, unless it came marked uncertain.</summary>
	[TestMethod]
	public void Test_07_WholeForm_LeavesUnchanged()
	{
		Assert.AreEqual(FormFieldAction.Leave, FormSubmitRules.ActionFor(FormFieldRole.Editable, false, false, false, false, FormSendMode.WholeForm));
		Assert.AreEqual(FormFieldAction.Exclude, FormSubmitRules.ActionFor(FormFieldRole.Editable, false, false, true, false, FormSendMode.WholeForm));
	}

	/// <summary>Leaves read-only answers, fixed text and images to the serializer.</summary>
	[TestMethod]
	public void Test_08_NotAnswers_AreLeft()
	{
		foreach (FormSendMode Mode in Enum.GetValues<FormSendMode>())
		{
			Assert.AreEqual(FormFieldAction.Leave, FormSubmitRules.ActionFor(FormFieldRole.Editable, true, false, false, false, Mode));
			Assert.AreEqual(FormFieldAction.Leave, FormSubmitRules.ActionFor(FormFieldRole.Fixed, false, false, false, false, Mode));
			Assert.AreEqual(FormFieldAction.Leave, FormSubmitRules.ActionFor(FormFieldRole.Media, true, false, false, false, Mode));
		}
	}

	/// <summary>Leaves out every field but the hidden ones and the changed answers when only changes are sent, shown or not;
	/// leaves nothing out this way when the whole form is sent.</summary>
	[TestMethod]
	public void Test_09_ChangedOnly_LeavesOutTheRest()
	{
		Assert.IsTrue(FormSubmitRules.IsLeftOut(FormSendMode.ChangedOnly, false, false));
		Assert.IsFalse(FormSubmitRules.IsLeftOut(FormSendMode.ChangedOnly, false, true));
		Assert.IsFalse(FormSubmitRules.IsLeftOut(FormSendMode.ChangedOnly, true, false));

		Assert.IsFalse(FormSubmitRules.IsLeftOut(FormSendMode.WholeForm, false, false));
		Assert.IsFalse(FormSubmitRules.IsLeftOut(FormSendMode.WholeForm, true, false));
	}
}
