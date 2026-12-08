using NeuroAccessMaui.Services.UI.Alerts;

namespace NeuroAccessMaui.UnitTests.Popups;

/// <summary>Checks the rules of the app's own alerts that need no page: which taps close a sheet, which buttons it shows,
/// where it is shown, and the text for support.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AlertRulesTests
{
	private const string close = "Close";
	private const string cancel = "Cancel";

	/// <summary>A tap outside a confirm before something that can't be undone leaves it open.</summary>
	[TestMethod]
	public void Test_01_ClosesOnOutsideTap_Confirm_DoesNot()
	{
		Assert.IsFalse(AlertRules.ClosesOnOutsideTap(AlertKind.Confirm));
	}

	/// <summary>A tap outside a question, an error, a notice or a prompt closes it.</summary>
	[TestMethod]
	public void Test_02_ClosesOnOutsideTap_OtherKinds_Do()
	{
		Assert.IsTrue(AlertRules.ClosesOnOutsideTap(AlertKind.Question));
		Assert.IsTrue(AlertRules.ClosesOnOutsideTap(AlertKind.Error));
		Assert.IsTrue(AlertRules.ClosesOnOutsideTap(AlertKind.Notice));
		Assert.IsTrue(AlertRules.ClosesOnOutsideTap(AlertKind.Prompt));
	}

	/// <summary>A notice or an error without its own plain button says Close.</summary>
	[TestMethod]
	public void Test_03_PlainButtonText_NoticeAndError_DefaultToClose()
	{
		Assert.AreEqual(close, AlertRules.PlainButtonText(new AlertRequest(AlertKind.Notice, "T", "M"), close, cancel));
		Assert.AreEqual(close, AlertRules.PlainButtonText(new AlertRequest(AlertKind.Error, "T", "M"), close, cancel));
	}

	/// <summary>A question, a confirm or a prompt without its own plain button says Cancel.</summary>
	[TestMethod]
	public void Test_04_PlainButtonText_Choices_DefaultToCancel()
	{
		Assert.AreEqual(cancel, AlertRules.PlainButtonText(new AlertRequest(AlertKind.Question, "T", "M"), close, cancel));
		Assert.AreEqual(cancel, AlertRules.PlainButtonText(new AlertRequest(AlertKind.Confirm, "T", "M"), close, cancel));
		Assert.AreEqual(cancel, AlertRules.PlainButtonText(new AlertRequest(AlertKind.Prompt, "T", "M"), close, cancel));
	}

	/// <summary>A plain button the caller names keeps its text, and a blank one falls back to the default.</summary>
	[TestMethod]
	public void Test_05_PlainButtonText_OwnText_IsKept()
	{
		AlertRequest Own = new(AlertKind.Confirm, "T", "M") { CancelText = "Keep it" };
		AlertRequest Blank = new(AlertKind.Confirm, "T", "M") { CancelText = "  " };

		Assert.AreEqual("Keep it", AlertRules.PlainButtonText(Own, close, cancel));
		Assert.AreEqual(cancel, AlertRules.PlainButtonText(Blank, close, cancel));
	}

	/// <summary>Only a named main action counts as one.</summary>
	[TestMethod]
	public void Test_06_HasMainAction_OnlyWithText()
	{
		Assert.IsTrue(AlertRules.HasMainAction(new AlertRequest(AlertKind.Question, "T", "M") { AcceptText = "Open link" }));
		Assert.IsFalse(AlertRules.HasMainAction(new AlertRequest(AlertKind.Question, "T", "M") { AcceptText = " " }));
		Assert.IsFalse(AlertRules.HasMainAction(new AlertRequest(AlertKind.Notice, "T", "M")));
	}

	/// <summary>Before the app has a page, an alert is shown nowhere.</summary>
	[TestMethod]
	public void Test_07_PresenterFor_NoPage_IsNone()
	{
		Assert.AreEqual(AlertPresenter.None, AlertRules.PresenterFor(false, false));
	}

	/// <summary>On the app's shell, an alert is the app's own sheet.</summary>
	[TestMethod]
	public void Test_08_PresenterFor_Shell_IsSheet()
	{
		Assert.AreEqual(AlertPresenter.Sheet, AlertRules.PresenterFor(true, true));
	}

	/// <summary>On a page outside the shell, such as the page shown when the app could not start, an alert is the phone's
	/// own.</summary>
	[TestMethod]
	public void Test_09_PresenterFor_OtherPage_IsPhone()
	{
		Assert.AreEqual(AlertPresenter.Phone, AlertRules.PresenterFor(true, false));
	}

	/// <summary>The text for support lists the error and each error inside it, with type and message, one on each
	/// line.</summary>
	[TestMethod]
	public void Test_15_SupportText_ListsInnerErrors()
	{
		Exception Error = new InvalidOperationException("Outer", new TimeoutException("Inner"));
		string[] Lines = AlertRules.SupportText(Error).Split(Environment.NewLine);

		Assert.AreEqual(2, Lines.Length);
		Assert.AreEqual("System.InvalidOperationException: Outer", Lines[0]);
		Assert.AreEqual("System.TimeoutException: Inner", Lines[1]);
	}

	/// <summary>A deep chain of errors gives at most eight lines.</summary>
	[TestMethod]
	public void Test_16_SupportText_DeepChain_IsCut()
	{
		Exception Error = new("Level 0");
		for (int i = 1; i < 20; i++)
			Error = new Exception("Level " + i.ToString(System.Globalization.CultureInfo.InvariantCulture), Error);

		string[] Lines = AlertRules.SupportText(Error).Split(Environment.NewLine);

		Assert.AreEqual(8, Lines.Length);
		Assert.AreEqual("System.Exception: Level 19", Lines[0]);
	}

	/// <summary>An alert closed without its main action is not accepted and has no text.</summary>
	[TestMethod]
	public void Test_17_Cancelled_IsNotAccepted()
	{
		Assert.IsFalse(AlertAnswer.Cancelled.Accepted);
		Assert.IsNull(AlertAnswer.Cancelled.Text);
	}

	/// <summary>The phone's own alert has no detail card, so the card's lines go below the message.</summary>
	[TestMethod]
	public void Test_18_PhoneMessage_WithCard_AddsCardLines()
	{
		AlertRequest Request = new(AlertKind.Question, "T", "M")
		{
			DetailTitle = "evil.example",
			DetailText = "https://evil.example/pay"
		};

		Assert.AreEqual("M\n\nevil.example\nhttps://evil.example/pay", AlertRules.PhoneMessage(Request));
	}

	/// <summary>Without a card, the phone's own alert shows the message alone.</summary>
	[TestMethod]
	public void Test_19_PhoneMessage_WithoutCard_IsMessage()
	{
		Assert.AreEqual("M", AlertRules.PhoneMessage(new AlertRequest(AlertKind.Notice, "T", "M")));
		Assert.AreEqual("M\n\nhttps://site.example/", AlertRules.PhoneMessage(new AlertRequest(AlertKind.Question, "T", "M")
		{
			DetailText = "https://site.example/"
		}));
	}
}
