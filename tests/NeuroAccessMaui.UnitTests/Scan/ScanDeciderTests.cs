using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UnitTests.Scan;

/// <summary>Checks what happens after a scan, for each kind of code the app handles, in the general scanner and in scans for
/// one kind of code.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ScanDeciderTests
{
	private const string signInCode = "tagsign:legal.lab.tagroot.io,8f3e1c0b";
	private const string personCode = "iotid:2a6f1d3c-7e3b-4c1e-9a77-0c2b5f3e9d10@legal.lab.tagroot.io";
	private const string contractCode = "iotsc:2a6f1d3c-7e3b-4c1e-9a77-0c2b5f3e9d10@legal.lab.tagroot.io";
	private const string thingCode = "iotdisco:CLAIM=1;R=registry.lab.tagroot.io;KEY=4f7a";
	private const string paymentCode = "edaler:id=7d1c;f=alice@lab.tagroot.io;t=bob@lab.tagroot.io;am=10;cu=EUR;cr=edaler.lab.tagroot.io;ex=2028-03-14T00:00:00Z;s=9a8b";
	private const string tokenCode = "nfeat:2a6f1d3c@edaler.lab.tagroot.io";
	private const string chatCode = "xmpp:alice@lab.tagroot.io";
	private const string invitationCode = "obinfo:id.tagroot.io:ABC123:a2V5a2V5a2V5a2V5a2V5aw==:aXZpdml2aXZpdml2aXZpdg==";
	private const string appReturnCode = "neuroaccess:payment?token=abc";
	private const string encryptedCode = "aes256:a2V5:ZGF0YQ==";
	private const string webCode = "https://example.com/menu";
	private const string emailCode = "mailto:alice@example.com";
	private const string plainText = "SN 4F7-221-90A, Model HX-200";
	private const string unknownSchemeCode = "spotify:track:6rqhFgbbKwnb9MLmUQDhG6";

	private static readonly string[] schemesWithId = ["tagsign", "iotid", "iotsc", "iotdisco", "xmpp", "edaler", "nfeat"];
	private static readonly string[] schemesWithoutId = ["tagsign"];
	private static readonly DateTime expiredOn = new(2028, 3, 14);

	/// <summary>Opens a code that signs in to a website, also without an ID, as the general scanner always has.</summary>
	[TestMethod]
	public void Test_01_SignIn_OpensWithoutId()
	{
		ScanDecision Decision = ScanDecider.Decide(signInCode, GeneralWithoutId(ScanIdStatus.Missing));

		Assert.AreEqual(ScanOutcome.Open, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.SignIn, Decision.Kind);
	}

	/// <summary>Opens a person's ID code with a valid ID, and asks for an ID without one.</summary>
	[TestMethod]
	public void Test_02_Person_OpensWithIdAndNeedsOneWithout()
	{
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(personCode, GeneralWithId()).Outcome);

		ScanDecision Decision = ScanDecider.Decide(personCode, GeneralWithoutId(ScanIdStatus.Missing));
		Assert.AreEqual(ScanOutcome.NeedsId, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.Person, Decision.Kind);
		Assert.AreEqual(ScanIdStatus.Missing, Decision.IdStatus);
		Assert.IsNull(Decision.IdExpiredOn);
	}

	/// <summary>Opens a contract code with a valid ID, and asks to renew an ID that has expired, with its end date.</summary>
	[TestMethod]
	public void Test_03_Contract_OpensWithIdAndAsksToRenewExpired()
	{
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(contractCode, GeneralWithId()).Outcome);

		ScanDecision Decision = ScanDecider.Decide(contractCode, GeneralWithoutId(ScanIdStatus.Expired));
		Assert.AreEqual(ScanOutcome.NeedsId, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.Contract, Decision.Kind);
		Assert.AreEqual(ScanIdStatus.Expired, Decision.IdStatus);
		Assert.AreEqual<DateTime?>(expiredOn, Decision.IdExpiredOn);
	}

	/// <summary>Opens a thing's code with a valid ID, and says the ID is being checked when it is.</summary>
	[TestMethod]
	public void Test_04_Thing_OpensWithIdAndWaitsForCheckedId()
	{
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(thingCode, GeneralWithId()).Outcome);

		ScanDecision Decision = ScanDecider.Decide(thingCode, GeneralWithoutId(ScanIdStatus.BeingChecked));
		Assert.AreEqual(ScanOutcome.NeedsId, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.Thing, Decision.Kind);
		Assert.AreEqual(ScanIdStatus.BeingChecked, Decision.IdStatus);
		Assert.IsNull(Decision.IdExpiredOn);
	}

	/// <summary>Opens a payment code with a valid ID, and asks for an ID without one.</summary>
	[TestMethod]
	public void Test_05_Payment_OpensWithIdAndNeedsOneWithout()
	{
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(paymentCode, GeneralWithId()).Outcome);

		ScanDecision Decision = ScanDecider.Decide(paymentCode, GeneralWithoutId(ScanIdStatus.Missing));
		Assert.AreEqual(ScanOutcome.NeedsId, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.Payment, Decision.Kind);
	}

	/// <summary>Opens a token code with a valid ID, and asks for an ID without one.</summary>
	[TestMethod]
	public void Test_06_Token_OpensWithIdAndNeedsOneWithout()
	{
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(tokenCode, GeneralWithId()).Outcome);

		ScanDecision Decision = ScanDecider.Decide(tokenCode, GeneralWithoutId(ScanIdStatus.Missing));
		Assert.AreEqual(ScanOutcome.NeedsId, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.Token, Decision.Kind);
	}

	/// <summary>Opens a chat address with a valid ID, and asks for an ID without one.</summary>
	[TestMethod]
	public void Test_07_Chat_OpensWithIdAndNeedsOneWithout()
	{
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(chatCode, GeneralWithId()).Outcome);

		ScanDecision Decision = ScanDecider.Decide(chatCode, GeneralWithoutId(ScanIdStatus.Missing));
		Assert.AreEqual(ScanOutcome.NeedsId, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.Chat, Decision.Kind);
	}

	/// <summary>Says an invitation can't be opened in the general scanner, without showing its text, which holds its key.</summary>
	[TestMethod]
	public void Test_08_Invitation_CantOpenInGeneralScanAndHidesText()
	{
		AssertCantOpen(invitationCode, ScanCodeKind.Invitation, false, GeneralWithId());
		AssertCantOpen(invitationCode, ScanCodeKind.Invitation, false, GeneralWithoutId(ScanIdStatus.Missing));
	}

	/// <summary>Opens an invitation in the scan for invitations, as onboarding uses it.</summary>
	[TestMethod]
	public void Test_09_Invitation_OpensInInvitationScan()
	{
		ScanDecision Decision = ScanDecider.Decide(invitationCode, new ScanRequest(["obinfo"]));

		Assert.AreEqual(ScanOutcome.Open, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.Invitation, Decision.Kind);
	}

	/// <summary>Says a link back from a payment page can't be opened by scanning it, without showing its text.</summary>
	[TestMethod]
	public void Test_10_AppReturn_CantOpenAndHidesText()
	{
		AssertCantOpen(appReturnCode, ScanCodeKind.AppReturn, false, GeneralWithId());
	}

	/// <summary>Says encrypted data can't be opened by scanning it, without showing its text.</summary>
	[TestMethod]
	public void Test_11_Encrypted_CantOpenAndHidesText()
	{
		AssertCantOpen(encryptedCode, ScanCodeKind.Encrypted, false, GeneralWithId());
	}

	/// <summary>Says a web link can't be opened, as the general scanner never opened web links, and shows the link.</summary>
	[TestMethod]
	public void Test_12_WebLink_CantOpenAndShowsText()
	{
		AssertCantOpen(webCode, ScanCodeKind.WebLink, true, GeneralWithId());
		AssertCantOpen("HTTP://EXAMPLE.COM", ScanCodeKind.WebLink, true, GeneralWithoutId(ScanIdStatus.Missing));
	}

	/// <summary>Says an e-mail link can't be opened, and shows it.</summary>
	[TestMethod]
	public void Test_13_Email_CantOpenAndShowsText()
	{
		AssertCantOpen(emailCode, ScanCodeKind.Email, true, GeneralWithId());
	}

	/// <summary>Says plain text, such as a serial number, can't be opened, and shows it, also without an ID.</summary>
	[TestMethod]
	public void Test_14_PlainText_CantOpenAndShowsText()
	{
		AssertCantOpen(plainText, ScanCodeKind.Other, true, GeneralWithId());
		AssertCantOpen(plainText, ScanCodeKind.Other, true, GeneralWithoutId(ScanIdStatus.Missing));
	}

	/// <summary>Says a link of another app can't be opened, and shows it.</summary>
	[TestMethod]
	public void Test_15_UnknownScheme_CantOpenAndShowsText()
	{
		AssertCantOpen(unknownSchemeCode, ScanCodeKind.Other, true, GeneralWithId());
	}

	/// <summary>Gives other codes the short line in a scan for one kind of code, as before, and never a sheet.</summary>
	[TestMethod]
	public void Test_16_PurposeScan_OtherCodes_NotUsableHere()
	{
		ScanRequest PersonScan = new(["iotid"]);

		Assert.AreEqual(ScanOutcome.NotUsableHere, ScanDecider.Decide(contractCode, PersonScan).Outcome);
		Assert.AreEqual(ScanOutcome.NotUsableHere, ScanDecider.Decide(plainText, PersonScan).Outcome);
		Assert.AreEqual(ScanOutcome.NotUsableHere, ScanDecider.Decide(webCode, PersonScan).Outcome);
		Assert.AreEqual(ScanOutcome.NotUsableHere, ScanDecider.Decide(invitationCode, PersonScan).Outcome);
	}

	/// <summary>Opens the code a scan for one kind of code asks for, whatever the user's ID, as before.</summary>
	[TestMethod]
	public void Test_17_PurposeScan_IgnoresId()
	{
		ScanRequest ContractScan = new(["iotsc"], false, ScanIdStatus.Missing, null);

		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(contractCode, ContractScan).Outcome);
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(personCode, new ScanRequest(["iotid"])).Outcome);
	}

	/// <summary>Opens any text in a scan that accepts any text.</summary>
	[TestMethod]
	public void Test_18_AnyTextScan_OpensEverything()
	{
		ScanRequest AnyText = new(Array.Empty<string>());

		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(plainText, AnyText).Outcome);
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(webCode, AnyText).Outcome);
	}

	/// <summary>Reads the scheme whatever its letter case, surrounding spaces, or the scheme://data form.</summary>
	[TestMethod]
	public void Test_19_SchemeCaseSpacesAndSlashes_Open()
	{
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide("  IOTSC:abc@legal.lab.tagroot.io  ", GeneralWithId()).Outcome);
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide("iotsc://abc@legal.lab.tagroot.io", GeneralWithId()).Outcome);
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide("TagSign:legal.lab.tagroot.io,8f3e1c0b", GeneralWithoutId(ScanIdStatus.Missing)).Outcome);
		Assert.AreEqual(ScanOutcome.NeedsId, ScanDecider.Decide("iotsc://abc@legal.lab.tagroot.io", GeneralWithoutId(ScanIdStatus.Missing)).Outcome);
	}

	/// <summary>Does nothing with empty text.</summary>
	[TestMethod]
	public void Test_20_EmptyText_NotUsableHere()
	{
		Assert.AreEqual(ScanOutcome.NotUsableHere, ScanDecider.Decide(string.Empty, GeneralWithId()).Outcome);
		Assert.AreEqual(ScanOutcome.NotUsableHere, ScanDecider.Decide("   ", GeneralWithId()).Outcome);
		Assert.AreEqual(ScanOutcome.NotUsableHere, ScanDecider.Decide(null, new ScanRequest(Array.Empty<string>())).Outcome);
	}

	/// <summary>Lists, in the general scanner, everything it opens with an ID, in the order of the design, also without an ID.</summary>
	[TestMethod]
	public void Test_21_ListedKinds_GeneralScan()
	{
		ScanCodeKind[] Expected =
		[
			ScanCodeKind.SignIn,
			ScanCodeKind.Person,
			ScanCodeKind.Payment,
			ScanCodeKind.Contract,
			ScanCodeKind.Token,
			ScanCodeKind.Thing
		];

		CollectionAssert.AreEqual(Expected, ScanDecider.ListedKinds(GeneralWithId()).ToArray());
		CollectionAssert.AreEqual(Expected, ScanDecider.ListedKinds(GeneralWithoutId(ScanIdStatus.Missing)).ToArray());
	}

	/// <summary>Lists, in a scan for one kind of code, only what it accepts, and nothing for kinds without a symbol.</summary>
	[TestMethod]
	public void Test_22_ListedKinds_PurposeScan()
	{
		CollectionAssert.AreEqual(new[] { ScanCodeKind.Person }, ScanDecider.ListedKinds(new ScanRequest(["iotid"])).ToArray());
		CollectionAssert.AreEqual(new[] { ScanCodeKind.Invitation }, ScanDecider.ListedKinds(new ScanRequest(["obinfo"])).ToArray());
		CollectionAssert.AreEqual(new[] { ScanCodeKind.SignIn, ScanCodeKind.Contract },
			ScanDecider.ListedKinds(new ScanRequest(["iotsc", "tagsign"])).ToArray());
		Assert.AreEqual(0, ScanDecider.ListedKinds(new ScanRequest(["xmpp"])).Count);
		Assert.AreEqual(0, ScanDecider.ListedKinds(new ScanRequest(Array.Empty<string>())).Count);
	}

	private static ScanRequest GeneralWithId()
	{
		return ScanRequest.ForGeneralScan(schemesWithId, ScanIdStatus.Valid, null);
	}

	private static ScanRequest GeneralWithoutId(ScanIdStatus Status)
	{
		return ScanRequest.ForGeneralScan(schemesWithoutId, Status, Status == ScanIdStatus.Expired ? expiredOn : null);
	}

	private static void AssertCantOpen(string Code, ScanCodeKind Kind, bool ShowsText, ScanRequest Request)
	{
		ScanDecision Decision = ScanDecider.Decide(Code, Request);

		Assert.AreEqual(ScanOutcome.CantOpen, Decision.Outcome, Code);
		Assert.AreEqual(Kind, Decision.Kind, Code);
		Assert.AreEqual(ShowsText, Decision.ShowsText, Code);
	}
}
