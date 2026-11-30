using System.Globalization;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks the rules for files that fill a contract's file parameters: if a chosen file fits, which of the
/// contract's files fills a parameter, which required files are missing, who can add files, and how files open and read.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractFileRulesTests
{
	/// <summary>Takes a file of the right type within the sizes, as the CT scan procedure request asks for its XML files.</summary>
	[TestMethod]
	public void Test_01_Check_XmlWithinSizes_Fits()
	{
		ContractFileLimits Limits = new("text/xml", 1024, 131072, null, null, null, null, 20 * 1024 * 1024);

		Assert.AreEqual(ContractFileFit.Fits, ContractFileRules.Check("text/xml", 16972, null, null, Limits));
		Assert.AreEqual(ContractFileFit.Fits, ContractFileRules.Check("TEXT/XML", 1024, null, null, Limits));
		Assert.AreEqual(ContractFileFit.Fits, ContractFileRules.Check("text/xml", 131072, null, null, Limits));
	}

	/// <summary>Says the type is wrong before anything else, for a file of another type.</summary>
	[TestMethod]
	public void Test_02_Check_OtherType_WrongType()
	{
		ContractFileLimits Limits = new("text/xml", 1024, 131072, null, null, null, null, null);

		Assert.AreEqual(ContractFileFit.WrongType, ContractFileRules.Check("application/pdf", 240000, null, null, Limits));
		Assert.AreEqual(ContractFileFit.WrongType, ContractFileRules.Check(null, 2000, null, null, Limits));
	}

	/// <summary>Takes any type that matches a pattern with a star, and any type at all when the parameter names none.</summary>
	[TestMethod]
	public void Test_03_Check_Wildcard_OrNoType_Matches()
	{
		ContractFileLimits Images = new("image/*", null, null, null, null, null, null, null);
		ContractFileLimits Anything = new(null, null, null, null, null, null, null, null);

		Assert.AreEqual(ContractFileFit.Fits, ContractFileRules.Check("image/png", 500, null, null, Images));
		Assert.AreEqual(ContractFileFit.WrongType, ContractFileRules.Check("text/plain", 500, null, null, Images));
		Assert.AreEqual(ContractFileFit.Fits, ContractFileRules.Check("application/zip", 500, null, null, Anything));
	}

	/// <summary>Says a file is too large or too small for the parameter, and empty when it has no content.</summary>
	[TestMethod]
	public void Test_04_Check_Sizes()
	{
		ContractFileLimits Limits = new("text/xml", 1024, 131072, null, null, null, null, null);

		Assert.AreEqual(ContractFileFit.TooLarge, ContractFileRules.Check("text/xml", 212000, null, null, Limits));
		Assert.AreEqual(ContractFileFit.TooSmall, ContractFileRules.Check("text/xml", 1023, null, null, Limits));
		Assert.AreEqual(ContractFileFit.Empty, ContractFileRules.Check("text/xml", 0, null, null, Limits));
	}

	/// <summary>Says a file is too large to send when the server takes less than the parameter, before the parameter's own
	/// limit.</summary>
	[TestMethod]
	public void Test_05_Check_LargerThanServerTakes_TooLargeToSend()
	{
		ContractFileLimits Limits = new(null, null, 10_000_000, null, null, null, null, 5_000_000);

		Assert.AreEqual(ContractFileFit.TooLargeToSend, ContractFileRules.Check("application/pdf", 6_000_000, null, null, Limits));
		Assert.AreEqual(ContractFileFit.Fits, ContractFileRules.Check("application/pdf", 4_000_000, null, null, Limits));
	}

	/// <summary>Checks a picture's width and height when the parameter limits them, and says when they can't be read.</summary>
	[TestMethod]
	public void Test_06_Check_PictureSize()
	{
		ContractFileLimits Limits = new("image/*", null, null, 600, 4000, 400, 3000, null);

		Assert.AreEqual(ContractFileFit.Fits, ContractFileRules.Check("image/jpeg", 50000, 1200, 800, Limits));
		Assert.AreEqual(ContractFileFit.TooNarrow, ContractFileRules.Check("image/jpeg", 50000, 599, 800, Limits));
		Assert.AreEqual(ContractFileFit.TooWide, ContractFileRules.Check("image/jpeg", 50000, 4001, 800, Limits));
		Assert.AreEqual(ContractFileFit.TooShort, ContractFileRules.Check("image/jpeg", 50000, 1200, 399, Limits));
		Assert.AreEqual(ContractFileFit.TooTall, ContractFileRules.Check("image/jpeg", 50000, 1200, 3001, Limits));
		Assert.AreEqual(ContractFileFit.PictureUnreadable, ContractFileRules.Check("image/jpeg", 50000, null, null, Limits));
	}

	/// <summary>Reads only one byte more than the largest size taken, the server's or the parameter's, and everything when
	/// nothing limits the size.</summary>
	[TestMethod]
	public void Test_07_ReadLimit_SmallestLimitPlusOne()
	{
		Assert.AreEqual(131073L, new ContractFileLimits(null, null, 131072, null, null, null, null, 20_000_000).ReadLimit);
		Assert.AreEqual(5_000_001L, new ContractFileLimits(null, null, 10_000_000, null, null, null, null, 5_000_000).ReadLimit);
		Assert.AreEqual(5_000_001L, new ContractFileLimits(null, null, null, null, null, null, null, 5_000_000).ReadLimit);
		Assert.IsNull(new ContractFileLimits(null, null, null, null, null, null, null, null).ReadLimit);
	}

	/// <summary>Decodes the name the Neuron keeps a file under, where a space comes back as a plus.</summary>
	[TestMethod]
	public void Test_08_DecodeName_WebAddressEncoding()
	{
		Assert.AreEqual("Referral Note.xml", ContractFileRules.DecodeName("Referral+Note.xml"));
		Assert.AreEqual("Remiss för Anna.xml", ContractFileRules.DecodeName("Remiss+f%c3%b6r+Anna.xml"));
		Assert.AreEqual("a+b.xml", ContractFileRules.DecodeName("a%2bb.xml"));
		Assert.AreEqual("ReferralNote.xml", ContractFileRules.DecodeName("ReferralNote.xml"));
		Assert.AreEqual(string.Empty, ContractFileRules.DecodeName(null));
	}

	/// <summary>Finds the file whose decoded name is the parameter's value, without regard to case.</summary>
	[TestMethod]
	public void Test_09_FindFile_ByDecodedName()
	{
		string?[] Names = ["ServiceRequest.xml", "Referral+Note.xml"];

		Assert.AreEqual(1, ContractFileRules.FindFile(Names, "Referral Note.xml"));
		Assert.AreEqual(0, ContractFileRules.FindFile(Names, "servicerequest.XML"));
		Assert.AreEqual(-1, ContractFileRules.FindFile(Names, "RefarralNote.xml"));
		Assert.AreEqual(-1, ContractFileRules.FindFile(Names, string.Empty));
		Assert.AreEqual(-1, ContractFileRules.FindFile([], "ReferralNote.xml"));
	}

	/// <summary>Counts a required file as missing when it has no value or no file of that name, and never an optional one.</summary>
	[TestMethod]
	public void Test_10_IsRequiredFileMissing()
	{
		string?[] Names = ["ReferralNote.xml"];

		Assert.IsFalse(ContractFileRules.IsRequiredFileMissing(true, "ReferralNote.xml", Names));
		Assert.IsTrue(ContractFileRules.IsRequiredFileMissing(true, "ServiceRequest.xml", Names));
		Assert.IsTrue(ContractFileRules.IsRequiredFileMissing(true, null, Names));
		Assert.IsFalse(ContractFileRules.IsRequiredFileMissing(false, "ServiceRequest.xml", Names));
	}

	/// <summary>Lets only the creator add files, before anyone signs, while the contract is proposed or approved.</summary>
	[TestMethod]
	public void Test_11_CanAddFiles_CreatorBeforeFirstSignature()
	{
		Assert.IsTrue(ContractFileRules.CanAddFiles(true, true, 0));
		Assert.IsFalse(ContractFileRules.CanAddFiles(false, true, 0));
		Assert.IsFalse(ContractFileRules.CanAddFiles(true, true, 1));
		Assert.IsFalse(ContractFileRules.CanAddFiles(true, false, 0));
	}

	/// <summary>Opens XML in the app's viewer, by content type, and other files in another app.</summary>
	[TestMethod]
	public void Test_12_OpensAsXml_ByContentType()
	{
		Assert.IsTrue(ContractFileRules.OpensAsXml("text/xml"));
		Assert.IsTrue(ContractFileRules.OpensAsXml("Application/XML; charset=utf-8"));
		Assert.IsTrue(ContractFileRules.OpensAsXml("application/fhir+xml"));
		Assert.IsFalse(ContractFileRules.OpensAsXml("application/pdf"));
		Assert.IsFalse(ContractFileRules.OpensAsXml(null));
	}

	/// <summary>Writes sizes in bytes, kilobytes and megabytes, with one decimal below ten.</summary>
	[TestMethod]
	public void Test_13_FormatSize_Units()
	{
		CultureInfo Invariant = CultureInfo.InvariantCulture;

		Assert.AreEqual("512 B", ContractFileRules.FormatSize(512, Invariant));
		Assert.AreEqual("1 KB", ContractFileRules.FormatSize(1024, Invariant));
		Assert.AreEqual("6.8 KB", ContractFileRules.FormatSize(6992, Invariant));
		Assert.AreEqual("17 KB", ContractFileRules.FormatSize(16972, Invariant));
		Assert.AreEqual("128 KB", ContractFileRules.FormatSize(131072, Invariant));
		Assert.AreEqual("20 MB", ContractFileRules.FormatSize(20 * 1024 * 1024, Invariant));
		Assert.AreEqual("1,5 MB", ContractFileRules.FormatSize(1572864, CultureInfo.GetCultureInfo("sv-SE")));
	}
}
