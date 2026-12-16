using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks how the app asks before it shows or sends the user's ID, and how the name of the one who gets it is cleaned
/// before the PIN sheet shows it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdShareRulesTests
{
	/// <summary>Sending the identity requires fresh, strong confirmation and identifies the recipient.</summary>
	/// <param name="Act">Action that shares an identity.</param>
	/// <param name="Purpose">Authentication purpose presented to the user.</param>
	/// <param name="Explain">Whether the user needs a separate explanation of what is shared.</param>
	[TestMethod]
	[DataRow(OwnIdShareAct.ContactRequest, AuthenticationPurpose.ShareIdentity, true)]
	[DataRow(OwnIdShareAct.ChatMessage, AuthenticationPurpose.ShareIdentity, true)]
	[DataRow(OwnIdShareAct.GroupMessage, AuthenticationPurpose.ShareIdentity, true)]
	[DataRow(OwnIdShareAct.AnswerRequest, AuthenticationPurpose.PetitionIdentity, false)]
	public void Test_01_SendIdentity(OwnIdShareAct Act, AuthenticationPurpose Purpose, bool Explain)
	{
		OwnIdShareCheck Check = IdShareRules.CheckFor(Act);
		Assert.AreEqual(new OwnIdShareCheck(Purpose, true, Explain, true), Check);
		Assert.IsTrue(UnlockPolicy.RequiresStrongConfirmation(Check.Purpose));
	}

	/// <summary>Sharing a request link or code uses the existing view authorization.</summary>
	[TestMethod]
	public void Test_02_ShareReference()
	{
		OwnIdShareCheck Expected = new(AuthenticationPurpose.ViewId, false, false, false);
		Assert.AreEqual(Expected, IdShareRules.CheckFor(OwnIdShareAct.ShareCode));
		Assert.AreEqual(Expected, IdShareRules.CheckFor(OwnIdShareAct.CopyLink));
	}

	/// <summary>Opening Show my ID puts the ID on the screen for whoever holds the phone, so it asks every time, even right after
	/// the user confirmed who they are for something else.</summary>
	[TestMethod]
	public void Test_04a_ShowCode_AsksEveryTime()
	{
		OwnIdShareCheck Check = IdShareRules.CheckFor(OwnIdShareAct.ShowCode);

		Assert.AreEqual(AuthenticationPurpose.ViewId, Check.Purpose);
		Assert.IsTrue(Check.Force);
		Assert.IsFalse(Check.AsksWhatTheyGet);
		Assert.IsTrue(UnlockPolicy.NeedsAuthentication(new DateTime(2026, 12, 10, 12, 0, 1, DateTimeKind.Utc),
			new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc), TimeSpan.FromMinutes(5), Check.Force, Check.Purpose));
	}

	/// <summary>Keeps an ordinary name as it is, trimmed.</summary>
	[TestMethod]
	public void Test_08_CleanName_Plain()
	{
		Assert.AreEqual("Erik Johansson", IdShareRules.CleanName("  Erik Johansson "));
		Assert.AreEqual("Ana María", IdShareRules.CleanName("Ana María"));
	}

	/// <summary>Removes characters that are invisible or steer how text is shown, so a name cannot hide or reverse the rest
	/// of the line.</summary>
	[TestMethod]
	public void Test_09_CleanName_RemovesFormatCharacters()
	{
		Assert.AreEqual("Erik", IdShareRules.CleanName("E\u200Brik"));
		Assert.AreEqual("Eve evil", IdShareRules.CleanName("Eve \u202Eevil\u202C"));
		Assert.AreEqual("Eve", IdShareRules.CleanName("\u2066Eve\u2069"));
		Assert.AreEqual("Eve", IdShareRules.CleanName("\uFEFFEve"));
	}

	/// <summary>Puts a name on one line: control characters, line breaks and runs of space become one space.</summary>
	[TestMethod]
	public void Test_10_CleanName_OneLine()
	{
		Assert.AreEqual("Erik Johansson", IdShareRules.CleanName("Erik\r\n\tJohansson"));
		Assert.AreEqual("Erik Johansson", IdShareRules.CleanName("Erik\u2028Johansson"));
		Assert.AreEqual("Erik Johansson", IdShareRules.CleanName("Erik\u0007Johansson"));
	}

	/// <summary>Shows nothing for a name with nothing visible in it.</summary>
	[TestMethod]
	public void Test_11_CleanName_Empty_IsNull()
	{
		Assert.IsNull(IdShareRules.CleanName(null));
		Assert.IsNull(IdShareRules.CleanName(string.Empty));
		Assert.IsNull(IdShareRules.CleanName(" \t\u200B\u202E "));
	}

	/// <summary>Cuts a long name, ending it with an ellipsis, so the rest of the line still shows.</summary>
	[TestMethod]
	public void Test_12_CleanName_LongIsCut()
	{
		string? Name = IdShareRules.CleanName(new string('a', 200));

		Assert.IsNotNull(Name);
		Assert.AreEqual(IdShareRules.MaxNameLength, Name.Length);
		Assert.AreEqual(IdShareRules.Ellipsis, Name[^1]);
	}

	/// <summary>Never cuts a character made of two code units in half.</summary>
	[TestMethod]
	public void Test_13_CleanName_NeverSplitsSurrogates()
	{
		string Long = new string('a', IdShareRules.MaxNameLength - 2) + "\U0001F600" + "tail";
		string? Name = IdShareRules.CleanName(Long);

		Assert.IsNotNull(Name);
		Assert.IsTrue(Name.Length <= IdShareRules.MaxNameLength);
		Assert.IsFalse(char.IsHighSurrogate(Name[^2]), "The cut leaves no half character before the ellipsis.");
		Assert.AreEqual(IdShareRules.Ellipsis, Name[^1]);
	}

	/// <summary>Keeps a name that is exactly as long as allowed.</summary>
	[TestMethod]
	public void Test_14_CleanName_AtLimit_Kept()
	{
		string Exact = new string('b', IdShareRules.MaxNameLength);

		Assert.AreEqual(Exact, IdShareRules.CleanName(Exact));
	}

	/// <summary>Removes tag characters, which are invisible format characters outside the basic plane.</summary>
	[TestMethod]
	public void Test_15_CleanName_RemovesTagCharacters()
	{
		Assert.AreEqual("Eve", IdShareRules.CleanName("\U000E0001E\U000E0041ve"));
		Assert.AreEqual("Eve", IdShareRules.CleanName("Eve\U000E007F"));
	}

	/// <summary>Drops halves of characters that have no other half.</summary>
	[TestMethod]
	public void Test_16_CleanName_DropsLoneSurrogates()
	{
		Assert.AreEqual("Eve", IdShareRules.CleanName("E\uD800ve"));
		Assert.AreEqual("Eve", IdShareRules.CleanName("Eve\uDC00"));
		Assert.IsNull(IdShareRules.CleanName("\uD800"));
	}

	/// <summary>Takes letters that look blank as spaces, so a name that looks empty shows nothing, and the sheet falls back.</summary>
	[TestMethod]
	public void Test_17_CleanName_BlankLetters_AreSpaces()
	{
		Assert.IsNull(IdShareRules.CleanName("\u3164"));
		Assert.IsNull(IdShareRules.CleanName("\uFFA0 \u115F\u1160\u2800"));
		Assert.AreEqual("Eve Berg", IdShareRules.CleanName("Eve\u3164Berg"));
		Assert.AreEqual("Eve Berg", IdShareRules.CleanName("Eve\u2800\u2800Berg"));
	}

	/// <summary>Keeps at most two combining marks after a letter, so a name can't grow over the lines around it.</summary>
	[TestMethod]
	public void Test_18_CleanName_CapsCombiningMarks()
	{
		string Name = "e" + new string('\u0301', 20) + "va";

		Assert.AreEqual("e\u0301\u0301va", IdShareRules.CleanName(Name));
	}

	/// <summary>Drops a combining mark with no letter before it, at the start of the name or of a word.</summary>
	[TestMethod]
	public void Test_19_CleanName_DropsMarkWithoutLetter()
	{
		Assert.AreEqual("Eve", IdShareRules.CleanName("\u0301Eve"));
		Assert.AreEqual("Eve Berg", IdShareRules.CleanName("Eve \u0301Berg"));
	}

	/// <summary>Keeps an ordinary accent written as a combining mark.</summary>
	[TestMethod]
	public void Test_20_CleanName_KeepsAccent()
	{
		Assert.AreEqual("Jose\u0301", IdShareRules.CleanName("Jose\u0301"));
	}

	/// <summary>Keeps the end of an over-long address, where the domain is, starting it with an ellipsis.</summary>
	[TestMethod]
	public void Test_21_CleanAddress_LongKeepsDomain()
	{
		string? Shown = IdShareRules.CleanAddress(new string('a', 200) + "@evil.example");

		Assert.IsNotNull(Shown);
		Assert.AreEqual(IdShareRules.MaxAddressLength, Shown.Length);
		Assert.AreEqual(IdShareRules.Ellipsis, Shown[0]);
		Assert.IsTrue(Shown.EndsWith("@evil.example", StringComparison.Ordinal), Shown);
	}

	/// <summary>Shows an ordinary address whole, cleaned like a name.</summary>
	[TestMethod]
	public void Test_22_CleanAddress_ShortKept()
	{
		Assert.AreEqual("alice@evil.example", IdShareRules.CleanAddress(" alice@evil.example\u200B "));
		Assert.IsNull(IdShareRules.CleanAddress(null));
	}

	/// <summary>Names the one who gets the ID by the name in their checked ID, else by their whole chat address, never by the
	/// part before the @ alone.</summary>
	[TestMethod]
	public void Test_23_RecipientLabel()
	{
		Assert.AreEqual("Alice Berg", IdShareRules.RecipientLabel("Alice Berg", "alice@evil.example"));
		Assert.AreEqual("alice@evil.example", IdShareRules.RecipientLabel(null, "alice@evil.example"));
		Assert.AreEqual("alice@evil.example", IdShareRules.RecipientLabel("\u200B\u3164", "alice@evil.example"));
		Assert.IsNull(IdShareRules.RecipientLabel(null, null));
	}
}
