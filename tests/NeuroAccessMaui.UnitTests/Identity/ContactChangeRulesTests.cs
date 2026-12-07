using NeuroAccessMaui.Services.Identity.ContactChange;

namespace NeuroAccessMaui.UnitTests.Identity
{
	/// <summary>Checks how a change of the phone number or email address writes the number, picks the new ID's country,
	/// decides what the page shows and what the app does next with a kept change.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class ContactChangeRulesTests
	{
		private static readonly KeyValuePair<string, string>[] dialCodes =
		[
			new("US", "1"),
			new("CA", "1"),
			new("BS", "1242"),
			new("SE", "46"),
			new("GB", "44"),
		];

		/// <summary>Writes the number in international form, and drops the leading zero of a Swedish number.</summary>
		[TestMethod]
		public void Test_01_FullPhoneNumber_DropsSwedishLeadingZero()
		{
			Assert.AreEqual("+46701234567", ContactChangeRules.FullPhoneNumber("46", "0701234567"));
			Assert.AreEqual("+46701234567", ContactChangeRules.FullPhoneNumber("46", " 701234567 "));
			Assert.AreEqual("+15551234567", ContactChangeRules.FullPhoneNumber("1", "5551234567"));
		}

		/// <summary>Takes only digits, at least four of them, after the calling code.</summary>
		[TestMethod]
		public void Test_02_PhoneDigits_OnlyDigitsAndLongEnough()
		{
			Assert.IsTrue(ContactChangeRules.IsDigitsOnly("0701234567"));
			Assert.IsFalse(ContactChangeRules.IsDigitsOnly("070-123"));
			Assert.IsFalse(ContactChangeRules.IsDigitsOnly("07012345٦7"));
			Assert.IsTrue(ContactChangeRules.IsLongEnough("1234"));
			Assert.IsFalse(ContactChangeRules.IsLongEnough("123"));
		}

		/// <summary>Takes an email address only in the form sign-up accepts.</summary>
		[TestMethod]
		public void Test_03_IsEMail()
		{
			Assert.IsTrue(ContactChangeRules.IsEMail("elin.berg@example.org"));
			Assert.IsTrue(ContactChangeRules.IsEMail(" elin@example.co.uk "));
			Assert.IsFalse(ContactChangeRules.IsEMail("elin@example"));
			Assert.IsFalse(ContactChangeRules.IsEMail("elin berg@example.org"));
			Assert.IsFalse(ContactChangeRules.IsEMail("@example.org"));
			Assert.IsFalse(ContactChangeRules.IsEMail(string.Empty));
		}

		/// <summary>Matches a number to a calling code the way the provider checks it: a plus, then the code.</summary>
		[TestMethod]
		public void Test_04_MatchesDialCode()
		{
			Assert.IsTrue(ContactChangeRules.MatchesDialCode("+46701234567", "46"));
			Assert.IsFalse(ContactChangeRules.MatchesDialCode("+46701234567", "47"));
			Assert.IsFalse(ContactChangeRules.MatchesDialCode("46701234567", "46"));
			Assert.IsFalse(ContactChangeRules.MatchesDialCode("+46701234567", string.Empty));
		}

		/// <summary>Gives every country with the longest matching code, so a code several countries share gives all of
		/// them.</summary>
		[TestMethod]
		public void Test_05_CountriesOf_LongestCodeAndSharedCodes()
		{
			CollectionAssert.AreEqual(new[] { "BS" }, ContactChangeRules.CountriesOf("+12425551234", dialCodes).ToArray());
			CollectionAssert.AreEqual(new[] { "US", "CA" }, ContactChangeRules.CountriesOf("+15551234567", dialCodes).ToArray());
			CollectionAssert.AreEqual(new[] { "SE" }, ContactChangeRules.CountriesOf("+46701234567", dialCodes).ToArray());
			Assert.AreEqual(0, ContactChangeRules.CountriesOf("+999123456", dialCodes).Count);
			Assert.AreEqual(0, ContactChangeRules.CountriesOf(string.Empty, dialCodes).Count);
		}

		/// <summary>Keeps the ID's country when the number the user keeps starts with its code, also a shared one.</summary>
		[TestMethod]
		public void Test_06_CountryForKeptPhone_IdCountryMatches_Kept()
		{
			Assert.AreEqual("SE", ContactChangeRules.CountryForKeptPhone("+46701234567", "SE", "46", ["SE"]));
			Assert.AreEqual("CA", ContactChangeRules.CountryForKeptPhone("+15551234567", "CA", "1", ["US", "CA"]));
		}

		/// <summary>Follows the number when it belongs to one other country than the ID's, so the new ID passes the
		/// provider's check.</summary>
		[TestMethod]
		public void Test_07_CountryForKeptPhone_NumberFromAnotherCountry_FollowsNumber()
		{
			Assert.AreEqual("GB", ContactChangeRules.CountryForKeptPhone("+447700900123", "SE", "46", ["GB"]));
			Assert.AreEqual("GB", ContactChangeRules.CountryForKeptPhone("+447700900123", string.Empty, string.Empty, ["GB"]));
		}

		/// <summary>Lets the user choose when the number's code is shared by several countries, or belongs to none.</summary>
		[TestMethod]
		public void Test_08_CountryForKeptPhone_SharedOrUnknownCode_UserChooses()
		{
			Assert.AreEqual(string.Empty, ContactChangeRules.CountryForKeptPhone("+15551234567", "SE", "46", ["US", "CA"]));
			Assert.AreEqual(string.Empty, ContactChangeRules.CountryForKeptPhone("+999123456", "SE", "46", []));
		}

		/// <summary>Keeps the ID's country, or lets the user choose, when there is no number to follow.</summary>
		[TestMethod]
		public void Test_09_CountryForKeptPhone_NoNumber_IdCountry()
		{
			Assert.AreEqual("SE", ContactChangeRules.CountryForKeptPhone(string.Empty, "SE", "46", []));
			Assert.AreEqual(string.Empty, ContactChangeRules.CountryForKeptPhone(string.Empty, string.Empty, string.Empty, []));
		}

		/// <summary>Tells the user of another country only when both countries are known and differ.</summary>
		[TestMethod]
		public void Test_10_ChangesCountry()
		{
			Assert.IsTrue(ContactChangeRules.ChangesCountry("GB", "SE"));
			Assert.IsFalse(ContactChangeRules.ChangesCountry("se", "SE"));
			Assert.IsFalse(ContactChangeRules.ChangesCountry(string.Empty, "SE"));
			Assert.IsFalse(ContactChangeRules.ChangesCountry("GB", string.Empty));
		}

		/// <summary>Finds an email address the same without regard to case, and a phone number only when it is exactly the
		/// same.</summary>
		[TestMethod]
		public void Test_11_IsSameValue()
		{
			Assert.IsTrue(ContactChangeRules.IsSameValue(ContactChangeKind.EMail, "Elin@Example.org ", "elin@example.org"));
			Assert.IsFalse(ContactChangeRules.IsSameValue(ContactChangeKind.EMail, "elin2@example.org", "elin@example.org"));
			Assert.IsTrue(ContactChangeRules.IsSameValue(ContactChangeKind.Phone, "+46701234567", " +46701234567"));
			Assert.IsFalse(ContactChangeRules.IsSameValue(ContactChangeKind.Phone, "+46701234568", "+46701234567"));
			Assert.IsFalse(ContactChangeRules.IsSameValue(ContactChangeKind.Phone, "+46701234567", string.Empty));
		}

		/// <summary>Takes an approved new ID into use only when it carries exactly the details applied for.</summary>
		[TestMethod]
		public void Test_12_MatchesApplied()
		{
			KeptContactChange Kept = new()
			{
				Phone = "+46701234567",
				EMail = "elin@example.org",
				Country = "SE"
			};

			Assert.IsTrue(ContactChangeRules.MatchesApplied(Kept, "+46701234567", "Elin@Example.org", "se"));
			Assert.IsFalse(ContactChangeRules.MatchesApplied(Kept, "+46701234568", "elin@example.org", "SE"));
			Assert.IsFalse(ContactChangeRules.MatchesApplied(Kept, "+46701234567", "other@example.org", "SE"));
			Assert.IsFalse(ContactChangeRules.MatchesApplied(Kept, "+46701234567", "elin@example.org", "GB"));
			Assert.IsFalse(ContactChangeRules.MatchesApplied(Kept, "+46701234567", null, "SE"));
		}

		/// <summary>Takes a missing detail on the approved ID as matching only when none was applied for.</summary>
		[TestMethod]
		public void Test_13_MatchesApplied_NoEMailAppliedFor()
		{
			KeptContactChange Kept = new()
			{
				Phone = "+46701234567",
				Country = "SE"
			};

			Assert.IsTrue(ContactChangeRules.MatchesApplied(Kept, "+46701234567", null, "SE"));
			Assert.IsFalse(ContactChangeRules.MatchesApplied(Kept, "+46701234567", "elin@example.org", "SE"));
		}

		/// <summary>Counts a change as waiting until the provider has decided.</summary>
		[TestMethod]
		public void Test_14_IsWaiting()
		{
			Assert.IsTrue(ContactChangeRules.IsWaiting(ContactChangeStage.Applied));
			Assert.IsTrue(ContactChangeRules.IsWaiting(ContactChangeStage.Sent));
			Assert.IsFalse(ContactChangeRules.IsWaiting(ContactChangeStage.Approved));
			Assert.IsFalse(ContactChangeRules.IsWaiting(ContactChangeStage.Done));
			Assert.IsFalse(ContactChangeRules.IsWaiting(ContactChangeStage.Rejected));
		}

		/// <summary>Marks a kept application ready when the app stopped before it did, and does nothing more while the
		/// provider decides.</summary>
		[TestMethod]
		public void Test_15_ActionOf_Waiting()
		{
			Assert.AreEqual(ContactChangeAction.MarkReady, ContactChangeRules.ActionOf(ContactChangeStage.Applied, ContactChangeServerState.Waiting));
			Assert.AreEqual(ContactChangeAction.None, ContactChangeRules.ActionOf(ContactChangeStage.Sent, ContactChangeServerState.Waiting));
		}

		/// <summary>Takes an approved new ID into use, also when the app stopped before it was marked ready.</summary>
		[TestMethod]
		public void Test_16_ActionOf_Approved_TakeIn()
		{
			Assert.AreEqual(ContactChangeAction.TakeIn, ContactChangeRules.ActionOf(ContactChangeStage.Applied, ContactChangeServerState.Approved));
			Assert.AreEqual(ContactChangeAction.TakeIn, ContactChangeRules.ActionOf(ContactChangeStage.Sent, ContactChangeServerState.Approved));
		}

		/// <summary>Ends a waiting change as turned down when the application ended without approval or is gone, so the ID in
		/// use is never touched.</summary>
		[TestMethod]
		public void Test_17_ActionOf_EndedOrMissing_Reject()
		{
			Assert.AreEqual(ContactChangeAction.Reject, ContactChangeRules.ActionOf(ContactChangeStage.Sent, ContactChangeServerState.Ended));
			Assert.AreEqual(ContactChangeAction.Reject, ContactChangeRules.ActionOf(ContactChangeStage.Sent, ContactChangeServerState.Missing));
			Assert.AreEqual(ContactChangeAction.Reject, ContactChangeRules.ActionOf(ContactChangeStage.Applied, ContactChangeServerState.Missing));
		}

		/// <summary>Marks the old ID as replaced once the new one is in use, and does nothing with an ended change.</summary>
		[TestMethod]
		public void Test_18_ActionOf_AfterApproval()
		{
			foreach (ContactChangeServerState State in Enum.GetValues<ContactChangeServerState>())
			{
				Assert.AreEqual(ContactChangeAction.ReplaceOld, ContactChangeRules.ActionOf(ContactChangeStage.Approved, State));
				Assert.AreEqual(ContactChangeAction.None, ContactChangeRules.ActionOf(ContactChangeStage.Done, State));
				Assert.AreEqual(ContactChangeAction.None, ContactChangeRules.ActionOf(ContactChangeStage.Rejected, State));
			}
		}

		/// <summary>Shows the form only with an approved ID and no other application waiting.</summary>
		[TestMethod]
		public void Test_19_ScreenOf_NoChange()
		{
			Assert.AreEqual(ContactChangeScreen.Form, ContactChangeRules.ScreenOf(true, false, null, false));
			Assert.AreEqual(ContactChangeScreen.Blocked, ContactChangeRules.ScreenOf(false, false, null, false));
			Assert.AreEqual(ContactChangeScreen.Blocked, ContactChangeRules.ScreenOf(true, true, null, false));
		}

		/// <summary>Shows a kept change by how far it came, whatever else is going on.</summary>
		[TestMethod]
		public void Test_20_ScreenOf_KeptChange()
		{
			Assert.AreEqual(ContactChangeScreen.Working, ContactChangeRules.ScreenOf(true, false, ContactChangeStage.Applied, false));
			Assert.AreEqual(ContactChangeScreen.Working, ContactChangeRules.ScreenOf(true, true, ContactChangeStage.Sent, false));
			Assert.AreEqual(ContactChangeScreen.Slow, ContactChangeRules.ScreenOf(true, false, ContactChangeStage.Sent, true));
			Assert.AreEqual(ContactChangeScreen.Approved, ContactChangeRules.ScreenOf(true, false, ContactChangeStage.Approved, false));
			Assert.AreEqual(ContactChangeScreen.Approved, ContactChangeRules.ScreenOf(true, false, ContactChangeStage.Done, true));
			Assert.AreEqual(ContactChangeScreen.Rejected, ContactChangeRules.ScreenOf(false, false, ContactChangeStage.Rejected, false));
		}

		/// <summary>Says the country is not served before it says the codes failed, since new codes don't help with it.</summary>
		[TestMethod]
		public void Test_21_RejectionOf()
		{
			Assert.AreEqual(ContactChangeRejection.Country, ContactChangeRules.RejectionOf(["EMailOrPhoneInvalid", "CountryNotSupported"]));
			Assert.AreEqual(ContactChangeRejection.Codes, ContactChangeRules.RejectionOf([null, "emailorphoneinvalid"]));
			Assert.AreEqual(ContactChangeRejection.Other, ContactChangeRules.RejectionOf(["SomethingElse", null]));
			Assert.AreEqual(ContactChangeRejection.Other, ContactChangeRules.RejectionOf([]));
		}

		/// <summary>Gives every approved personal ID of the user's own address made before the new one.</summary>
		[TestMethod]
		public void Test_22_OlderApprovedIds_ApprovedAndOlder()
		{
			DateTime NewCreated = new(2026, 12, 7, 14, 0, 0, DateTimeKind.Utc);
			ContactChangeListedId[] Listed =
			[
				new(" basic@legal.example ", true, true, false, NewCreated.AddDays(-30)),
				new("personal@legal.example", true, true, false, NewCreated.AddSeconds(-1)),
				new("new@legal.example", true, true, false, NewCreated),
			];

			IReadOnlyList<string> Found = ContactChangeRules.OlderApprovedIds(Listed, "new@legal.example", NewCreated);

			CollectionAssert.AreEqual(new[] { "basic@legal.example", "personal@legal.example" }, Found.ToArray());
		}

		/// <summary>Leaves out IDs that are not approved, made at the same time or later, without a number, of another
		/// address, an organization's, or the new ID.</summary>
		[TestMethod]
		public void Test_23_OlderApprovedIds_LeavesOut()
		{
			DateTime NewCreated = new(2026, 12, 7, 14, 0, 0, DateTimeKind.Utc);
			ContactChangeListedId[] Listed =
			[
				new("waiting@legal.example", false, true, false, NewCreated.AddDays(-1)),
				new("later@legal.example", true, true, false, NewCreated.AddMinutes(1)),
				new("same@legal.example", true, true, false, NewCreated),
				new(null, true, true, false, NewCreated.AddDays(-1)),
				new("  ", true, true, false, NewCreated.AddDays(-1)),
				new("other@legal.example", true, false, false, NewCreated.AddDays(-1)),
				new("company@legal.example", true, true, true, NewCreated.AddDays(-1)),
				new(" NEW@legal.example", true, true, false, NewCreated.AddDays(-1)),
			];

			IReadOnlyList<string> Found = ContactChangeRules.OlderApprovedIds(Listed, "new@legal.example ", NewCreated);

			Assert.AreEqual(0, Found.Count);
		}

		/// <summary>Leaves out a number the list holds twice, since neither copy can be trusted.</summary>
		[TestMethod]
		public void Test_24_OlderApprovedIds_LeavesOutTwice()
		{
			DateTime NewCreated = new(2026, 12, 7, 14, 0, 0, DateTimeKind.Utc);
			ContactChangeListedId[] Listed =
			[
				new("basic@legal.example", true, true, false, NewCreated.AddDays(-30)),
				new("BASIC@legal.example", false, true, false, NewCreated.AddDays(1)),
				new("personal@legal.example", true, true, false, NewCreated.AddDays(-10)),
			];

			IReadOnlyList<string> Found = ContactChangeRules.OlderApprovedIds(Listed, "new@legal.example", NewCreated);

			CollectionAssert.AreEqual(new[] { "personal@legal.example" }, Found.ToArray());
		}
	}
}
