using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks when an application for an ID confirms its phone number and email address with fresh codes before it is
/// sent, how the last confirmation is found and kept, and how the server's rejection for them is recognised.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycContactRulesTests
{
	private const string phone = "+46701234567";
	private const string eMail = "elin.berg@example.com";
	private const string account = "elin@example.org";
	private static readonly DateTime now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

	/// <summary>Asks for codes when it is not known when the phone number and email address were last confirmed.</summary>
	[TestMethod]
	public void Test_01_NeedsCodes_UnknownConfirmation_AsksForCodes()
	{
		Assert.IsTrue(KycContactRules.NeedsCodes(null, phone, eMail, null, now));
		Assert.IsTrue(KycContactRules.Check(null, null, phone, eMail, null, now).NeedsCodes);
		Assert.IsNull(KycContactRules.Check(null, null, phone, eMail, null, now).LastConfirmedUtc);
	}

	/// <summary>Sends without codes, as before, when the same phone number and email address were confirmed recently.</summary>
	[TestMethod]
	public void Test_02_NeedsCodes_RecentAndSame_SendsWithout()
	{
		KycContactConfirmation Last = new(phone, eMail, now.AddDays(-30));

		Assert.IsFalse(KycContactRules.NeedsCodes(Last, phone, eMail, null, now));
		Assert.IsFalse(KycContactRules.NeedsCodes(Last, phone, eMail, null, now.AddDays(-30)), "Confirmed this very moment.");
	}

	/// <summary>Asks for codes from 913 days on, two and a half years, and not a moment before.</summary>
	[TestMethod]
	public void Test_03_NeedsCodes_From913Days_AsksForCodes()
	{
		KycContactConfirmation Exactly = new(phone, eMail, now.AddDays(-913));
		KycContactConfirmation JustUnder = new(phone, eMail, now.AddDays(-913).AddSeconds(1));
		KycContactConfirmation DayBefore = new(phone, eMail, now.AddDays(-912));
		KycContactConfirmation ThreeYears = new(phone, eMail, now.AddDays(-3 * 365.25));

		Assert.IsTrue(KycContactRules.NeedsCodes(Exactly, phone, eMail, null, now), "Exactly 913 days.");
		Assert.IsFalse(KycContactRules.NeedsCodes(JustUnder, phone, eMail, null, now), "A second under 913 days.");
		Assert.IsFalse(KycContactRules.NeedsCodes(DayBefore, phone, eMail, null, now), "912 days.");
		Assert.IsTrue(KycContactRules.NeedsCodes(ThreeYears, phone, eMail, null, now), "The server's own limit.");
	}

	/// <summary>Asks for codes when the application sends another phone number than the one confirmed, also when it is only
	/// written differently, as the server compares them exactly.</summary>
	[TestMethod]
	public void Test_04_NeedsCodes_DifferentPhone_AsksForCodes()
	{
		KycContactConfirmation Last = new(phone, eMail, now.AddDays(-10));

		Assert.IsTrue(KycContactRules.NeedsCodes(Last, "+46709999999", eMail, null, now));
		Assert.IsTrue(KycContactRules.NeedsCodes(Last, string.Empty, eMail, null, now), "The application sends no number.");
		Assert.IsTrue(KycContactRules.NeedsCodes(Last, "+46 70-123 45 67", eMail, null, now), "Written with separators.");
		Assert.IsFalse(KycContactRules.NeedsCodes(Last, " +46701234567 ", eMail, null, now), "Only spaces around are ignored.");
	}

	/// <summary>Asks for codes when the application sends another email address than the one confirmed, also when only its
	/// case differs, and ignores spaces around it.</summary>
	[TestMethod]
	public void Test_05_NeedsCodes_DifferentEMail_AsksForCodes()
	{
		KycContactConfirmation Last = new(phone, eMail, now.AddDays(-10));

		Assert.IsTrue(KycContactRules.NeedsCodes(Last, phone, "elin@example.com", null, now));
		Assert.IsTrue(KycContactRules.NeedsCodes(Last, phone, "Elin.Berg@Example.com", null, now), "Case counts, as on the server.");
		Assert.IsFalse(KycContactRules.NeedsCodes(Last, phone, " elin.berg@example.com ", null, now));
		Assert.IsTrue(KycContactRules.SameEMail(null, string.Empty));
	}

	/// <summary>Asks for codes after the server rejected an application for its phone number or email address, until codes
	/// are confirmed after that rejection.</summary>
	[TestMethod]
	public void Test_06_NeedsCodes_RejectionSinceConfirmation_AsksForCodes()
	{
		KycContactConfirmation Last = new(phone, eMail, now.AddDays(-10));

		Assert.IsTrue(KycContactRules.NeedsCodes(Last, phone, eMail, now.AddDays(-2), now));
		Assert.IsTrue(KycContactRules.NeedsCodes(Last, phone, eMail, now.AddDays(-10), now), "Rejected the moment it was confirmed.");
		Assert.IsFalse(KycContactRules.NeedsCodes(Last, phone, eMail, now.AddDays(-11), now), "Codes were confirmed after the rejection.");
	}

	/// <summary>Does not trust a confirmation dated more than a day ahead of the clock, as when the clock was moved back.</summary>
	[TestMethod]
	public void Test_07_NeedsCodes_ConfirmationAhead_AsksForCodes()
	{
		Assert.IsTrue(KycContactRules.NeedsCodes(new KycContactConfirmation(phone, eMail, now.AddDays(2)), phone, eMail, null, now));
		Assert.IsFalse(KycContactRules.NeedsCodes(new KycContactConfirmation(phone, eMail, now.AddHours(2)), phone, eMail, null, now));
	}

	/// <summary>Sends as before when the application sends neither a phone number nor an email address, since no code can go
	/// anywhere.</summary>
	[TestMethod]
	public void Test_08_NeedsCodes_NoPhoneNoEMail_SendsWithout()
	{
		Assert.IsFalse(KycContactRules.NeedsCodes(null, string.Empty, " ", null, now));
		Assert.IsFalse(KycContactRules.NeedsCodes(null, null, null, null, now));
		Assert.IsTrue(KycContactRules.NeedsCodes(null, phone, null, null, now), "One of them is enough to ask.");
	}

	/// <summary>Takes the basic ID, approved and without a name, as confirmed when it was made, with its phone number and email
	/// address.</summary>
	[TestMethod]
	public void Test_09_BasicIdConfirmation_ApprovedWithoutName_GivesCreated()
	{
		DateTime Created = new(2024, 3, 3, 9, 30, 0, DateTimeKind.Utc);
		KycContactConfirmation? Basic = KycContactRules.BasicIdConfirmation(true, BasicProperties(), Created);

		Assert.IsNotNull(Basic);
		Assert.AreEqual(phone, Basic.Phone);
		Assert.AreEqual(eMail, Basic.EMail);
		Assert.AreEqual(Created, Basic.ConfirmedUtc);
		Assert.AreEqual(DateTimeKind.Utc, KycContactRules.BasicIdConfirmation(true, BasicProperties(), new DateTime(2024, 3, 3))!.ConfirmedUtc.Kind,
			"A time without a zone is read as UTC, as the server sends it.");
	}

	/// <summary>Never takes the time of a Personal ID or an organisation's ID, which were made without codes, nor of an ID that
	/// is not approved.</summary>
	[TestMethod]
	public void Test_10_BasicIdConfirmation_PersonalOrNotApproved_GivesNone()
	{
		DateTime Created = now.AddDays(-30);

		foreach (string Name in new[] { "FIRST", "LAST", "FULLNAME", "PNR", "BYEAR", "ORGNAME", "ORGNR", "first" })
		{
			List<KeyValuePair<string, string>> Properties = BasicProperties();
			Properties.Add(new KeyValuePair<string, string>(Name, "Value"));
			Assert.IsNull(KycContactRules.BasicIdConfirmation(true, Properties, Created), Name);
		}

		Assert.IsNull(KycContactRules.BasicIdConfirmation(false, BasicProperties(), Created), "Not approved.");
		Assert.IsNull(KycContactRules.BasicIdConfirmation(true, null, Created));

		List<KeyValuePair<string, string>> EmptyName = BasicProperties();
		EmptyName.Add(new KeyValuePair<string, string>("FIRST", " "));
		Assert.IsNotNull(KycContactRules.BasicIdConfirmation(true, EmptyName, Created), "An empty name is no name.");
	}

	/// <summary>Uses what the phone kept first, and the basic ID only without it; with neither, as for a Personal ID with
	/// nothing kept, the time is unknown and codes are asked for.</summary>
	[TestMethod]
	public void Test_11_LastConfirmation_KeptFirstThenBasicId()
	{
		KycContactConfirmation Kept = new(phone, eMail, now.AddDays(-5));
		KycContactConfirmation OldBasic = new(phone, eMail, now.AddDays(-1000));
		KycContactConfirmation RecentBasic = new(phone, eMail, now.AddDays(-400));

		Assert.AreSame(Kept, KycContactRules.LastConfirmation(Kept, OldBasic));
		Assert.AreSame(OldBasic, KycContactRules.LastConfirmation(null, OldBasic));
		Assert.IsNull(KycContactRules.LastConfirmation(null, null));

		Assert.IsFalse(KycContactRules.Check(null, KycContactRules.LastConfirmation(Kept, OldBasic), phone, eMail, null, now).NeedsCodes);
		Assert.IsTrue(KycContactRules.Check(null, KycContactRules.LastConfirmation(null, OldBasic), phone, eMail, null, now).NeedsCodes);
		Assert.IsFalse(KycContactRules.Check(null, KycContactRules.LastConfirmation(null, RecentBasic), phone, eMail, null, now).NeedsCodes);

		KycContactConfirmation? FromPersonalId = KycContactRules.BasicIdConfirmation(true,
			[new KeyValuePair<string, string>("FIRST", "Elin"), new KeyValuePair<string, string>("LAST", "Berg"),
				new KeyValuePair<string, string>("PHONE", phone), new KeyValuePair<string, string>("EMAIL", eMail)],
			now.AddDays(-1));
		Assert.IsTrue(KycContactRules.Check(null, KycContactRules.LastConfirmation(null, FromPersonalId), phone, eMail, null, now).NeedsCodes,
			"A Personal ID made yesterday says nothing about codes.");
	}

	/// <summary>Says when the phone number and email address were last confirmed, for the summary's card.</summary>
	[TestMethod]
	public void Test_12_Check_ReportsLastConfirmed()
	{
		DateTime Confirmed = new(2024, 3, 3, 0, 0, 0, DateTimeKind.Utc);
		KycContactCheck Check = KycContactRules.Check(null, new KycContactConfirmation(phone, eMail, Confirmed), phone, eMail, null, now);

		Assert.IsTrue(Check.NeedsCodes);
		Assert.AreEqual(Confirmed, Check.LastConfirmedUtc);
		Assert.IsFalse(KycContactCheck.None.NeedsCodes);
		Assert.IsNull(KycContactCheck.None.LastConfirmedUtc);
	}

	/// <summary>Recognises the server's rejection when it names the phone number or the email address with the reason code
	/// EMailOrPhoneInvalid.</summary>
	[TestMethod]
	public void Test_13_IsContactRejection_ReasonCodeOnPhoneOrEMail()
	{
		Assert.IsTrue(KycContactRules.IsContactRejection(ContactRejection()));
		Assert.IsTrue(KycContactRules.IsContactRejection(Review(Detail("EMAIL", "EMailOrPhoneInvalid"))));
		Assert.IsTrue(KycContactRules.IsContactRejection(Review(Detail("phone", " emailorphoneinvalid "))));
		Assert.IsTrue(KycContactRules.IsOnlyContactRejection(ContactRejection()));
	}

	/// <summary>Does not take other reviews for the rejection: another reason code, another detail, or no details.</summary>
	[TestMethod]
	public void Test_14_IsContactRejection_OtherReviews_NotRecognised()
	{
		Assert.IsFalse(KycContactRules.IsContactRejection(null));
		Assert.IsFalse(KycContactRules.IsContactRejection(new ApplicationReview()));
		Assert.IsFalse(KycContactRules.IsContactRejection(Review(Detail("PHONE", "Blocked"))));
		Assert.IsFalse(KycContactRules.IsContactRejection(Review(Detail("PHONE", null))));
		Assert.IsFalse(KycContactRules.IsContactRejection(Review(Detail("ADDR", "EMailOrPhoneInvalid"))));
		Assert.IsFalse(KycContactRules.IsContactRejection(new ApplicationReview { InvalidClaims = ["PHONE", "EMAIL"] }),
			"Without the reason code it is a usual request for changes.");
	}

	/// <summary>Says the phone number and email address are all a review names only when it names no other detail and no
	/// photo.</summary>
	[TestMethod]
	public void Test_15_IsOnlyContactRejection_OtherDetailsNamed_False()
	{
		ApplicationReview WithAddress = ContactRejection();
		WithAddress.InvalidClaims = ["PHONE", "EMAIL", "ADDR"];
		Assert.IsTrue(KycContactRules.IsContactRejection(WithAddress));
		Assert.IsFalse(KycContactRules.IsOnlyContactRejection(WithAddress));

		ApplicationReview WithPhoto = ContactRejection();
		WithPhoto.InvalidPhotos = ["ProfilePhoto.jpg"];
		Assert.IsFalse(KycContactRules.IsOnlyContactRejection(WithPhoto));

		ApplicationReview WithPhotoDetail = ContactRejection();
		WithPhotoDetail.InvalidPhotoDetails = [new ApplicationReviewPhotoDetail("ProfilePhoto.jpg", "Photo", "Blurry", "en", "Blurry", null)];
		Assert.IsFalse(KycContactRules.IsOnlyContactRejection(WithPhotoDetail));

		ApplicationReview WithDetail = ContactRejection();
		WithDetail.InvalidClaimDetails = [.. WithDetail.InvalidClaimDetails, Detail("BDATE", "Mismatch")];
		Assert.IsFalse(KycContactRules.IsOnlyContactRejection(WithDetail));

		Assert.IsFalse(KycContactRules.IsOnlyContactRejection(null));
	}

	/// <summary>Writes and reads what the phone keeps about one number or address, with its account, and puts the two
	/// together from the earlier time.</summary>
	[TestMethod]
	public void Test_16_EncodeDecodeCombine_RoundTrip()
	{
		DateTime PhoneUtc = now.AddMinutes(-3);
		DateTime EMailUtc = now.AddMinutes(-1);
		string KeptPhone = KycContactRules.Encode(account, phone, PhoneUtc);
		string KeptEMail = KycContactRules.Encode(account, " a|b@example.com ", EMailUtc);

		Assert.IsTrue(KycContactRules.TryDecode(KeptEMail, out string KeptAccount, out string Value, out DateTime When));
		Assert.AreEqual(account, KeptAccount);
		Assert.AreEqual("a|b@example.com", Value, "Only the first two separators split.");
		Assert.AreEqual(EMailUtc, When);
		Assert.AreEqual(DateTimeKind.Utc, When.Kind);

		KycContactConfirmation? Both = KycContactRules.Combine(KeptPhone, KeptEMail, account);
		Assert.IsNotNull(Both);
		Assert.AreEqual(phone, Both.Phone);
		Assert.AreEqual(PhoneUtc, Both.ConfirmedUtc, "The earlier of the two counts.");

		Assert.IsNull(KycContactRules.Combine(KeptPhone, null, account), "Both must have been kept.");
		Assert.IsNull(KycContactRules.Combine(string.Empty, KeptEMail, account));
		Assert.IsFalse(KycContactRules.TryDecode("x|" + account + "|" + phone, out _, out _, out _));
		Assert.IsFalse(KycContactRules.TryDecode("|" + account + "|" + phone, out _, out _, out _));
		Assert.IsFalse(KycContactRules.TryDecode("123|" + phone, out _, out _, out _), "The account part is missing.");
		Assert.IsFalse(KycContactRules.TryDecode("123", out _, out _, out _));
		Assert.IsFalse(KycContactRules.TryDecode("-5|" + account + "|" + phone, out _, out _, out _));
		Assert.IsTrue(KycContactRules.TryDecode(KycContactRules.Encode(null, null, now), out string NoAccount, out string Empty, out _));
		Assert.AreEqual(string.Empty, NoAccount);
		Assert.AreEqual(string.Empty, Empty);
	}

	/// <summary>Keeps the later of a known rejection and one seen now.</summary>
	[TestMethod]
	public void Test_17_LaterRejection_KeepsLater()
	{
		Assert.AreEqual(now, KycContactRules.LaterRejection(null, now));
		Assert.AreEqual(now, KycContactRules.LaterRejection(now.AddDays(-1), now));
		Assert.AreEqual(now, KycContactRules.LaterRejection(now, now.AddDays(-1)));
	}

	/// <summary>Ignores what was kept for another account, or for no known account, as after the profile was cleared and
	/// another account signed in on the same phone.</summary>
	[TestMethod]
	public void Test_18_Combine_OtherAccount_Ignored()
	{
		string KeptPhone = KycContactRules.Encode(account, phone, now);
		string KeptEMail = KycContactRules.Encode(account, eMail, now);

		Assert.IsNotNull(KycContactRules.Combine(KeptPhone, KeptEMail, " ELIN@example.org "), "The address is compared without case.");
		Assert.IsNull(KycContactRules.Combine(KeptPhone, KeptEMail, "other@example.org"));
		Assert.IsNull(KycContactRules.Combine(KeptPhone, KeptEMail, string.Empty), "The account in use is not known.");
		Assert.IsNull(KycContactRules.Combine(KeptPhone, KycContactRules.Encode("other@example.org", eMail, now), account),
			"Both must belong to the account in use.");

		string WithoutAccount = KycContactRules.Encode(string.Empty, phone, now);
		Assert.IsNull(KycContactRules.Combine(WithoutAccount, KycContactRules.Encode(string.Empty, eMail, now), account),
			"Kept before the account was known, as during sign-up.");
		Assert.IsFalse(KycContactRules.SameAccount(string.Empty, string.Empty));

		string Odd = "a|b@example.org";
		Assert.IsNotNull(KycContactRules.Combine(KycContactRules.Encode(Odd, phone, now), KycContactRules.Encode(Odd, eMail, now), Odd),
			"A separator in the user name is kept the same way on both sides.");
	}

	/// <summary>Reads a kept rejection only for the account in use.</summary>
	[TestMethod]
	public void Test_19_RejectionOf_OnlyForAccount()
	{
		string Kept = KycContactRules.Encode(account, string.Empty, now);

		Assert.AreEqual(now, KycContactRules.RejectionOf(Kept, account));
		Assert.IsNull(KycContactRules.RejectionOf(Kept, "other@example.org"));
		Assert.IsNull(KycContactRules.RejectionOf(null, account));
		Assert.IsNull(KycContactRules.RejectionOf("garbage", account));
	}

	/// <summary>Counts pending codes only while they are younger than 20 hours, and not dated well ahead of the clock.</summary>
	[TestMethod]
	public void Test_20_IsPendingFresh_Under20Hours()
	{
		Assert.IsTrue(KycContactRules.IsPendingFresh(new KycContactConfirmation(phone, eMail, now), now));
		Assert.IsTrue(KycContactRules.IsPendingFresh(new KycContactConfirmation(phone, eMail, now.AddHours(-20).AddSeconds(1)), now));
		Assert.IsFalse(KycContactRules.IsPendingFresh(new KycContactConfirmation(phone, eMail, now.AddHours(-20)), now), "Exactly 20 hours.");
		Assert.IsFalse(KycContactRules.IsPendingFresh(new KycContactConfirmation(phone, eMail, now.AddDays(-2)), now));
		Assert.IsFalse(KycContactRules.IsPendingFresh(new KycContactConfirmation(phone, eMail, now.AddDays(2)), now), "Ahead of the clock.");
		Assert.IsFalse(KycContactRules.IsPendingFresh(null, now));
	}

	/// <summary>Sends without new codes while fresh pending codes confirmed the same number and address, even when the last
	/// confirmation is old or unknown; once they are stale, or for other values, the last confirmation decides again.</summary>
	[TestMethod]
	public void Test_21_Check_FreshPendingIsEnough()
	{
		KycContactConfirmation FreshPending = new(phone, eMail, now.AddHours(-1));
		KycContactConfirmation StalePending = new(phone, eMail, now.AddHours(-21));
		KycContactConfirmation OldLast = new(phone, eMail, now.AddDays(-1000));
		KycContactConfirmation RecentLast = new(phone, eMail, now.AddDays(-10));

		Assert.IsFalse(KycContactRules.Check(FreshPending, null, phone, eMail, null, now).NeedsCodes);
		Assert.IsFalse(KycContactRules.Check(FreshPending, OldLast, phone, eMail, null, now).NeedsCodes);
		Assert.IsTrue(KycContactRules.Check(StalePending, OldLast, phone, eMail, null, now).NeedsCodes, "A failed send retried the next day.");
		Assert.IsTrue(KycContactRules.Check(StalePending, null, phone, eMail, null, now).NeedsCodes);
		Assert.IsFalse(KycContactRules.Check(StalePending, RecentLast, phone, eMail, null, now).NeedsCodes, "The confirmation still holds.");
		Assert.IsTrue(KycContactRules.Check(FreshPending, OldLast, "+46709999999", eMail, null, now).NeedsCodes, "Codes for another number.");
		Assert.IsTrue(KycContactRules.Check(FreshPending, OldLast, phone, eMail, now.AddMinutes(-10), now).NeedsCodes,
			"Rejected after the codes.");
		Assert.AreEqual(OldLast.ConfirmedUtc, KycContactRules.Check(FreshPending, OldLast, phone, eMail, null, now).LastConfirmedUtc,
			"The card still shows the last confirmation.");
	}

	/// <summary>Makes pending codes the confirmation after a send only while they are fresh and for exactly the number and
	/// address the application sent.</summary>
	[TestMethod]
	public void Test_22_PromotionOf_FreshAndSameOnly()
	{
		KycContactConfirmation FreshPending = new(phone, eMail, now.AddHours(-1));

		Assert.AreSame(FreshPending, KycContactRules.PromotionOf(FreshPending, " +46701234567 ", " elin.berg@example.com ", now));
		Assert.IsNull(KycContactRules.PromotionOf(FreshPending, "+46 70 123 45 67", eMail, now), "The number was sent with separators.");
		Assert.IsNull(KycContactRules.PromotionOf(FreshPending, phone, "ELIN.BERG@example.com", now), "The address was sent in other case.");
		Assert.IsNull(KycContactRules.PromotionOf(new KycContactConfirmation(phone, eMail, now.AddHours(-20)), phone, eMail, now), "Stale.");
		Assert.IsNull(KycContactRules.PromotionOf(FreshPending, "+46709999999", eMail, now), "Another number was sent.");
		Assert.IsNull(KycContactRules.PromotionOf(FreshPending, phone, "other@example.com", now), "Another address was sent.");
		Assert.IsNull(KycContactRules.PromotionOf(null, phone, eMail, now));
	}

	/// <summary>Recognises a phone number or email address the review rejected because it could not be confirmed, so it is
	/// not counted as left to fix in the form, and leaves every other detail to be fixed.</summary>
	[TestMethod]
	public void Test_23_IsContactRejectionOf_OnlyThoseDetails()
	{
		ApplicationReview Rejection = ContactRejection();
		Rejection.InvalidClaimDetails = [.. Rejection.InvalidClaimDetails, Detail("ADDR", "Mismatch")];

		Assert.IsTrue(KycContactRules.IsContactRejectionOf(Rejection, "PHONE"));
		Assert.IsTrue(KycContactRules.IsContactRejectionOf(Rejection, " email "));
		Assert.IsFalse(KycContactRules.IsContactRejectionOf(Rejection, "ADDR"));
		Assert.IsFalse(KycContactRules.IsContactRejectionOf(Rejection, null));
		Assert.IsFalse(KycContactRules.IsContactRejectionOf(null, "PHONE"));
		Assert.IsFalse(KycContactRules.IsContactRejectionOf(Review(Detail("PHONE", "Mismatch")), "PHONE"), "Another reason is fixed in the form.");
		Assert.IsFalse(KycContactRules.IsContactRejectionOf(Review(Detail("EMAIL", "EMailOrPhoneInvalid")), "PHONE"));
	}

	/// <summary>Compares phone numbers and email addresses as the server does: character by character and with case,
	/// ignoring only spaces around them, so codes for a number or address written another way never stand in for the one
	/// sent.</summary>
	[TestMethod]
	public void Test_24_SamePhoneSameEMail_Exact()
	{
		Assert.IsFalse(KycContactRules.SamePhone("+46 70 123 45 67", phone));
		Assert.IsFalse(KycContactRules.SamePhone("+46-70-1234567", phone));
		Assert.IsFalse(KycContactRules.SamePhone("0046701234567", phone));
		Assert.IsTrue(KycContactRules.SamePhone(" +46701234567\t", phone));
		Assert.IsTrue(KycContactRules.SamePhone(null, string.Empty));

		Assert.IsFalse(KycContactRules.SameEMail("Elin.Berg@example.com", eMail));
		Assert.IsFalse(KycContactRules.SameEMail("elin.berg@EXAMPLE.com", eMail));
		Assert.IsTrue(KycContactRules.SameEMail(" elin.berg@example.com ", eMail));

		KycContactConfirmation FreshPending = new(phone, eMail, now.AddHours(-1));
		KycContactConfirmation OldLast = new(phone, eMail, now.AddDays(-1000));
		Assert.IsTrue(KycContactRules.Check(FreshPending, OldLast, "+46 70 123 45 67", eMail, null, now).NeedsCodes,
			"Codes for the number written without separators don't cover the number written with them.");
		Assert.IsTrue(KycContactRules.Check(FreshPending, OldLast, phone, "Elin.Berg@Example.com", null, now).NeedsCodes);
	}

	/// <summary>Counts pending codes dated a few minutes ahead of the clock, but not ones dated hours ahead, as after the clock
	/// was moved back, so they never count for longer than the server keeps codes.</summary>
	[TestMethod]
	public void Test_25_IsPendingFresh_OnlyMinutesAhead()
	{
		Assert.IsTrue(KycContactRules.IsPendingFresh(new KycContactConfirmation(phone, eMail, now.AddMinutes(2)), now));
		Assert.IsFalse(KycContactRules.IsPendingFresh(new KycContactConfirmation(phone, eMail, now.AddHours(3)), now));
		Assert.IsFalse(KycContactRules.IsPendingFresh(new KycContactConfirmation(phone, eMail, now.AddHours(23)), now));

		KycContactConfirmation Ahead = new(phone, eMail, now.AddHours(3));
		Assert.IsTrue(KycContactRules.Check(Ahead, null, phone, eMail, null, now).NeedsCodes);
		Assert.IsNull(KycContactRules.PromotionOf(Ahead, phone, eMail, now));
	}

	private static List<KeyValuePair<string, string>> BasicProperties()
	{
		return
		[
			new KeyValuePair<string, string>("JID", "elin@example.com"),
			new KeyValuePair<string, string>("PHONE", phone),
			new KeyValuePair<string, string>("EMAIL", eMail),
			new KeyValuePair<string, string>("DEVICE_ID", "device"),
			new KeyValuePair<string, string>("COUNTRY", "SE")
		];
	}

	private static ApplicationReview ContactRejection()
	{
		ApplicationReview Rejection = Review(Detail("PHONE", "EMailOrPhoneInvalid"), Detail("EMAIL", "EMailOrPhoneInvalid"));
		Rejection.InvalidClaims = ["PHONE", "EMAIL"];
		return Rejection;
	}

	private static ApplicationReview Review(params ApplicationReviewClaimDetail[] Details)
	{
		return new ApplicationReview { InvalidClaimDetails = Details };
	}

	private static ApplicationReviewClaimDetail Detail(string Claim, string? ReasonCode)
	{
		return new ApplicationReviewClaimDetail(Claim, "Could not be confirmed.", "en", ReasonCode, null);
	}
}
