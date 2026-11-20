using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that the application waiting for review is only replaced when the replacement carries what was sent, minus
/// only the details left out, so nothing is withdrawn for a weaker application or for none.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycReplaceRulesTests
{
	/// <summary>Replaces a direct application, which carries no chip check.</summary>
	[TestMethod]
	public void Test_01_DirectApplication_Replaces()
	{
		Assert.AreEqual(KycReplaceCheck.Replace, KycReplaceRules.Check(Facts(IsPreview: false)));
	}

	/// <summary>Replaces a preview without a chip check, on a phone that can't read chips, keeping the scanned document.</summary>
	[TestMethod]
	public void Test_02_PreviewWithoutChip_Replaces()
	{
		Assert.AreEqual(KycReplaceCheck.Replace, KycReplaceRules.Check(Facts(HasScannedDocument: true, PhoneReadsChips: false)));
		Assert.AreEqual(KycReplaceCheck.Replace, KycReplaceRules.Check(Facts(ChipEnabled: false, HasChipCheck: true)));
	}

	/// <summary>Never replaces a preview that carries a chip check: the check belongs to that application, and the replacement
	/// would go without it. This is the default form on a phone that reads chips.</summary>
	[TestMethod]
	public void Test_03_PreviewWithChipCheck_NeedsOwnChipCheck()
	{
		Assert.AreEqual(KycReplaceCheck.NeedsOwnChipCheck, KycReplaceRules.Check(Facts(HasChipCheck: true, HasScannedDocument: true)));
	}

	/// <summary>Never replaces when the provider requires the chip, since the replacement would need a chip check of its own and
	/// would end up withdrawn with nothing sent.</summary>
	[TestMethod]
	public void Test_04_ChipRequired_NeedsOwnChipCheck()
	{
		Assert.AreEqual(KycReplaceCheck.NeedsOwnChipCheck, KycReplaceRules.Check(Facts(ChipRequired: true)));
	}

	/// <summary>Never replaces when sending the replacement would first send the user to read the chip, after the withdrawal.</summary>
	[TestMethod]
	public void Test_05_ScannedDocumentOnChipPhone_NeedsOwnChipCheck()
	{
		Assert.AreEqual(KycReplaceCheck.NeedsOwnChipCheck, KycReplaceRules.Check(Facts(HasScannedDocument: true, PhoneReadsChips: true)));
	}

	/// <summary>Offers nothing while the application can't be withdrawn, or when no detail is left out.</summary>
	[TestMethod]
	public void Test_06_NotNowOrNothingToLeaveOut()
	{
		Assert.AreEqual(KycReplaceCheck.NotNow, KycReplaceRules.Check(Facts(MayWithdraw: false)));
		Assert.AreEqual(KycReplaceCheck.NothingToLeaveOut, KycReplaceRules.Check(Facts(HasDetailsToLeaveOut: false)));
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
