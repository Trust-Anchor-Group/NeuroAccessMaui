using System.Globalization;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace;

namespace NeuroAccessMaui.UnitTests.Settings;

/// <summary>Checks what Free up space removes and keeps, when it shows and deletes the unfinished ID application, and how it writes sizes.</summary>
[TestClass, TestCategory("Unit")]
public sealed class FreeSpaceRulesTests
{
	private const string brandingParentId = "pubsub.example.com";
	private const string domain = "example.com";
	private const string identityId = "2f9c1e@legal.example.com";
	private const string applicationId = "7a41d0@legal.example.com";
	private const long megabyte = 1024 * 1024;

	/// <summary>Takes a file saved without a parent id for a picture or an attachment.</summary>
	[TestMethod]
	public void Test_01_KindOf_NoParent_ImagesAndFiles()
	{
		Assert.AreEqual(SavedDataKind.ImagesAndFiles, KindOf(null));
		Assert.AreEqual(SavedDataKind.ImagesAndFiles, KindOf(string.Empty));
		Assert.AreEqual(SavedDataKind.ImagesAndFiles, KindOf("  "));
	}

	/// <summary>Takes pictures of other people's IDs, and images saved by their address, for pictures and attachments.</summary>
	[TestMethod]
	public void Test_02_KindOf_OtherIdsAndImages_ImagesAndFiles()
	{
		Assert.AreEqual(SavedDataKind.ImagesAndFiles, KindOf("9b07aa@legal.example.com"));
		Assert.AreEqual(SavedDataKind.ImagesAndFiles, KindOf("https://example.com/banner.png"));
	}

	/// <summary>Takes files saved under the provider's publish-subscribe address for branding, whatever the case.</summary>
	[TestMethod]
	public void Test_03_KindOf_BrandingParent_Branding()
	{
		Assert.AreEqual(SavedDataKind.Branding, KindOf(brandingParentId));
		Assert.AreEqual(SavedDataKind.Branding, KindOf("PubSub.Example.com"));
	}

	/// <summary>Takes the note that a provider has no branding, saved under its domain, for branding.</summary>
	[TestMethod]
	public void Test_04_KindOf_DomainNote_Branding()
	{
		Assert.AreEqual(SavedDataKind.Branding, KindOf(domain));
	}

	/// <summary>Takes files saved under the ID forms prefix for ID forms, also for another provider and in another case.</summary>
	[TestMethod]
	public void Test_05_KindOf_FormsPrefix_IdForms()
	{
		Assert.AreEqual(SavedDataKind.IdForms, KindOf(FreeSpaceRules.IdFormsParentPrefix + domain));
		Assert.AreEqual(SavedDataKind.IdForms, KindOf("kycprocess:other.example"));
	}

	/// <summary>Treats everything as pictures and attachments when the provider and the user's IDs are not known.</summary>
	[TestMethod]
	public void Test_06_KindOf_NothingKnown_ImagesAndFiles()
	{
		Assert.AreEqual(SavedDataKind.ImagesAndFiles, FreeSpaceRules.KindOf(brandingParentId, null, null, null, null));
		Assert.AreEqual(SavedDataKind.ImagesAndFiles, FreeSpaceRules.KindOf(domain, " ", string.Empty, null, " "));
	}

	/// <summary>Takes the pictures of the user's own ID and of the ID application in use for the user's own ID pictures.</summary>
	[TestMethod]
	public void Test_06a_KindOf_OwnIds_OwnIdPictures()
	{
		Assert.AreEqual(SavedDataKind.OwnIdPictures, KindOf(identityId));
		Assert.AreEqual(SavedDataKind.OwnIdPictures, KindOf(applicationId));
		Assert.AreEqual(SavedDataKind.OwnIdPictures, KindOf("2F9C1E@Legal.Example.com"));
	}

	/// <summary>Removes only pictures and attachments, and keeps the user's ID pictures, branding, ID forms and ID applications.</summary>
	[TestMethod]
	public void Test_07_Removes_OnlyImagesAndFiles()
	{
		Assert.IsTrue(FreeSpaceRules.Removes(SavedDataKind.ImagesAndFiles));
		Assert.IsFalse(FreeSpaceRules.Removes(SavedDataKind.OwnIdPictures));
		Assert.IsFalse(FreeSpaceRules.Removes(SavedDataKind.Branding));
		Assert.IsFalse(FreeSpaceRules.Removes(SavedDataKind.IdForms));
		Assert.IsFalse(FreeSpaceRules.Removes(SavedDataKind.IdApplication));
	}

