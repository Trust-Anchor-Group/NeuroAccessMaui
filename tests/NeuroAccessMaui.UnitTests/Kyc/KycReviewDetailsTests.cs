using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the details the automatic check left open and those it confirmed, by the names the form uses, and the
/// count of confirmations the server keeps.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycReviewDetailsTests
{
	/// <summary>Lists the open details and photos first, then the confirmed ones, each by its friendly name.</summary>
	[TestMethod]
	public void Test_01_Build_OpenAndConfirmedByName()
	{
		ApplicationReview Review = new()
		{
			UnvalidatedClaims = ["ADDR"],
			UnvalidatedPhotos = ["ProfilePhoto.jpg"],
			ValidatedClaims = ["FIRST", "LAST", "PNR"],
			ValidatedPhotos = ["Passport.jpg"]
		};

		KycReviewDetailList List = KycReviewDetails.Build(Review, NameOf);

		CollectionAssert.AreEqual(new[] { "Address", "Photo of you" }, List.Open.Select(Item => Item.Title).ToArray());
		CollectionAssert.AreEqual(new[] { "First name", "Last name", "Personal number", "Passport" }, List.Confirmed.Select(Item => Item.Title).ToArray());
		Assert.IsTrue(List.Open[1].IsPhoto);
		Assert.AreEqual(6, List.Total);
	}

	/// <summary>Lists a birth date once, and as open when any of its parts is open.</summary>
	[TestMethod]
	public void Test_02_Build_BirthDateOnceOpenWins()
	{
		ApplicationReview Review = new()
		{
			UnvalidatedClaims = ["BYEAR"],
			ValidatedClaims = ["BDAY", "BMONTH"]
		};

		KycReviewDetailList List = KycReviewDetails.Build(Review, NameOf);

		Assert.AreEqual(1, List.Open.Count);
		Assert.AreEqual(KycNeedsChanges.BirthDateMapping, List.Open[0].Mapping);
		Assert.AreEqual(0, List.Confirmed.Count);
	}

	/// <summary>Leaves out the chat address and the device, which the app adds and the user never gave.</summary>
	[TestMethod]
	public void Test_03_Build_LeavesOutTechnicalClaims()
	{
		ApplicationReview Review = new() { ValidatedClaims = ["JID", "DEVICE_ID", "EMAIL"] };

		KycReviewDetailList List = KycReviewDetails.Build(Review, NameOf);

		CollectionAssert.AreEqual(new[] { "EMAIL" }, List.Confirmed.Select(Item => Item.Mapping).ToArray());
	}

	/// <summary>Leaves out the ID's own attributes the server adds to the claims it checks, in any case, open or confirmed,
	/// and keeps the details the user gave, such as the region of an address.</summary>
	[TestMethod]
	public void Test_03a_Build_LeavesOutIdAttributes()
	{
		ApplicationReview Review = new()
		{
			UnvalidatedClaims = ["State", "ID", "ADDR"],
			ValidatedClaims = ["Id", "ACCOUNT", "provider", "STATE", "Created", "Updated", "From", "To", " to ", "REGION", "PHONE"]
		};

		KycReviewDetailList List = KycReviewDetails.Build(Review, NameOf);

		CollectionAssert.AreEqual(new[] { "ADDR" }, List.Open.Select(Item => Item.Mapping).ToArray());
		CollectionAssert.AreEqual(new[] { "REGION", "PHONE" }, List.Confirmed.Select(Item => Item.Mapping).ToArray());
		Assert.IsFalse(IdCardStateMapper.IsUserDetail("State"));
		Assert.IsFalse(IdCardStateMapper.IsUserDetail(" "));
		Assert.IsTrue(IdCardStateMapper.IsUserDetail("REGION"));
	}

	/// <summary>Shows the mapping when no name is known, and nothing without a review.</summary>
	[TestMethod]
	public void Test_04_Build_FallbackAndEmpty()
	{
		KycReviewDetailList List = KycReviewDetails.Build(new ApplicationReview { UnvalidatedClaims = ["ORGNAME"] }, (Mapping, IsPhoto) => null);

		Assert.AreEqual("ORGNAME", List.Open[0].Title);
		Assert.AreEqual(0, KycReviewDetails.Build(null, NameOf).Total);
	}

	/// <summary>Counts the reviews added to an application, once per reviewer, and nothing else.</summary>
	[TestMethod]
	public void Test_05_Confirmations_CountReviewAttachments()
	{
		string?[] FileNames =
		[
			"9a1b@legal.example.org.xml",
			"9A1B@legal.example.org.xml",
			"c7d2@legal.other.org.xml",
			"ApplicationReview.xml",
			"NFC.xml",
			"ProfilePhoto.jpg",
			"@.xml",
			null
		];

		Assert.AreEqual(2, KycConfirmations.Count(FileNames));
		Assert.AreEqual(0, KycConfirmations.Count(null));
		Assert.AreEqual("c7d2@legal.other.org", KycConfirmations.ReviewerOf("c7d2@legal.other.org.xml"));
		Assert.IsNull(KycConfirmations.ReviewerOf("ApplicationReview.xml"));
	}

	private static string? NameOf(string Mapping, bool IsPhoto)
	{
		return Mapping switch
		{
			"ADDR" => "Address",
			"ProfilePhoto" => "Photo of you",
			"FIRST" => "First name",
			"LAST" => "Last name",
			"PNR" => "Personal number",
			"Passport" => "Passport",
			_ => null
		};
	}
}
