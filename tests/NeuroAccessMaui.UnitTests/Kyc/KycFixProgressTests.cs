using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks how many details the reviewer named are left to change before an application is sent again.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycFixProgressTests
{
	/// <summary>Finds the fields whose value changed since the fingerprints were taken, also a field that was cleared or filled.</summary>
	[TestMethod]
	public void Test_01_ChangedFields_SinceTheReview()
	{
		string[] Reviewed = KycReviewFingerprints.Take(Values(("address", "Storgatan 44"), ("city", "Stockholm"), ("photo", "AAAA"), ("zip", null)));

		HashSet<string> Changed = KycReviewFingerprints.ChangedFields(Reviewed,
			Values(("address", "Storgatan 4"), ("city", "Stockholm"), ("zip", "111 22")));

		CollectionAssert.AreEquivalent(new[] { "address", "photo", "zip" }, Changed.ToArray());
	}

	/// <summary>Counts an empty value and white space as the same, so touching an empty field changes nothing.</summary>
	[TestMethod]
	public void Test_02_EmptyAndWhiteSpace_AreTheSame()
	{
		Assert.AreEqual(KycReviewFingerprints.Fingerprint(null), KycReviewFingerprints.Fingerprint("  "));
		Assert.AreNotEqual(KycReviewFingerprints.Fingerprint("a"), KycReviewFingerprints.Fingerprint("A"));
	}

	/// <summary>Counts each detail the form can open until a field that holds it changes.</summary>
	[TestMethod]
	public void Test_03_Left_CountsUnchangedDetails()
	{
		KycReviewIssueItem[] Items =
		[
			new("Address", string.Empty, "ADDR", true),
			new("Photo of you", string.Empty, "ProfilePhoto", true, true)
		];

		Assert.AreEqual(2, KycFixProgress.Left(Items, Fields(), new HashSet<string>()));
		Assert.AreEqual(1, KycFixProgress.Left(Items, Fields(), new HashSet<string> { "address" }));
		Assert.AreEqual(0, KycFixProgress.Left(Items, Fields(), new HashSet<string> { "address", "selfie" }));
	}

	/// <summary>Never holds the application back for a detail the form can't open, such as one read from the chip.</summary>
	[TestMethod]
	public void Test_04_Left_SkipsDetailsThatCantBeOpened()
	{
		KycReviewIssueItem[] Items =
		[
			new("Last name", string.Empty, "LAST", false),
			new("Something", string.Empty, null, true)
		];

		Assert.AreEqual(0, KycFixProgress.Left(Items, Fields(), new HashSet<string>()));
	}

	/// <summary>Counts nothing, and holds nothing back, when the app can't tell what changed.</summary>
	[TestMethod]
	public void Test_05_Left_UnknownWithoutFingerprints()
	{
		KycReviewIssueItem[] Items = [new("Address", string.Empty, "ADDR", true)];

		Assert.IsNull(KycFixProgress.Left(Items, Fields(), null));
	}

	/// <summary>Takes a change to any part of a birth date as a change to the birth date the review names.</summary>
	[TestMethod]
	public void Test_06_Left_BirthDatePartsCount()
	{
		KycReviewIssueItem[] Items = [new("Date of birth", string.Empty, "BDATE", true)];

		Assert.AreEqual(1, KycFixProgress.Left(Items, Fields(), new HashSet<string>()));
		Assert.AreEqual(0, KycFixProgress.Left(Items, Fields(), new HashSet<string> { "dob" }));
		Assert.IsTrue(KycFixProgress.Matches("BDATE", "BYEAR"));
		Assert.IsFalse(KycFixProgress.Matches("ADDR", "ADDR2"));
	}

	private static IEnumerable<KeyValuePair<string, string?>> Values(params (string Id, string? Value)[] Fields)
	{
		return Fields.Select(Field => new KeyValuePair<string, string?>(Field.Id, Field.Value));
	}

	private static IEnumerable<KeyValuePair<string, IReadOnlyCollection<string>>> Fields()
	{
		return
		[
			new("address", new[] { "ADDR" }),
			new("address2", new[] { "ADDR2" }),
			new("dob", new[] { "BDAY", "BMONTH", "BYEAR", "AGEABOVE" }),
			new("selfie", new[] { "ProfilePhoto" })
		];
	}
}
