using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UnitTests.Scan;

/// <summary>Checks how a scanned text is told apart by its scheme, and which kinds need an approved ID or belong to the app.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ScanCodeKindsTests
{
	/// <summary>Classifies app links, external addresses and ordinary text.</summary>
	/// <param name="Text">The text.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("tagsign:legal.lab.tagroot.io,8f3e", ScanCodeKind.SignIn)]
	[DataRow("iotid:abc@legal.lab.tagroot.io", ScanCodeKind.Person)]
	[DataRow("IOTSC:abc@legal.lab.tagroot.io", ScanCodeKind.Contract)]
	[DataRow("iotdisco:R=registry.lab.tagroot.io", ScanCodeKind.Thing)]
	[DataRow("edaler:id=1;am=10", ScanCodeKind.Payment)]
	[DataRow("nfeat:abc@edaler.lab.tagroot.io", ScanCodeKind.Token)]
	[DataRow("xmpp:alice@lab.tagroot.io", ScanCodeKind.Chat)]
	[DataRow("obinfo:id.tagroot.io:a:b:c", ScanCodeKind.Invitation)]
	[DataRow("neuroaccess:payment", ScanCodeKind.AppReturn)]
	[DataRow("aes256:a:b", ScanCodeKind.Encrypted)]
	[DataRow("https://example.com", ScanCodeKind.WebLink)]
	[DataRow("  HTTP://example.com  ", ScanCodeKind.WebLink)]
	[DataRow("mailto:alice@example.com", ScanCodeKind.Email)]
	[DataRow("SN 4F7-221-90A, Model HX-200", ScanCodeKind.Other)]
	[DataRow("Model: HX-200", ScanCodeKind.Other)]
	[DataRow("1abc:def", ScanCodeKind.Other)]
	[DataRow(":abc", ScanCodeKind.Other)]
	[DataRow("spotify:track:6rqh", ScanCodeKind.Other)]
	[DataRow("", ScanCodeKind.Other)]
	[DataRow(null, ScanCodeKind.Other)]
	public void Test_01_FromText(string? Text, ScanCodeKind Expected)
	{
		Assert.AreEqual(Expected, ScanCodeKinds.FromText(Text));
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
