using NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks when the user may confirm someone's ID application: only when the page can show everything it holds, as the
/// finished ID will show it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PeerReviewPolicyTests
{
	private static readonly (string Name, string Value)[] basicDetails =
	[
		("FIRST", "Johan"), ("LAST", "Ek"), ("PNR", "19800101-1234"), ("BDAY", "1"), ("BMONTH", "1"), ("BYEAR", "1980"),
		("PHONE", "+46701234567"), ("EMAIL", "johan@example.org"), ("JID", "johan@example.org"), ("DEVICE_ID", "d1")
	];

	/// <summary>An application with details the page shows and one photo can be confirmed.</summary>
	[TestMethod]
	public void Test_01_CanBeReviewed_ShownDetailsAndPhoto()
	{
		Assert.IsTrue(PeerReviewPolicy.HasOnlyShownContent(Pairs(basicDetails), ["image/jpeg"]));
		Assert.IsTrue(PeerReviewPolicy.CanBeReviewed(Pairs(basicDetails), ["image/jpeg"],
			[ReviewStep.Photo, ReviewStep.Name, ReviewStep.Pnr, ReviewStep.BirthDate]));
	}

	/// <summary>An application with a detail the page doesn't show can only be answered with no.</summary>
	[TestMethod]
	public void Test_02_CannotBeReviewed_UnknownDetail()
	{
		(string, string)[] Details = [.. basicDetails, ("SECRET_FLAG", "1")];

		Assert.IsFalse(PeerReviewPolicy.IsShown("SECRET_FLAG"));
		Assert.IsFalse(PeerReviewPolicy.IsShown(null));
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs(Details), []));
		Assert.IsFalse(PeerReviewPolicy.CanBeReviewed(Pairs(Details), [], [ReviewStep.Name]));
	}

	/// <summary>An application with an attachment that is not a photo, or with more than one photo, can only be answered with no.</summary>
	[TestMethod]
	public void Test_03_CannotBeReviewed_AttachmentsNotOnePhoto()
	{
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs(basicDetails), ["application/pdf"]));
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs(basicDetails), [null]));
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs(basicDetails), ["image/png", "image/jpeg"]));
		Assert.IsTrue(PeerReviewPolicy.HasOnlyShownContent(Pairs(basicDetails), []));
	}

	/// <summary>An application with nothing to confirm one at a time, such as only a phone number and an email address, can
	/// only be answered with no.</summary>
	[TestMethod]
	public void Test_04_CannotBeReviewed_NothingToConfirm()
	{
		(string, string)[] ContactOnly = [("PHONE", "+46701234567"), ("EMAIL", "johan@example.org")];

		Assert.IsTrue(PeerReviewPolicy.HasOnlyShownContent(Pairs(ContactOnly), []));
		Assert.IsFalse(PeerReviewPolicy.CanBeReviewed(Pairs(ContactOnly), [], []));
		Assert.IsFalse(PeerReviewPolicy.CanBeReviewed(Pairs(ContactOnly), [], [ReviewStep.Consent, ReviewStep.Approved]));
	}

	/// <summary>A full name that says something else than the first and last names can only be answered with no; one that
	/// says the same, in another case or spacing, is fine.</summary>
	[TestMethod]
	public void Test_05_FullName_MustAgreeWithParts()
	{
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs([.. basicDetails, ("FULLNAME", "Someone Else")]), []));
		Assert.IsTrue(PeerReviewPolicy.HasOnlyShownContent(Pairs([.. basicDetails, ("FULLNAME", "  JOHAN   ek ")]), []));
		Assert.IsTrue(PeerReviewPolicy.HasOnlyShownContent(Pairs([("FULLNAME", "Johan Ek")]), []));
	}

	/// <summary>A detail that comes twice can only be answered with no, because the page shows one of them.</summary>
	[TestMethod]
	public void Test_06_RepeatedDetail_CannotBeReviewed()
	{
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs([.. basicDetails, ("PNR", "19900101-0000")]), []));
	}

	/// <summary>Birth date parts that don't make a real date can only be answered with no, because the page shows no date.</summary>
	[TestMethod]
	public void Test_07_BirthDate_MustBeReal()
	{
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs([("FIRST", "Johan"), ("BDAY", "30"), ("BMONTH", "2"), ("BYEAR", "1980")]), []));
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs([("FIRST", "Johan"), ("BYEAR", "1980")]), []));
		Assert.IsFalse(PeerReviewPolicy.HasOnlyShownContent(Pairs([("FIRST", "Johan"), ("BDAY", "x"), ("BMONTH", "2"), ("BYEAR", "1980")]), []));
		Assert.IsTrue(PeerReviewPolicy.HasOnlyShownContent(Pairs([("FIRST", "Johan"), ("BDAY", "29"), ("BMONTH", "2"), ("BYEAR", "1980")]), []));
	}

	private static IEnumerable<KeyValuePair<string?, string?>> Pairs(IEnumerable<(string Name, string Value)> Details) =>
		Details.Select(Detail => new KeyValuePair<string?, string?>(Detail.Name, Detail.Value));
}
