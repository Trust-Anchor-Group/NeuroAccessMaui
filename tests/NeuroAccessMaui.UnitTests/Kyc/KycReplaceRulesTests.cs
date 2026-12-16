using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that the application waiting for review is only replaced when the replacement carries what was sent, minus
/// only the details left out, that each refusal has its own cause, and that a failure after the withdrawal is always told.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycReplaceRulesTests
{
	/// <summary>Replaces a direct application without a chip check.</summary>
	[TestMethod]
	public void Test_01_DirectApplication_Replaces()
	{
		Assert.AreEqual(KycReplaceCheck.Replace, KycReplaceRules.Check(Facts(IsPreview: false)));
	}

	/// <summary>Replaces a preview without a chip check, on a phone that can't read chips, keeping the scanned document.</summary>
	[TestMethod]
	public void Test_02_PreviewWithoutChipCheck_Replaces()
	{
		Assert.AreEqual(KycReplaceCheck.Replace, KycReplaceRules.Check(Facts(HasScannedDocument: true, PhoneReadsChips: false)));
		Assert.AreEqual(KycReplaceCheck.Replace, KycReplaceRules.Check(Facts(ChipEnabled: false, HasScannedDocument: true, PhoneReadsChips: true)));
	}

	/// <summary>Never carries a chip check into a replacement, whatever the mode or the form's chip setting: the check belongs
	/// to the application it was made for.</summary>
	[TestMethod]
	public void Test_03_AnyChipCheck_CarriesChipCheck()
	{
		Assert.AreEqual(KycReplaceCheck.CarriesChipCheck, KycReplaceRules.Check(Facts(HasChipCheck: true, HasScannedDocument: true)));
		Assert.AreEqual(KycReplaceCheck.CarriesChipCheck, KycReplaceRules.Check(Facts(IsPreview: false, HasChipCheck: true)));
		Assert.AreEqual(KycReplaceCheck.CarriesChipCheck, KycReplaceRules.Check(Facts(ChipEnabled: false, HasChipCheck: true)));
	}

	/// <summary>Never replaces when the provider requires the chip, in either mode, since the replacement would be held back
	/// without a chip check of its own and end up withdrawn with nothing sent.</summary>
	[TestMethod]
	public void Test_04_ChipRequired_HasItsOwnCause()
	{
		Assert.AreEqual(KycReplaceCheck.ChipRequired, KycReplaceRules.Check(Facts(ChipRequired: true)));
		Assert.AreEqual(KycReplaceCheck.ChipRequired, KycReplaceRules.Check(Facts(IsPreview: false, ChipRequired: true)));
	}

	/// <summary>Never replaces when sending the replacement would first send the user to read the chip, after the withdrawal.</summary>
	[TestMethod]
	public void Test_05_ScannedDocumentOnChipPhone_HasItsOwnCause()
	{
		Assert.AreEqual(KycReplaceCheck.ChipReadFirst, KycReplaceRules.Check(Facts(HasScannedDocument: true, PhoneReadsChips: true)));
	}

	/// <summary>Offers nothing while the application can't be withdrawn, or when no detail is left out.</summary>
	[TestMethod]
	public void Test_06_NotNowOrNothingToLeaveOut()
	{
		Assert.AreEqual(KycReplaceCheck.NotNow, KycReplaceRules.Check(Facts(MayWithdraw: false, HasChipCheck: true)));
		Assert.AreEqual(KycReplaceCheck.NothingToLeaveOut, KycReplaceRules.Check(Facts(HasDetailsToLeaveOut: false, HasChipCheck: true)));
	}

	/// <summary>Stops Replace for any other application that waits for review, and never stops a plain send for it.</summary>
	[TestMethod]
	public void Test_07_OtherApplication_StopsOnlyReplace()
	{
		Assert.IsTrue(KycReplaceRules.OtherApplicationStops(true, KycSendCheckKind.Adopt));
		Assert.IsTrue(KycReplaceRules.OtherApplicationStops(true, KycSendCheckKind.ShowTracked));
		Assert.IsFalse(KycReplaceRules.OtherApplicationStops(true, KycSendCheckKind.Send));
		Assert.IsFalse(KycReplaceRules.OtherApplicationStops(false, KycSendCheckKind.Adopt));
	}

	/// <summary>Tells the user the new application was not sent whenever the withdrawal happened and the send did not, and
	/// says nothing more when nothing was withdrawn or the new application was sent.</summary>
	[TestMethod]
	public void Test_08_ReportsNotSent_AfterTheWithdrawal()
	{
		Assert.IsTrue(KycReplaceRules.ReportsNotSent(KycWithdrawOutcome.Withdrawn, false));
		Assert.IsFalse(KycReplaceRules.ReportsNotSent(KycWithdrawOutcome.Withdrawn, true));
		Assert.IsFalse(KycReplaceRules.ReportsNotSent(KycWithdrawOutcome.Changed, false));
		Assert.IsFalse(KycReplaceRules.ReportsNotSent(KycWithdrawOutcome.Cancelled, false));
		Assert.IsFalse(KycReplaceRules.ReportsNotSent(KycWithdrawOutcome.Failed, false));
	}

	/// <summary>Takes an application as sent with the chip read on any one sign: the readout kept for it, how it was recorded
	/// as sent, or the readout's file among the sent files, in any case; and only then.</summary>
	[TestMethod]
	public void Test_09_CarriesChipCheck_AnyOneSign()
	{
		Assert.IsTrue(KycReplaceRules.CarriesChipCheck("<Readout/>", false, null, "NFC.xml"));
		Assert.IsTrue(KycReplaceRules.CarriesChipCheck(null, true, null, "NFC.xml"));
		Assert.IsTrue(KycReplaceRules.CarriesChipCheck(null, false, ["ProfilePhoto.jpg", " nfc.XML "], "NFC.xml"));
		Assert.IsTrue(KycReplaceRules.CarriesChipCheck(" ", false, ["Chip.xml"], "Chip.xml"));

		Assert.IsFalse(KycReplaceRules.CarriesChipCheck(null, false, null, "NFC.xml"));
		Assert.IsFalse(KycReplaceRules.CarriesChipCheck(" ", false, ["ProfilePhoto.jpg", null, "Passport.jpg"], "NFC.xml"));
	}

	private static KycReplaceFacts Facts(bool MayWithdraw = true, bool HasDetailsToLeaveOut = true, bool IsPreview = true,
		bool ChipEnabled = true, bool ChipRequired = false, bool PhoneReadsChips = false, bool HasChipCheck = false,
		bool HasScannedDocument = false)
	{
		return new KycReplaceFacts
		{
			MayWithdraw = MayWithdraw,
			HasDetailsToLeaveOut = HasDetailsToLeaveOut,
			IsPreview = IsPreview,
			ChipEnabled = ChipEnabled,
			ChipRequired = ChipRequired,
			PhoneReadsChips = PhoneReadsChips,
			HasChipCheck = HasChipCheck,
			HasScannedDocument = HasScannedDocument
		};
	}
}
