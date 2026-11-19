using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks how a review that asks for changes becomes one item per detail, or the reviewer's message on its own.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycNeedsChangesTests
{
	private static readonly Dictionary<string, string> labels = new(StringComparer.OrdinalIgnoreCase)
	{
		["ADDR"] = "Street address",
		["BDATE"] = "Date of birth",
		["ProfilePhoto"] = "Photo of you",
		["PNR"] = "Personal number"
	};

	/// <summary>Lists one item per invalid detail, with the form's label, the reviewer's reason and the field to open.</summary>
	[TestMethod]
	public void Test_01_ClaimDetails_OneItemEach()
	{
		ApplicationReview Review = new()
		{
			Message = "Check your address.",
			InvalidClaimDetails = [new ApplicationReviewClaimDetail("ADDR", "We can't find this street.", "en", null, null)]
		};

		KycNeedsChangesList List = Build(Review);

		Assert.AreEqual(1, List.Items.Count);
		Assert.AreEqual("Street address", List.Items[0].Title);
		Assert.AreEqual("We can't find this street.", List.Items[0].Description);
		Assert.AreEqual("ADDR", List.Items[0].Mapping);
		Assert.IsTrue(List.Items[0].CanOpen);
		Assert.IsFalse(List.Items[0].IsPhoto);
		Assert.IsFalse(List.ShowsMessageOnly, "The message is not shown on its own when details are listed.");
	}

	/// <summary>Lists invalid photos by their field, known by the file name without the extension.</summary>
	[TestMethod]
	public void Test_02_PhotoDetails_ByFileName()
	{
		ApplicationReview Review = new()
		{
			InvalidPhotoDetails = [new ApplicationReviewPhotoDetail("ProfilePhoto.jpg", "Selfie", "The photo is too dark.", "en", null, null)]
		};

		KycNeedsChangesList List = Build(Review);

		Assert.AreEqual(1, List.Items.Count);
		Assert.AreEqual("Photo of you", List.Items[0].Title);
		Assert.AreEqual("ProfilePhoto", List.Items[0].Mapping);
		Assert.AreEqual("The photo is too dark.", List.Items[0].Description);
		Assert.IsTrue(List.Items[0].IsPhoto);
	}

	/// <summary>Lists details and photos the review only names, without a reason.</summary>
	[TestMethod]
	public void Test_03_NamedClaimsAndPhotos_WithoutReason()
	{
		ApplicationReview Review = new() { InvalidClaims = ["PNR"], InvalidPhotos = ["ProfilePhoto.jpg"] };

		KycNeedsChangesList List = Build(Review);

		CollectionAssert.AreEqual(new[] { "Personal number", "Photo of you" }, List.Items.Select(Item => Item.Title).ToArray());
		Assert.IsTrue(List.Items.All(Item => !Item.HasDescription));
		Assert.IsTrue(List.Items[1].IsPhoto);
	}

	/// <summary>Lists each detail once, when the review names it both with and without a reason.</summary>
	[TestMethod]
	public void Test_04_SameDetail_ListedOnce()
	{
		ApplicationReview Review = new()
		{
			InvalidClaims = ["ADDR"],
			InvalidClaimDetails = [new ApplicationReviewClaimDetail("ADDR", "Wrong street number.", null, null, null)],
			InvalidPhotos = ["ProfilePhoto.jpg"],
			InvalidPhotoDetails = [new ApplicationReviewPhotoDetail("ProfilePhoto.jpg", "Selfie", "Too dark.", null, null, null)]
		};

		KycNeedsChangesList List = Build(Review);

		Assert.AreEqual(2, List.Items.Count);
		Assert.AreEqual("Wrong street number.", List.Items[0].Description, "The item with the reason is kept.");
		Assert.AreEqual("Too dark.", List.Items[1].Description);
	}

	/// <summary>Lists the three birth date parts as one date.</summary>
	[TestMethod]
	public void Test_05_BirthDateParts_OneDate()
	{
		ApplicationReview Review = new() { InvalidClaims = ["BDAY", "BMONTH", "BYEAR"] };

		KycNeedsChangesList List = Build(Review);

		Assert.AreEqual(1, List.Items.Count);
		Assert.AreEqual("Date of birth", List.Items[0].Title);
		Assert.AreEqual(KycNeedsChanges.BirthDateMapping, List.Items[0].Mapping);
	}

	/// <summary>Shows the reviewer's message plainly when the review names no detail or photo.</summary>
	[TestMethod]
	public void Test_06_MessageOnly_ShownPlainly()
	{
		ApplicationReview Review = new() { Message = "  Please contact us about your application.  ", Code = "Rejected" };

		KycNeedsChangesList List = Build(Review);

		Assert.IsFalse(List.HasItems);
		Assert.IsTrue(List.ShowsMessageOnly);
		Assert.AreEqual("Please contact us about your application.", List.Message);
	}

	/// <summary>Has nothing to show without a review, or with a review that names nothing and says nothing.</summary>
	[TestMethod]
	public void Test_07_NothingNamed_Empty()
	{
		Assert.IsTrue(KycNeedsChanges.Build(null, FindLabel, CanOpen).IsEmpty);
		Assert.IsTrue(Build(new ApplicationReview()).IsEmpty);
		Assert.IsFalse(Build(new ApplicationReview()).ShowsMessageOnly);
	}

	/// <summary>Uses the reviewer's name for a detail the form doesn't have, and can't open it.</summary>
	[TestMethod]
	public void Test_08_UnknownDetail_UsesReviewName_CannotOpen()
	{
		ApplicationReview Review = new()
		{
			InvalidClaimDetails = [new ApplicationReviewClaimDetail { Claim = "ORGNR", DisplayName = "Organization number", Reason = "Not found." }]
		};

		KycNeedsChangesList List = Build(Review);

		Assert.AreEqual("Organization number", List.Items[0].Title);
		Assert.IsFalse(List.Items[0].CanOpen);
	}

	/// <summary>Puts reasons in words through the given format, and leaves an item without a reason empty.</summary>
	[TestMethod]
	public void Test_09_FormatReason_AppliedToReasonsOnly()
	{
		ApplicationReview Review = new()
		{
			InvalidClaims = ["PNR"],
			InvalidClaimDetails = [new ApplicationReviewClaimDetail("ADDR", "Wrong street number.", null, null, null)]
		};

		KycNeedsChangesList List = KycNeedsChanges.Build(Review, FindLabel, CanOpen, Reason => "“" + Reason + "”");

		Assert.AreEqual("“Wrong street number.”", List.Items[0].Description);
		Assert.AreEqual(string.Empty, List.Items[1].Description);
	}

	/// <summary>Skips empty names, and a detail with neither a mapping nor a name.</summary>
	[TestMethod]
	public void Test_10_EmptyNames_Skipped()
	{
		ApplicationReview Review = new()
		{
			InvalidClaims = ["", "  "],
			InvalidPhotos = [""],
			InvalidClaimDetails = [new ApplicationReviewClaimDetail { Claim = "", DisplayName = "", Reason = "Something." }]
		};

		Assert.IsTrue(Build(Review).IsEmpty);
	}

	/// <summary>Gives a detail its button text and a spoken name, and keeps everything else about it.</summary>
	[TestMethod]
	public void Test_11_WithAction_KeepsDetail()
	{
		ApplicationReview Review = new() { InvalidPhotos = ["ProfilePhoto.jpg"] };
		KycReviewIssueItem Item = Build(Review).Items[0];

		KycReviewIssueItem WithButton = Item.WithAction("Take a new photo", "Take a new photo for Photo of you");

		Assert.AreEqual("Take a new photo", WithButton.ActionText);
		Assert.AreEqual("Take a new photo for Photo of you", WithButton.ActionDescription);
		Assert.AreEqual(Item.Title, WithButton.Title);
		Assert.AreEqual(Item.Mapping, WithButton.Mapping);
		Assert.AreEqual(Item.CanOpen, WithButton.CanOpen);
		Assert.IsTrue(WithButton.IsPhoto);
		Assert.AreEqual(string.Empty, Item.ActionText, "The original is unchanged.");
	}

	private static KycNeedsChangesList Build(ApplicationReview Review)
	{
		return KycNeedsChanges.Build(Review, FindLabel, CanOpen);
	}

	private static string? FindLabel(string Mapping)
	{
		return labels.TryGetValue(Mapping, out string? Label) ? Label : null;
	}

	private static bool CanOpen(string Mapping)
	{
		return labels.ContainsKey(Mapping);
	}
}
