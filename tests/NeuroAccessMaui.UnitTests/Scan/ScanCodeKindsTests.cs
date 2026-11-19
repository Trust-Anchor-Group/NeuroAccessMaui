using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UnitTests.Scan;

/// <summary>Checks how a scanned text is told apart by its scheme, and which kinds need an approved ID or belong to the app.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ScanCodeKindsTests
{
	/// <summary>Tells each of the app's own schemes apart, in any letter case.</summary>
	[TestMethod]
	public void Test_01_FromText_AppSchemes()
	{
		Assert.AreEqual(ScanCodeKind.SignIn, ScanCodeKinds.FromText("tagsign:legal.lab.tagroot.io,8f3e"));
		Assert.AreEqual(ScanCodeKind.Person, ScanCodeKinds.FromText("iotid:abc@legal.lab.tagroot.io"));
		Assert.AreEqual(ScanCodeKind.Contract, ScanCodeKinds.FromText("IOTSC:abc@legal.lab.tagroot.io"));
		Assert.AreEqual(ScanCodeKind.Thing, ScanCodeKinds.FromText("iotdisco:R=registry.lab.tagroot.io"));
		Assert.AreEqual(ScanCodeKind.Payment, ScanCodeKinds.FromText("edaler:id=1;am=10"));
		Assert.AreEqual(ScanCodeKind.Token, ScanCodeKinds.FromText("nfeat:abc@edaler.lab.tagroot.io"));
		Assert.AreEqual(ScanCodeKind.Chat, ScanCodeKinds.FromText("xmpp:alice@lab.tagroot.io"));
		Assert.AreEqual(ScanCodeKind.Invitation, ScanCodeKinds.FromText("obinfo:id.tagroot.io:a:b:c"));
		Assert.AreEqual(ScanCodeKind.AppReturn, ScanCodeKinds.FromText("neuroaccess:payment"));
		Assert.AreEqual(ScanCodeKind.Encrypted, ScanCodeKinds.FromText("aes256:a:b"));
	}

	/// <summary>Tells web and e-mail links apart.</summary>
	[TestMethod]
	public void Test_02_FromText_WebAndEmail()
	{
		Assert.AreEqual(ScanCodeKind.WebLink, ScanCodeKinds.FromText("https://example.com"));
		Assert.AreEqual(ScanCodeKind.WebLink, ScanCodeKinds.FromText("  HTTP://example.com  "));
		Assert.AreEqual(ScanCodeKind.Email, ScanCodeKinds.FromText("mailto:alice@example.com"));
	}

	/// <summary>Takes text without a valid scheme, and unknown schemes, as other text.</summary>
	[TestMethod]
	public void Test_03_FromText_NoScheme_Other()
	{
		Assert.AreEqual(ScanCodeKind.Other, ScanCodeKinds.FromText("SN 4F7-221-90A, Model HX-200"));
		Assert.AreEqual(ScanCodeKind.Other, ScanCodeKinds.FromText("Model: HX-200"));
		Assert.AreEqual(ScanCodeKind.Other, ScanCodeKinds.FromText("1abc:def"));
		Assert.AreEqual(ScanCodeKind.Other, ScanCodeKinds.FromText(":abc"));
		Assert.AreEqual(ScanCodeKind.Other, ScanCodeKinds.FromText("spotify:track:6rqh"));
		Assert.AreEqual(ScanCodeKind.Other, ScanCodeKinds.FromText(string.Empty));
		Assert.AreEqual(ScanCodeKind.Other, ScanCodeKinds.FromText(null));
	}

	/// <summary>Reads the scheme in lower case, and nothing for text without one.</summary>
	[TestMethod]
	public void Test_04_SchemeOf()
	{
		Assert.AreEqual("iotsc", ScanCodeKinds.SchemeOf(" IoTSc:abc "));
		Assert.AreEqual("web+app", ScanCodeKinds.SchemeOf("web+app:x"));
		Assert.IsNull(ScanCodeKinds.SchemeOf("no scheme here"));
		Assert.IsNull(ScanCodeKinds.SchemeOf("a b:c"));
	}

	/// <summary>Needs an approved ID for people, contracts, things, payments, tokens and chat addresses, as the general
	/// scanner always has, and not for signing in to a website.</summary>
	[TestMethod]
	public void Test_05_NeedsApprovedId()
	{
		ScanCodeKind[] NeedId =
		[
			ScanCodeKind.Person,
			ScanCodeKind.Contract,
			ScanCodeKind.Thing,
			ScanCodeKind.Payment,
			ScanCodeKind.Token,
			ScanCodeKind.Chat
		];

		foreach (ScanCodeKind Kind in Enum.GetValues<ScanCodeKind>())
			Assert.AreEqual(NeedId.Contains(Kind), ScanCodeKinds.NeedsApprovedId(Kind), Kind.ToString());
	}

	/// <summary>Takes every code with one of the app's schemes as the app's own, so its text is never shown.</summary>
	[TestMethod]
	public void Test_06_IsAppCode()
	{
		ScanCodeKind[] NotTheApps = [ScanCodeKind.Other, ScanCodeKind.WebLink, ScanCodeKind.Email];

		foreach (ScanCodeKind Kind in Enum.GetValues<ScanCodeKind>())
			Assert.AreEqual(!NotTheApps.Contains(Kind), ScanCodeKinds.IsAppCode(Kind), Kind.ToString());

		Assert.IsFalse(ScanCodeKinds.IsAppLink(ScanCodeKind.Encrypted));
		Assert.IsTrue(ScanCodeKinds.IsAppLink(ScanCodeKind.Contract));
	}
}
