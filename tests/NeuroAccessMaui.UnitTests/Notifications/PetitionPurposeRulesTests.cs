using NeuroAccessMaui.UI.Pages.Petitions.PetitionIdentity;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>
/// Checks which reason the ID request page shows: one the person who asks gave, and never the reason an app fills in by
/// itself, such as "Scanned QR Code", in any language.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class PetitionPurposeRulesTests
{
	private static readonly string?[] filledIn = ["Scanned QR Code", "Skannad QR-kod", "Отсканированный QR-код", null, " "];

	/// <summary>A reason someone gave shows, without the spaces around it.</summary>
	[TestMethod]
	public void Test_01_ShownPurpose_GivenReason_Shows()
	{
		Assert.AreEqual("Rent of the flat", PetitionPurposeRules.ShownPurpose("  Rent of the flat ", filledIn));
	}

	/// <summary>A reason an app fills in shows nothing, in English and in another language, whatever its case and spaces.</summary>
	[TestMethod]
	public void Test_02_ShownPurpose_FilledInReason_ShowsNothing()
	{
		Assert.IsNull(PetitionPurposeRules.ShownPurpose("Scanned QR Code", filledIn));
		Assert.IsNull(PetitionPurposeRules.ShownPurpose(" skannad qr-kod ", filledIn));
		Assert.IsNull(PetitionPurposeRules.ShownPurpose("Отсканированный QR-код", filledIn));
	}

	/// <summary>No reason, or only spaces, shows nothing.</summary>
	[TestMethod]
	public void Test_03_ShownPurpose_Empty_ShowsNothing()
	{
		Assert.IsNull(PetitionPurposeRules.ShownPurpose(null, filledIn));
		Assert.IsNull(PetitionPurposeRules.ShownPurpose("   ", filledIn));
	}

	/// <summary>A reason that only starts like a filled-in one is someone's own, and shows.</summary>
	[TestMethod]
	public void Test_04_ShownPurpose_LongerThanFilledIn_Shows()
	{
		Assert.AreEqual("Scanned QR Code at the door", PetitionPurposeRules.ShownPurpose("Scanned QR Code at the door", filledIn));
	}

	/// <summary>Empty filled-in texts never hide a reason.</summary>
	[TestMethod]
	public void Test_05_ShownPurpose_NoFilledInTexts_ShowsReason()
	{
		Assert.AreEqual("Payment", PetitionPurposeRules.ShownPurpose("Payment", [null, ""]));
	}
}