	/// <summary>Shows the latest application only while it is saved on the phone and not sent.</summary>
	[TestMethod]
	public void Test_08_ShowsApplication_OnlyUnsent()
	{
		Assert.IsTrue(FreeSpaceRules.ShowsApplication(IdCardApplicationStage.Draft));

		foreach (IdCardApplicationStage Stage in Enum.GetValues<IdCardApplicationStage>())
		{
			if (Stage != IdCardApplicationStage.Draft)
				Assert.IsFalse(FreeSpaceRules.ShowsApplication(Stage), Stage.ToString());
		}
	}

	/// <summary>Deletes the application only while it is still unsent and is the one the page showed.</summary>
	[TestMethod]
	public void Test_08a_MayDeleteApplication_SameUnsentOnly()
	{
		Assert.IsTrue(FreeSpaceRules.MayDeleteApplication(IdCardApplicationStage.Draft, "a1", "a1"));

		Assert.IsFalse(FreeSpaceRules.MayDeleteApplication(IdCardApplicationStage.Checking, "a1", "a1"), "Sent since it was shown");
		Assert.IsFalse(FreeSpaceRules.MayDeleteApplication(IdCardApplicationStage.None, null, "a1"), "Gone since it was shown");
		Assert.IsFalse(FreeSpaceRules.MayDeleteApplication(IdCardApplicationStage.Draft, "b2", "a1"), "Another draft now");
		Assert.IsFalse(FreeSpaceRules.MayDeleteApplication(IdCardApplicationStage.Draft, "A1", "a1"), "Ids are compared exactly");
		Assert.IsFalse(FreeSpaceRules.MayDeleteApplication(IdCardApplicationStage.Draft, null, null), "Never stored");
	}

	/// <summary>Writes how far an application got in whole percent, within 0 and 100, and an unknown progress as 0.</summary>
	[TestMethod]
	public void Test_09_PercentOf_RoundsAndClamps()
	{
		Assert.AreEqual(42, FreeSpaceRules.PercentOf(0.42));
		Assert.AreEqual(1, FreeSpaceRules.PercentOf(0.005));
		Assert.AreEqual(0, FreeSpaceRules.PercentOf(-0.5));
		Assert.AreEqual(100, FreeSpaceRules.PercentOf(1.7));
		Assert.AreEqual(0, FreeSpaceRules.PercentOf(double.NaN));
	}

	/// <summary>Writes nothing as 0 KB, and a few bytes as 1 KB, so something saved never reads as nothing.</summary>
	[TestMethod]
	public void Test_10_SizeOf_SmallSizes_Kilobytes()
	{
		AssertSize("0", SizeUnit.Kilobytes, 0);
		AssertSize("1", SizeUnit.Kilobytes, 12);
		AssertSize("2", SizeUnit.Kilobytes, 1025);
		AssertSize("1023", SizeUnit.Kilobytes, 1023 * 1024);
	}

	/// <summary>Writes a size that rounds up to 1024 in the next unit, so it reads 1 MB or 1 GB, never 1024 KB or 1024 MB.</summary>
	[TestMethod]
	public void Test_10a_SizeOf_RoundsUpToNextUnit()
	{
		AssertSize("1", SizeUnit.Megabytes, megabyte - 1);
		AssertSize("1", SizeUnit.Gigabytes, 1024 * megabyte - 1);
	}

	/// <summary>Writes megabytes with one decimal below ten, and whole megabytes above.</summary>
	[TestMethod]
	public void Test_11_SizeOf_Megabytes()
	{
		AssertSize("1", SizeUnit.Megabytes, megabyte);
		AssertSize("8.4", SizeUnit.Megabytes, (long)(8.4 * megabyte));
		AssertSize("84", SizeUnit.Megabytes, (long)(84.4 * megabyte));
	}

	/// <summary>Writes gigabytes with one decimal, and uses the culture's decimal separator.</summary>
	[TestMethod]
	public void Test_12_SizeOf_GigabytesAndCulture()
	{
		AssertSize("1.5", SizeUnit.Gigabytes, 1536 * megabyte);

		SizeAmount Swedish = FreeSpaceRules.SizeOf((long)(8.4 * megabyte), CultureInfo.GetCultureInfo("sv-SE"));
		Assert.AreEqual("8,4", Swedish.Number);
		Assert.AreEqual(SizeUnit.Megabytes, Swedish.Unit);
	}

	/// <summary>Gets the kind of a saved file with the test provider and the test IDs.</summary>
	private static SavedDataKind KindOf(string? ParentId)
	{
		return FreeSpaceRules.KindOf(ParentId, brandingParentId, domain, identityId, applicationId);
	}

	/// <summary>Checks how a size is written, without the culture's own digits.</summary>
	private static void AssertSize(string Number, SizeUnit Unit, long Bytes)
	{
		SizeAmount Amount = FreeSpaceRules.SizeOf(Bytes, CultureInfo.InvariantCulture);

		Assert.AreEqual(Number, Amount.Number, Bytes.ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual(Unit, Amount.Unit, Bytes.ToString(CultureInfo.InvariantCulture));
	}
}
