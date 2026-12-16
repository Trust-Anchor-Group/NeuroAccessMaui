using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks code entry, retry timing and verification responses for phone and email.</summary>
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

	/// <summary>Allows an immediate retry after expiry and respects active checks and cooldowns.</summary>
	/// <param name="State">Where the code entry stands.</param>
	/// <param name="SecondsLeft">The seconds left of the wait between codes.</param>
	/// <param name="IsBusy">If the step is busy with something else.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(CodeEntryState.Entering, 45, false, false)]
	[DataRow(CodeEntryState.Entering, 0, false, true)]
	[DataRow(CodeEntryState.Failed, 0, false, true)]
	[DataRow(CodeEntryState.Wrong, 20, false, false)]
	[DataRow(CodeEntryState.Wrong, 0, false, true)]
	[DataRow(CodeEntryState.Entering, 0, true, false)]
	[DataRow(CodeEntryState.Expired, 280, false, true)]
	[DataRow(CodeEntryState.Checking, 0, false, false)]
	[DataRow(CodeEntryState.Accepted, 0, false, false)]
	public void Test_06_CanAskForNewCode(CodeEntryState State, int SecondsLeft, bool IsBusy, bool Expected)
	{
		Assert.AreEqual(Expected, CodeEntryRules.CanAskForNewCode(State, SecondsLeft, IsBusy));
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
}
