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

	private static readonly DateTime expiredOn = new(2028, 3, 14);

	/// <summary>Opens a code that signs in to a website, also without an ID, as the general scanner always has.</summary>
	[TestMethod]
	public void Test_01_SignIn_OpensWithoutId()
	{
		ScanDecision Decision = ScanDecider.Decide(signInCode, GeneralWithoutId(ScanIdStatus.Missing));

		Assert.AreEqual(ScanOutcome.Open, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.SignIn, Decision.Kind);
	}

	/// <summary>Protected codes open with a valid ID and otherwise explain which ID is needed.</summary>
	/// <param name="Code">Text read by the scanner.</param>
	/// <param name="Kind">Expected code classification.</param>
	/// <param name="Status">Reason the current ID is unusable.</param>
	[TestMethod]
	[DataRow(personCode, ScanCodeKind.Person, ScanIdStatus.Missing)]
	[DataRow(contractCode, ScanCodeKind.Contract, ScanIdStatus.Expired)]
	[DataRow(thingCode, ScanCodeKind.Thing, ScanIdStatus.BeingChecked)]
	[DataRow(paymentCode, ScanCodeKind.Payment, ScanIdStatus.Missing)]
	[DataRow(tokenCode, ScanCodeKind.Token, ScanIdStatus.Missing)]
	[DataRow(chatCode, ScanCodeKind.Chat, ScanIdStatus.Missing)]
	public void Test_02_ProtectedCode(string Code, ScanCodeKind Kind, ScanIdStatus Status)
	{
		Assert.AreEqual(ScanOutcome.Open, ScanDecider.Decide(Code, GeneralWithId()).Outcome);

		ScanDecision Decision = ScanDecider.Decide(Code, GeneralWithoutId(Status));
		Assert.AreEqual(ScanOutcome.NeedsId, Decision.Outcome);
		Assert.AreEqual(Kind, Decision.Kind);
		Assert.AreEqual(Status, Decision.IdStatus);
		Assert.AreEqual(Status == ScanIdStatus.Expired ? expiredOn : (DateTime?)null, Decision.IdExpiredOn);
	}

	/// <summary>The general scanner hides sensitive payloads even when the user has a valid ID.</summary>
	/// <param name="Code">Text that the general scanner cannot open.</param>
	/// <param name="Kind">Expected code classification.</param>
	/// <param name="ShowsText">Whether the user can see and copy the payload.</param>
	[TestMethod]
	[DataRow(invitationCode, ScanCodeKind.Invitation, false)]
	[DataRow(appReturnCode, ScanCodeKind.AppReturn, false)]
	[DataRow(encryptedCode, ScanCodeKind.Encrypted, false)]
	[DataRow(webCode, ScanCodeKind.WebLink, true)]
	[DataRow("HTTP://EXAMPLE.COM", ScanCodeKind.WebLink, true)]
	[DataRow(emailCode, ScanCodeKind.Email, true)]
	[DataRow(plainText, ScanCodeKind.Other, true)]
	[DataRow(unknownSchemeCode, ScanCodeKind.Other, true)]
	public void Test_08_CannotOpen(string Code, ScanCodeKind Kind, bool ShowsText)
	{
		AssertCantOpen(Code, Kind, ShowsText, GeneralWithId());
		AssertCantOpen(Code, Kind, ShowsText, GeneralWithoutId(ScanIdStatus.Missing));
	}

	/// <summary>Opens an invitation in the scan for invitations, as onboarding uses it.</summary>
	[TestMethod]
	public void Test_09_Invitation_OpensInInvitationScan()
	{
		ScanDecision Decision = ScanDecider.Decide(invitationCode, new ScanRequest(["obinfo"]));

		Assert.AreEqual(ScanOutcome.Open, Decision.Outcome);
		Assert.AreEqual(ScanCodeKind.Invitation, Decision.Kind);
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
		return ScanRequest.ForGeneralScan(ScanCodeKinds.AllowedSchemes(ScanIdStatus.Valid), ScanIdStatus.Valid, null);
	}

	private static ScanRequest GeneralWithoutId(ScanIdStatus Status)
	{
		return ScanRequest.ForGeneralScan(ScanCodeKinds.AllowedSchemes(Status), Status, Status == ScanIdStatus.Expired ? expiredOn : null);
	}

	private static void AssertCantOpen(string Code, ScanCodeKind Kind, bool ShowsText, ScanRequest Request)
	{
		ScanDecision Decision = ScanDecider.Decide(Code, Request);

		Assert.AreEqual(ScanOutcome.CantOpen, Decision.Outcome, Code);
		Assert.AreEqual(Kind, Decision.Kind, Code);
		Assert.AreEqual(ShowsText, Decision.ShowsText, Code);
	}
}
