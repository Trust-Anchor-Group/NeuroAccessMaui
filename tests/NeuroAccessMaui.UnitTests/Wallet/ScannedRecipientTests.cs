using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>
/// Checks the recipient of a payment after the user scanned someone's ID on the send page and was asked to confirm
/// asking for the identity.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class ScannedRecipientTests
{
	private const string scannedId = "2f6c1d2e-0d3a-4c51-9f6a-3b1e4c2d5a60@legal.example.org";

	/// <summary>Makes the scanned ID the recipient once the user confirmed, and asks for the identity.</summary>
	[TestMethod]
	public void Test_01_Confirmed_ScannedIdBecomesRecipient()
	{
		RecipientChoice Choice = ScannedRecipient.AfterPrompt(new RecipientChoice(null, false, false), scannedId, true);

		Assert.AreEqual(scannedId, Choice.To);
		Assert.IsTrue(Choice.IsId);
		Assert.IsTrue(Choice.AsksForIdentity);
	}

	/// <summary>Leaves the recipient the user had when they cancel the prompt, so sending works as before.</summary>
	[TestMethod]
	public void Test_02_Cancelled_RecipientKept()
	{
		RecipientChoice Current = new("alice@example.org", false, false);
		RecipientChoice Choice = ScannedRecipient.AfterPrompt(Current, scannedId, false);

		Assert.AreEqual("alice@example.org", Choice.To);
		Assert.IsFalse(Choice.IsId);
		Assert.IsFalse(Choice.AsksForIdentity);
	}

	/// <summary>Leaves no recipient when there was none and the user cancels.</summary>
	[TestMethod]
	public void Test_03_CancelledWithoutRecipient_StillNone()
	{
		RecipientChoice Choice = ScannedRecipient.AfterPrompt(new RecipientChoice(null, false, false), scannedId, false);

		Assert.IsNull(Choice.To);
		Assert.IsFalse(Choice.AsksForIdentity);
	}

	/// <summary>Replaces an earlier recipient with the scanned ID once the user confirmed.</summary>
	[TestMethod]
	public void Test_04_Confirmed_EarlierRecipientReplaced()
	{
		RecipientChoice Choice = ScannedRecipient.AfterPrompt(new RecipientChoice("bob@example.org", false, false), scannedId, true);

		Assert.AreEqual(scannedId, Choice.To);
		Assert.IsTrue(Choice.IsId);
	}

	/// <summary>Keeps the recipient when the scan gave no ID, even if the prompt was confirmed.</summary>
	[TestMethod]
	public void Test_05_EmptyId_RecipientKept()
	{
		RecipientChoice Current = new("bob@example.org", false, false);
		RecipientChoice Choice = ScannedRecipient.AfterPrompt(Current, string.Empty, true);

		Assert.AreEqual(Current with { AsksForIdentity = false }, Choice);
	}
}
