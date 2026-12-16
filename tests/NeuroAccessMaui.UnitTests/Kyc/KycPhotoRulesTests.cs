using NeuroAccessMaui.Camera;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Kyc.Photography;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the rules for identity application photos: JPEG files only, within the server's upload limit, identity
/// photos only from the app's camera, and the still photo size the app's camera picks.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycPhotoRulesTests
{
	private const long serverLimit = 20L * 1024 * 1024;

	/// <summary>Knows a JPEG file by its first bytes, whatever metadata segment follows the start-of-image marker.</summary>
	[TestMethod]
	public void Test_01_IsJpeg_JpegFiles()
	{
		Assert.IsTrue(KycPhotoRules.IsJpeg(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 }));
		Assert.IsTrue(KycPhotoRules.IsJpeg(new byte[] { 0xFF, 0xD8, 0xFF, 0xE1, 0x2A, 0x00 }));
	}

	/// <summary>Does not take PNG, HEIC or empty data for a JPEG file, so they are converted before they are sent.</summary>
	[TestMethod]
	public void Test_02_IsJpeg_OtherFormats()
	{
		Assert.IsFalse(KycPhotoRules.IsJpeg(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));
		Assert.IsFalse(KycPhotoRules.IsJpeg(new byte[] { 0x00, 0x00, 0x00, 0x18, 0x66, 0x74, 0x79, 0x70, 0x68, 0x65, 0x69, 0x63 }));
		Assert.IsFalse(KycPhotoRules.IsJpeg(Array.Empty<byte>()));
		Assert.IsFalse(KycPhotoRules.IsJpeg(new byte[] { 0xFF, 0xD8 }));
	}

	/// <summary>Refuses only files larger than the server's limit; a file of exactly the limit is accepted, as the server does.</summary>
	[TestMethod]
	public void Test_03_IsOverUploadLimit_ComparesWithTheServerLimit()
	{
		Assert.IsFalse(KycPhotoRules.IsOverUploadLimit(5L * 1024 * 1024, serverLimit));
		Assert.IsFalse(KycPhotoRules.IsOverUploadLimit(serverLimit, serverLimit));
		Assert.IsTrue(KycPhotoRules.IsOverUploadLimit(serverLimit + 1, serverLimit));
		Assert.IsTrue(KycPhotoRules.IsOverUploadLimit(28L * 1024 * 1024, serverLimit));
	}

	/// <summary>Refuses nothing while the server's limit is unknown, and leaves the server to decide.</summary>
	[TestMethod]
	public void Test_04_IsOverUploadLimit_UnknownLimit()
	{
		Assert.IsFalse(KycPhotoRules.IsOverUploadLimit(50L * 1024 * 1024, 0));
		Assert.IsFalse(KycPhotoRules.IsOverUploadLimit(50L * 1024 * 1024, -1));
	}

	/// <summary>Never offers the gallery for a passport, identity card or selfie, even when the provider's form allows it.</summary>
	[TestMethod]
	public void Test_05_OffersGallery_NeverForIdentityPhotos()
	{
		foreach (KycCaptureProfile Profile in new[] { KycCaptureProfile.Selfie, KycCaptureProfile.Passport, KycCaptureProfile.IdCardFront, KycCaptureProfile.IdCardBack })
		{
			Assert.IsTrue(KycPhotoRules.IsIdentityPhoto(Profile), Profile.ToString());
			Assert.IsFalse(KycPhotoRules.OffersGallery(true, false, Profile), Profile.ToString());
		}
	}

	/// <summary>Offers the gallery for other photos only when the form allows it and does not require the camera.</summary>
	[TestMethod]
	public void Test_06_OffersGallery_OtherPhotosFollowTheForm()
	{
		Assert.IsFalse(KycPhotoRules.IsIdentityPhoto(KycCaptureProfile.Generic));
		Assert.IsTrue(KycPhotoRules.OffersGallery(true, false, KycCaptureProfile.Generic));
		Assert.IsFalse(KycPhotoRules.OffersGallery(false, false, KycCaptureProfile.Generic));
		Assert.IsFalse(KycPhotoRules.OffersGallery(true, true, KycCaptureProfile.Generic));
	}

	/// <summary>Picks a 12 megapixel photo on a camera that also offers 24 and 48 megapixels, as newer iPhones do.</summary>
	[TestMethod]
	public void Test_07_ChooseIndex_LargestWithinTheBudget()
	{
		List<(int Width, int Height)> Supported = new() { (4032, 3024), (5712, 4284), (8064, 6048) };
		long Budget = PhotoDimensionRules.PixelCount(4096, 3072);

		Assert.AreEqual(0, PhotoDimensionRules.ChooseIndex(Supported, Budget));
	}

	/// <summary>Picks the largest size that fits when several do, whatever the order the camera lists them in.</summary>
	[TestMethod]
	public void Test_08_ChooseIndex_OrderDoesNotMatter()
	{
		List<(int Width, int Height)> Supported = new() { (1280, 720), (4080, 3072), (1920, 1440), (8160, 6144) };
		long Budget = PhotoDimensionRules.PixelCount(4096, 3072);

		Assert.AreEqual(1, PhotoDimensionRules.ChooseIndex(Supported, Budget));
	}

	/// <summary>Takes the smallest size when none fits, so a photo can still be taken, and nothing when no size is usable.</summary>
	[TestMethod]
	public void Test_09_ChooseIndex_NoneFits()
	{
		List<(int Width, int Height)> Large = new() { (8064, 6048), (5712, 4284) };
		Assert.AreEqual(1, PhotoDimensionRules.ChooseIndex(Large, PhotoDimensionRules.PixelCount(4096, 3072)));

		List<(int Width, int Height)> Unusable = new() { (0, 0), (-1, 100) };
		Assert.AreEqual(-1, PhotoDimensionRules.ChooseIndex(Unusable, PhotoDimensionRules.PixelCount(4096, 3072)));
		Assert.AreEqual(-1, PhotoDimensionRules.ChooseIndex(new List<(int Width, int Height)>(), 100));
	}

	/// <summary>Counts no pixels for a size with a side that is not positive.</summary>
	[TestMethod]
	public void Test_10_PixelCount()
	{
		Assert.AreEqual(4096L * 3072L, PhotoDimensionRules.PixelCount(4096, 3072));
		Assert.AreEqual(0L, PhotoDimensionRules.PixelCount(0, 3072));
		Assert.AreEqual(0L, PhotoDimensionRules.PixelCount(4096, -1));
	}
}
