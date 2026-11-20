using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UnitTests.Onboarding.Mocks;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>
/// Checks the entry of a code sent by text message or email: what is kept of what the user types, when the code is checked,
/// when a code can be sent, and what the service's answers mean. Wrong and expired codes come from an in-memory service,
/// never from a real one.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class CodeEntryRulesTests
{
	/// <summary>Keeps only the digits of what is typed or pasted, at most six of them.</summary>
	[TestMethod]
	public void Test_01_Clean_KeepsSixDigits()
	{
		Assert.AreEqual("123456", CodeEntryRules.Clean("123 456"));
		Assert.AreEqual("123456", CodeEntryRules.Clean("12-34-56-78"));
		Assert.AreEqual("42", CodeEntryRules.Clean("a4b2"));
	}

	/// <summary>Keeps nothing of an empty or missing text.</summary>
	[TestMethod]
	public void Test_02_Clean_Empty()
	{
		Assert.AreEqual(string.Empty, CodeEntryRules.Clean(null));
		Assert.AreEqual(string.Empty, CodeEntryRules.Clean(string.Empty));
		Assert.AreEqual(string.Empty, CodeEntryRules.Clean("code"));
	}

	/// <summary>Counts a code as complete only with exactly six digits.</summary>
	[TestMethod]
	public void Test_03_IsComplete_SixDigitsOnly()
	{
		Assert.IsTrue(CodeEntryRules.IsComplete("012345"));
		Assert.IsFalse(CodeEntryRules.IsComplete("12345"));
		Assert.IsFalse(CodeEntryRules.IsComplete("1234567"));
		Assert.IsFalse(CodeEntryRules.IsComplete("12a456"));
		Assert.IsFalse(CodeEntryRules.IsComplete(null));
	}

	/// <summary>Checks a complete code while it is typed, or again after a check that failed, but not while busy.</summary>
	[TestMethod]
	public void Test_04_CanVerify_CompleteCodeWhileEnteringOrFailed()
	{
		Assert.IsTrue(CodeEntryRules.CanVerify("123456", CodeEntryState.Entering, false));
		Assert.IsTrue(CodeEntryRules.CanVerify("123456", CodeEntryState.Failed, false));
		Assert.IsFalse(CodeEntryRules.CanVerify("12345", CodeEntryState.Entering, false));
		Assert.IsFalse(CodeEntryRules.CanVerify("123456", CodeEntryState.Entering, true));
		Assert.IsFalse(CodeEntryRules.CanVerify("123456", CodeEntryState.Checking, false));
		Assert.IsFalse(CodeEntryRules.CanVerify("123456", CodeEntryState.Accepted, false));
	}

	/// <summary>Never checks a wrong or expired code again: the user needs a new one.</summary>
	[TestMethod]
	public void Test_05_CanVerify_NeverAfterWrongOrExpired()
	{
		Assert.IsFalse(CodeEntryRules.CanVerify("123456", CodeEntryState.Wrong, false));
		Assert.IsFalse(CodeEntryRules.CanVerify("123456", CodeEntryState.Expired, false));
	}

	/// <summary>Lets the user ask for a new code only once the wait is over, also after a wrong code.</summary>
	[TestMethod]
	public void Test_06_CanAskForNewCode_AfterTheWait()
	{
		Assert.IsFalse(CodeEntryRules.CanAskForNewCode(CodeEntryState.Entering, 45, false));
		Assert.IsTrue(CodeEntryRules.CanAskForNewCode(CodeEntryState.Entering, 0, false));
		Assert.IsTrue(CodeEntryRules.CanAskForNewCode(CodeEntryState.Failed, 0, false));
		Assert.IsFalse(CodeEntryRules.CanAskForNewCode(CodeEntryState.Wrong, 20, false));
		Assert.IsTrue(CodeEntryRules.CanAskForNewCode(CodeEntryState.Wrong, 0, false));
		Assert.IsFalse(CodeEntryRules.CanAskForNewCode(CodeEntryState.Entering, 0, true));
	}

	/// <summary>Lets the user ask for a new code at once when the code ran out, even while the wait goes on.</summary>
	[TestMethod]
	public void Test_07_CanAskForNewCode_AtOnceWhenExpired()
	{
		Assert.IsTrue(CodeEntryRules.CanAskForNewCode(CodeEntryState.Expired, 280, false));
	}

	/// <summary>Never asks for a new code while the code is checked or after it was accepted.</summary>
	[TestMethod]
	public void Test_08_CanAskForNewCode_NotWhileCheckingOrAccepted()
	{
		Assert.IsFalse(CodeEntryRules.CanAskForNewCode(CodeEntryState.Checking, 0, false));
		Assert.IsFalse(CodeEntryRules.CanAskForNewCode(CodeEntryState.Accepted, 0, false));
	}

	/// <summary>Shows the wait while it runs, also after a wrong code, and the button once the code ran out or the wait is over.</summary>
	[TestMethod]
	public void Test_09_IsWaitingForNewCode()
	{
		Assert.IsTrue(CodeEntryRules.IsWaitingForNewCode(CodeEntryState.Entering, 45));
		Assert.IsTrue(CodeEntryRules.IsWaitingForNewCode(CodeEntryState.Failed, 1));
		Assert.IsTrue(CodeEntryRules.IsWaitingForNewCode(CodeEntryState.Wrong, 20));
		Assert.IsFalse(CodeEntryRules.IsWaitingForNewCode(CodeEntryState.Entering, 0));
		Assert.IsFalse(CodeEntryRules.IsWaitingForNewCode(CodeEntryState.Expired, 45));
		Assert.IsFalse(CodeEntryRules.IsWaitingForNewCode(CodeEntryState.Accepted, 45));
	}

	/// <summary>After a wrong code, waits at least a short while and never less than the wait that was running; not at all
	/// after a code that ran out; and keeps the wait otherwise.</summary>
	[TestMethod]
	public void Test_09a_SecondsLeftAfterCheck()
	{
		Assert.AreEqual(290, CodeEntryRules.SecondsLeftAfterCheck(CodeEntryState.Wrong, 290));
		Assert.AreEqual(CodeEntryRules.WrongCodeWaitSeconds, CodeEntryRules.SecondsLeftAfterCheck(CodeEntryState.Wrong, 0));
		Assert.AreEqual(CodeEntryRules.WrongCodeWaitSeconds, CodeEntryRules.SecondsLeftAfterCheck(CodeEntryState.Wrong, 5));
		Assert.AreEqual(0, CodeEntryRules.SecondsLeftAfterCheck(CodeEntryState.Expired, 290));
		Assert.AreEqual(45, CodeEntryRules.SecondsLeftAfterCheck(CodeEntryState.Failed, 45));
	}

	/// <summary>Writes the wait as minutes and seconds.</summary>
	[TestMethod]
	public void Test_10_FormatWait_MinutesAndSeconds()
	{
		Assert.AreEqual("0:45", CodeEntryRules.FormatWait(45));
		Assert.AreEqual("5:00", CodeEntryRules.FormatWait(300));
		Assert.AreEqual("1:05", CodeEntryRules.FormatWait(65));
		Assert.AreEqual("0:00", CodeEntryRules.FormatWait(-3));
	}

	/// <summary>Takes away a message about a failed check when the user types, but keeps a wrong or expired code.</summary>
	[TestMethod]
	public void Test_11_AfterTyping_OnlyFailedGoesAway()
	{
		Assert.AreEqual(CodeEntryState.Entering, CodeEntryRules.AfterTyping(CodeEntryState.Failed));
		Assert.AreEqual(CodeEntryState.Wrong, CodeEntryRules.AfterTyping(CodeEntryState.Wrong));
		Assert.AreEqual(CodeEntryState.Expired, CodeEntryRules.AfterTyping(CodeEntryState.Expired));
		Assert.AreEqual(CodeEntryState.Entering, CodeEntryRules.AfterTyping(CodeEntryState.Entering));
	}

	/// <summary>Reads a refused code as wrong.</summary>
	[TestMethod]
	public void Test_12_FromResponse_StatusFalse_Wrong()
	{
		Dictionary<string, object> Answer = new() { ["Status"] = false };

		Assert.AreEqual(CodeEntryState.Wrong, CodeEntryRules.FromResponse(Answer, true).State);
		Assert.AreEqual(CodeEntryState.Wrong, CodeEntryRules.FromResponse(Answer, false).State);
	}

	/// <summary>Reads an accepted phone number with the provider the service chose.</summary>
	[TestMethod]
	public void Test_13_FromResponse_PhoneAccepted_NamesProvider()
	{
		Dictionary<string, object> Answer = new()
		{
			["Status"] = true,
			["Domain"] = "provider.example",
			["Key"] = "key",
			["Secret"] = "secret",
			["Temporary"] = true
		};

		CodeCheckResult Result = CodeEntryRules.FromResponse(Answer, true);

		Assert.IsTrue(Result.IsAccepted);
		Assert.AreEqual("provider.example", Result.Domain);
		Assert.AreEqual("key", Result.Key);
		Assert.AreEqual("secret", Result.Secret);
		Assert.IsTrue(Result.IsTemporary);
	}

	/// <summary>Counts an accepted phone number without a provider as a failed check, so nothing half is saved.</summary>
	[TestMethod]
	public void Test_14_FromResponse_PhoneAcceptedWithoutProvider_Failed()
	{
		Dictionary<string, object> Answer = new() { ["Status"] = true, ["Domain"] = string.Empty };

		Assert.AreEqual(CodeEntryState.Failed, CodeEntryRules.FromResponse(Answer, true).State);
	}

	/// <summary>Reads an accepted email address, which names no provider.</summary>
	[TestMethod]
	public void Test_15_FromResponse_EmailAccepted()
	{
		Dictionary<string, object> Answer = new() { ["Status"] = true };

		Assert.IsTrue(CodeEntryRules.FromResponse(Answer, false).IsAccepted);
	}

	/// <summary>Counts an answer that can't be read as a failed check.</summary>
	[TestMethod]
	public void Test_16_FromResponse_Unreadable_Failed()
	{
		Assert.AreEqual(CodeEntryState.Failed, CodeEntryRules.FromResponse(null, false).State);
		Assert.AreEqual(CodeEntryState.Failed, CodeEntryRules.FromResponse(new Dictionary<string, object>(), false).State);
		Assert.AreEqual(CodeEntryState.Failed, CodeEntryRules.FromResponse(new Dictionary<string, object> { ["Status"] = "true" }, false).State);
	}

	/// <summary>Reads a bad request as an expired code, and any other problem as a failed check.</summary>
	[TestMethod]
	public void Test_17_FromError_BadRequestIsExpired()
	{
		Assert.AreEqual(CodeEntryState.Expired, CodeEntryRules.FromError(400).State);
		Assert.AreEqual(CodeEntryState.Failed, CodeEntryRules.FromError(500).State);
		Assert.AreEqual(CodeEntryState.Failed, CodeEntryRules.FromError(null).State);
	}

	/// <summary>Shows the service's own text only when it refuses for now, after too many failed logins.</summary>
	[TestMethod]
	public void Test_17a_IsRefusedForNow_OnlyTooManyRequests()
	{
		Assert.IsTrue(CodeEntryRules.IsRefusedForNow(429));
		Assert.IsFalse(CodeEntryRules.IsRefusedForNow(400));
		Assert.IsFalse(CodeEntryRules.IsRefusedForNow(null));
	}

	/// <summary>Sends again as a resend while the user hasn't tried the code, and as a new code once it is gone.</summary>
	[TestMethod]
	public void Test_17b_ShouldResend_UntriedCodeOnly()
	{
		Assert.IsTrue(CodeEntryRules.ShouldResend(CodeEntryState.Entering));
		Assert.IsTrue(CodeEntryRules.ShouldResend(CodeEntryState.Failed));
		Assert.IsFalse(CodeEntryRules.ShouldResend(CodeEntryState.Wrong));
		Assert.IsFalse(CodeEntryRules.ShouldResend(CodeEntryState.Expired));
		Assert.IsFalse(CodeEntryRules.ShouldResend(CodeEntryState.Accepted));
	}

	/// <summary>Holds back a code only to the number or address the last code went to, while the wait runs.</summary>
	[TestMethod]
	public void Test_17c_IsSendHeldBack_SameDestinationOnly()
	{
		Assert.IsTrue(CodeEntryRules.IsSendHeldBack("+46701234567", "+46701234567", 120));
		Assert.IsTrue(CodeEntryRules.IsSendHeldBack(" Elin@Example.com ", "elin@example.com", 10));
		Assert.IsFalse(CodeEntryRules.IsSendHeldBack("+46709999999", "+46701234567", 120));
		Assert.IsFalse(CodeEntryRules.IsSendHeldBack("+46701234567", "+46701234567", 0));
		Assert.IsFalse(CodeEntryRules.IsSendHeldBack("+46701234567", string.Empty, 120));
	}

	/// <summary>Offers a way back to the code while the wait runs for it and it may still be right.</summary>
	[TestMethod]
	public void Test_17d_OffersBackToCode()
	{
		Assert.IsTrue(CodeEntryRules.OffersBackToCode("+46701234567", "+46701234567", 120, CodeEntryState.Entering));
		Assert.IsFalse(CodeEntryRules.OffersBackToCode("+46701234567", "+46701234567", 120, CodeEntryState.Wrong));
		Assert.IsFalse(CodeEntryRules.OffersBackToCode("+46709999999", "+46701234567", 120, CodeEntryState.Entering));
		Assert.IsFalse(CodeEntryRules.OffersBackToCode("+46701234567", "+46701234567", 0, CodeEntryState.Entering));
	}

	/// <summary>Shows a wrong code, makes the user wait a short while for a new one, and never checks the wrong code again.</summary>
	[TestMethod]
	public void Test_18_FakeService_WrongCode_ShortWaitThenNewCode()
	{
		MockVerificationService Service = new();
		Service.Send(false);

		CodeCheckResult Result = Service.Check("999999", true);
		int Wait = CodeEntryRules.SecondsLeftAfterCheck(Result.State, 3);

		Assert.AreEqual(CodeEntryState.Wrong, Result.State);
		Assert.AreEqual(CodeEntryRules.WrongCodeWaitSeconds, Wait);
		Assert.AreEqual(1, Service.FailedLogins);
		Assert.IsFalse(CodeEntryRules.CanAskForNewCode(Result.State, Wait, false));
		Assert.IsTrue(CodeEntryRules.CanAskForNewCode(Result.State, 0, false));
		Assert.IsFalse(CodeEntryRules.CanVerify("999999", CodeEntryRules.AfterTyping(Result.State), false));
		Assert.AreEqual(1, Service.Checks);
	}

	/// <summary>Shows an expired code when none is waiting, and asks for a new one at once.</summary>
	[TestMethod]
	public void Test_19_FakeService_ExpiredCode_NewCodeAtOnce()
	{
		MockVerificationService Service = new();
		Service.Send(false);
		Service.Expire();

		CodeCheckResult Result = Service.Check("111111", false);

		Assert.AreEqual(CodeEntryState.Expired, Result.State);
		Assert.IsTrue(CodeEntryRules.CanAskForNewCode(Result.State, CodeEntryRules.SecondsLeftAfterCheck(Result.State, 20), false));
	}

	/// <summary>Accepts the right code after a new one has been sent for a wrong one, without another failed login.</summary>
	[TestMethod]
	public void Test_20_FakeService_NewCodeAfterWrong_Accepted()
	{
		MockVerificationService Service = new();
		Service.Send(false);
		Assert.AreEqual(CodeEntryState.Wrong, Service.Check("999999", true).State);

		Service.Send(CodeEntryRules.ShouldResend(CodeEntryState.Wrong));
		CodeCheckResult Result = Service.Check(Service.WaitingCode!, true);

		Assert.IsTrue(Result.IsAccepted);
		Assert.AreEqual("provider.example", Result.Domain);
		Assert.AreEqual(1, Service.FailedLogins);
	}

	/// <summary>Sends an untried code again as a resend, which the service doesn't count as a failed login.</summary>
	[TestMethod]
	public void Test_21_FakeService_ResendUntriedCode_NoFailedLogin()
	{
		MockVerificationService Service = new();
		Service.Send(false);
		string? First = Service.WaitingCode;

		Service.Send(CodeEntryRules.ShouldResend(CodeEntryState.Entering));

		Assert.AreEqual(First, Service.WaitingCode);
		Assert.AreEqual(0, Service.FailedLogins);
		Assert.AreEqual(2, Service.Messages);
	}
}
