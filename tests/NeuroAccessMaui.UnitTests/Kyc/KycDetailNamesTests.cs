using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the app's own names for the details and photos of an application, which name open details on Home as on the status page.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycDetailNamesTests
{
	private static readonly string[] knownMappings =
	[
		"FIRST", "MIDDLE", "LAST", "BDATE", "AGEABOVE", "PNR", "NATIONALITY", "GENDER", "PHONE", "EMAIL", "ADDR", "ADDR2", "ZIP",
		"AREA", "CITY", "REGION", "COUNTRY", "ProfilePhoto", "Passport", "IdCardFront", "IdCardBack"
	];

	/// <summary>Names details by their mapping and photos by their file name without extension, without regard to case.</summary>
	[TestMethod]
	public void Test_01_KeyOf_DetailsAndPhotos()
	{
		Assert.AreEqual("Address", KycDetailNames.KeyOf("ADDR"));
		Assert.AreEqual("Address", KycDetailNames.KeyOf(" addr "));
		Assert.AreEqual("BirthDate", KycDetailNames.KeyOf("BDATE"));
		Assert.AreEqual("Attachment_ProfilePhoto", KycDetailNames.KeyOf("ProfilePhoto"));
		Assert.AreEqual("Attachment_IdCardBack", KycDetailNames.KeyOf("IDCARDBACK"));
	}

	/// <summary>Knows no name for other details, which are then shown by the form's label or their mapping.</summary>
	[TestMethod]
	public void Test_02_KeyOf_UnknownIsNull()
	{
		Assert.IsNull(KycDetailNames.KeyOf("ORGNAME"));
		Assert.IsNull(KycDetailNames.KeyOf(" "));
		Assert.IsNull(KycDetailNames.KeyOf(null));
	}

	/// <summary>Every known mapping resolves to an application resource.</summary>
	[TestMethod]
	public void Test_03_KnownMappings_ResolveToResources()
	{
		AppTranslations English = new("en");
		foreach (string Mapping in knownMappings)
		{
			string? Key = KycDetailNames.KeyOf(Mapping);
			Assert.IsNotNull(Key, Mapping);
			Assert.IsNotEmpty(English[Key]);
		}
	}
}
