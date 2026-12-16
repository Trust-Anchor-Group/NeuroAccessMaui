using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks which file of an ID a contract takes when its signer signs, as the Neuron picks it, what the app calls
/// the files of an ID, and the short type shown for a file.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractIdFileRulesTests
{
	/// <summary>Takes a file whose whole name is the property.</summary>
	[TestMethod]
	public void Test_01_Find_ExactName()
	{
		Assert.AreEqual(1, ContractIdFileRules.Find(Files(("Passport.jpg", "image/jpeg"), ("ProfilePhoto", "image/png")),
			"ProfilePhoto", "image/png"));
	}

	/// <summary>Takes a file whose name without its extension is the property.</summary>
	[TestMethod]
	public void Test_02_Find_NameWithoutExtension()
	{
		Assert.AreEqual(0, ContractIdFileRules.Find(Files(("ProfilePhoto.jpg", "image/jpeg")), "ProfilePhoto", "image/jpeg"));
	}

	/// <summary>Compares names and content types without regard to case.</summary>
	[TestMethod]
	public void Test_03_Find_IgnoresCase()
	{
		Assert.AreEqual(0, ContractIdFileRules.Find(Files(("PROFILEPHOTO.JPG", "IMAGE/JPEG")), "profilephoto", "image/jpeg"));
		Assert.AreEqual(0, ContractIdFileRules.Find(Files(("profilephoto.jpg", "image/jpeg")), "ProfilePhoto", "Image/*"));
	}

	/// <summary>Lets the first file with the name decide: a wrong type gives no file, though a later file would match.</summary>
	[TestMethod]
	public void Test_04_Find_FirstNameMatchDecides()
	{
		Assert.AreEqual(-1, ContractIdFileRules.Find(
			Files(("ProfilePhoto.pdf", "application/pdf"), ("ProfilePhoto.jpg", "image/jpeg")), "ProfilePhoto", "image/*"));
	}

	/// <summary>Matches a pattern with a star against the whole content type.</summary>
	[TestMethod]
	public void Test_05_Matches_Wildcard()
	{
		Assert.IsTrue(ContractIdFileRules.Matches("image/jpeg", "image/*"));
		Assert.IsTrue(ContractIdFileRules.Matches("image/svg+xml", "image/*"));
		Assert.IsTrue(ContractIdFileRules.Matches("application/pdf", "*"));
		Assert.IsTrue(ContractIdFileRules.Matches("application/vnd.ms-excel", "application/*excel"));
		Assert.IsFalse(ContractIdFileRules.Matches("application/pdf", "image/*"));
		Assert.IsFalse(ContractIdFileRules.Matches("text/image/plain", "image/*"));
		Assert.IsFalse(ContractIdFileRules.Matches("image/gif", "image/*g"));
		Assert.IsTrue(ContractIdFileRules.Matches("image/png", "image/*g"));
	}

	/// <summary>Matches a pattern without a star only against the same content type.</summary>
	[TestMethod]
	public void Test_06_Matches_ExactType()
	{
		Assert.IsTrue(ContractIdFileRules.Matches("application/pdf", "application/pdf"));
		Assert.IsFalse(ContractIdFileRules.Matches("application/pdfx", "application/pdf"));
		Assert.IsFalse(ContractIdFileRules.Matches("image/jpeg", "image/png"));
		Assert.IsFalse(ContractIdFileRules.Matches(null, "image/png"));
		Assert.IsTrue(ContractIdFileRules.Matches("image/png", string.Empty));
	}

	/// <summary>Takes no file when no name matches, and when the property is empty.</summary>
	[TestMethod]
	public void Test_07_Find_NoMatchOrNoProperty()
	{
		IReadOnlyList<(string?, string?)> Some = Files(("Passport.jpg", "image/jpeg"), ("IdCardFront.png", "image/png"));

		Assert.AreEqual(-1, ContractIdFileRules.Find(Some, "ProfilePhoto", "image/*"));
		Assert.AreEqual(-1, ContractIdFileRules.Find(Some, string.Empty, "image/*"));
		Assert.AreEqual(-1, ContractIdFileRules.Find(Some, null, "image/*"));
		Assert.AreEqual(-1, ContractIdFileRules.Find(Files(), "ProfilePhoto", "image/*"));
	}

	/// <summary>Takes only the last extension off a name with several dots.</summary>
	[TestMethod]
	public void Test_08_Find_SeveralDots_LastExtensionOnly()
	{
		IReadOnlyList<(string?, string?)> Some = Files(("Photo.back.jpg", "image/jpeg"));

		Assert.AreEqual(0, ContractIdFileRules.Find(Some, "Photo.back", "image/*"));
		Assert.AreEqual(-1, ContractIdFileRules.Find(Some, "Photo", "image/*"));
	}

	/// <summary>Keeps the name of a file that starts with its only dot, as the Neuron does.</summary>
	[TestMethod]
	public void Test_09_Find_Dotfile_NotStripped()
	{
		IReadOnlyList<(string?, string?)> Some = Files((".jpg", "image/jpeg"));

		Assert.AreEqual(-1, ContractIdFileRules.Find(Some, string.Empty, "image/*"));
		Assert.AreEqual(0, ContractIdFileRules.Find(Some, ".jpg", "image/*"));
		Assert.AreEqual(-1, ContractIdFileRules.Find(Some, "jpg", "image/*"));
	}

	/// <summary>Names the files of an ID the app knows, with or without an extension, whatever their case.</summary>
	[TestMethod]
	public void Test_10_LabelKey_KnownFiles()
	{
		Assert.AreEqual("Attachment_ProfilePhoto", ContractIdFileRules.LabelKey("ProfilePhoto"));
		Assert.AreEqual("Attachment_ProfilePhoto", ContractIdFileRules.LabelKey("profilephoto.JPG"));
		Assert.AreEqual("Attachment_Passport", ContractIdFileRules.LabelKey("Passport.png"));
		Assert.AreEqual("Attachment_IdCardFront", ContractIdFileRules.LabelKey("IdCardFront"));
		Assert.AreEqual("Attachment_IdCardBack", ContractIdFileRules.LabelKey("IdCardBack.jpg"));
		Assert.AreEqual("Attachment_DriverLicenseFront", ContractIdFileRules.LabelKey("DriverLicenseFront"));
		Assert.AreEqual("Attachment_DriverLicenseBack", ContractIdFileRules.LabelKey("DriverLicenseBack.jpeg"));
		Assert.AreEqual("Attachment_ArticleOfAssociation", ContractIdFileRules.LabelKey("ORGAOA.pdf"));
	}

	/// <summary>Has no name of its own for other files, or for none.</summary>
	[TestMethod]
	public void Test_11_LabelKey_Unknown_Null()
	{
		Assert.IsNull(ContractIdFileRules.LabelKey("Diploma.pdf"));
		Assert.IsNull(ContractIdFileRules.LabelKey(string.Empty));
		Assert.IsNull(ContractIdFileRules.LabelKey(null));
	}

	/// <summary>Shows a file's extension as its type, or else its content type's subtype, and nothing long or odd.</summary>
	[TestMethod]
	public void Test_12_TypeText_ExtensionThenSubtype()
	{
		Assert.AreEqual("PDF", ContractIdFileRules.TypeText("application/pdf", "Rules.pdf"));
		Assert.AreEqual("JPG", ContractIdFileRules.TypeText("image/jpeg", "a.b.jpg"));
		Assert.AreEqual("PDF", ContractIdFileRules.TypeText("application/pdf", "Rules"));
		Assert.AreEqual("PDF", ContractIdFileRules.TypeText("application/pdf; charset=binary", null));
		Assert.AreEqual("SVG", ContractIdFileRules.TypeText("image/svg+xml", string.Empty));
		Assert.AreEqual("ZIP", ContractIdFileRules.TypeText("application/x-zip", ".hidden"));
		Assert.AreEqual(string.Empty, ContractIdFileRules.TypeText("application/vnd.openxmlformats-officedocument.wordprocessingml.document", "Letter"));
		Assert.AreEqual(string.Empty, ContractIdFileRules.TypeText(null, null));
	}

	/// <summary>Treats only image content types as images.</summary>
	[TestMethod]
	public void Test_13_IsImageType()
	{
		Assert.IsTrue(ContractIdFileRules.IsImageType("image/jpeg"));
		Assert.IsTrue(ContractIdFileRules.IsImageType("Image/PNG"));
		Assert.IsFalse(ContractIdFileRules.IsImageType("application/pdf"));
		Assert.IsFalse(ContractIdFileRules.IsImageType(null));
	}

	private static IReadOnlyList<(string?, string?)> Files(params (string?, string?)[] Items)
	{
		return Items;
	}
}
