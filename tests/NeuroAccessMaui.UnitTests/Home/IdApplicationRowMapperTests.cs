using System.Xml.Linq;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UnitTests.Home;

/// <summary>Checks the row under the ID card for the latest application for a Personal ID: its state from the application alone, its title and words, and where a tap leads.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdApplicationRowMapperTests
{
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];

	/// <summary>Shows no row without an application, or for one that ended well or was replaced.</summary>
	[TestMethod]
	public void Test_01_Map_NoApplication_None()
	{
		Assert.AreEqual(IdApplicationRowState.None, IdApplicationRowMapper.Map(IdApplicationFacts.None));
		Assert.AreEqual(IdApplicationRowState.None, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.None, Confirmed: 2)));
	}

	/// <summary>Says an application saved on the phone is not sent.</summary>
	[TestMethod]
	public void Test_02_Map_Draft_NotSent()
	{
		Assert.AreEqual(IdApplicationRowState.NotSent, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Draft)));
	}

	/// <summary>Says a sent application is checked automatically while nothing is open and nobody has confirmed it.</summary>
	[TestMethod]
	public void Test_03_Map_Sent_Checking()
	{
		Assert.AreEqual(IdApplicationRowState.Checking, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Checking)));
	}

	/// <summary>Says an operator reviews a sent application once the automatic check left details open, or people have confirmed it.</summary>
	[TestMethod]
	public void Test_04_Map_OpenOrConfirmed_InReview()
	{
		Assert.AreEqual(IdApplicationRowState.InReview, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Checking, LeavesOpen: true)));
		Assert.AreEqual(IdApplicationRowState.InReview, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Checking, Confirmed: 1)));
	}

	/// <summary>Asks for changes when the reviewer sent the application back, or a review of it lists things to change, even when details are open, people have confirmed it, or it was turned down.</summary>
	[TestMethod]
	public void Test_05_Map_ChangesAsked_NeedsChanges()
	{
		Assert.AreEqual(IdApplicationRowState.NeedsChanges, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.NeedsChanges)));
		Assert.AreEqual(IdApplicationRowState.NeedsChanges, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Checking, AsksForChanges: true, LeavesOpen: true, Confirmed: 2)));
		Assert.AreEqual(IdApplicationRowState.NeedsChanges, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Rejected, AsksForChanges: true)));
		Assert.AreEqual(IdApplicationRowState.NeedsChanges, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Rejected, AsksForChanges: true, Opened: true)));
	}

	/// <summary>Says the ID is almost ready while it is made from an approved application.</summary>
	[TestMethod]
	public void Test_06_Map_Approved_Finishing()
	{
		Assert.AreEqual(IdApplicationRowState.Finishing, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Finishing)));
	}

	/// <summary>Keeps saying an application was not approved until the user opens it once, then shows no row.</summary>
	[TestMethod]
	public void Test_07_Map_NotApproved_StaysUntilOpened()
	{
		Assert.AreEqual(IdApplicationRowState.NotApproved, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Rejected)));
		Assert.AreEqual(IdApplicationRowState.None, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Rejected, Opened: true)));
	}

	/// <summary>Says an application ran out of time, also after the user has opened it.</summary>
	[TestMethod]
	public void Test_08_Map_RanOutOfTime_StaysUntilOpened()
	{
		Assert.AreEqual(IdApplicationRowState.RanOutOfTime, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.RanOutOfTime)));
		Assert.AreEqual(IdApplicationRowState.None, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.RanOutOfTime, Opened: true)));
	}

	/// <summary>Shows no row for an application that is the ID the card shows, whatever its stage.</summary>
	[TestMethod]
	public void Test_09_Map_IdentityInUse_None()
	{
		foreach (IdCardApplicationStage Stage in Enum.GetValues<IdCardApplicationStage>())
		{
			IdApplicationFacts InUse = Facts(Stage, AsksForChanges: true, LeavesOpen: true, Confirmed: 1) with { IsIdentityInUse = true };
			Assert.AreEqual(IdApplicationRowState.None, IdApplicationRowMapper.Map(InUse), Stage.ToString());
		}
	}

	/// <summary>Lets only an application that ended without an ID, turned down with nothing to change or ran out of time, and that is not the ID in use, go away once opened.</summary>
	[TestMethod]
	public void Test_10_GoesAwayWhenOpened_NotApprovedOrRanOutOfTime()
	{
		foreach (IdCardApplicationStage Stage in Enum.GetValues<IdCardApplicationStage>())
		{
			bool Expected = Stage is IdCardApplicationStage.Rejected or IdCardApplicationStage.RanOutOfTime;
			Assert.AreEqual(Expected, IdApplicationRowMapper.GoesAwayWhenOpened(Facts(Stage)), Stage.ToString());
		}

		Assert.IsFalse(IdApplicationRowMapper.GoesAwayWhenOpened(Facts(IdCardApplicationStage.Rejected, AsksForChanges: true)));
		Assert.IsFalse(IdApplicationRowMapper.GoesAwayWhenOpened(Facts(IdCardApplicationStage.Rejected) with { IsIdentityInUse = true }));
	}

	/// <summary>Says changes are asked for, for the item under Needs you, also for an application that is the ID in use and shows no row, and never for one that only waits.</summary>
	[TestMethod]
	public void Test_10a_NeedsChanges_AlsoForIdInUse()
	{
		Assert.IsTrue(IdApplicationRowMapper.NeedsChanges(Facts(IdCardApplicationStage.NeedsChanges)));
		Assert.IsTrue(IdApplicationRowMapper.NeedsChanges(Facts(IdCardApplicationStage.Checking, AsksForChanges: true) with { IsIdentityInUse = true }));
		Assert.IsTrue(IdApplicationRowMapper.NeedsChanges(Facts(IdCardApplicationStage.Rejected, AsksForChanges: true)));
		Assert.IsFalse(IdApplicationRowMapper.NeedsChanges(Facts(IdCardApplicationStage.Checking, LeavesOpen: true)));
		Assert.IsFalse(IdApplicationRowMapper.NeedsChanges(Facts(IdCardApplicationStage.Rejected)));
		Assert.IsFalse(IdApplicationRowMapper.NeedsChanges(IdApplicationFacts.None));
	}

	/// <summary>Counts an application as the ID in use when the application made it, or has its identifier, ignoring case and spaces; never without an ID in use.</summary>
	[TestMethod]
	public void Test_11_IsIdentityInUse_MadeItOrSameId()
	{
		Assert.IsTrue(IdApplicationRowMapper.IsIdentityInUse("id@legal.example", true, null));
		Assert.IsTrue(IdApplicationRowMapper.IsIdentityInUse("id@legal.example", false, " ID@Legal.Example "));
		Assert.IsFalse(IdApplicationRowMapper.IsIdentityInUse("id@legal.example", false, "other@legal.example"));
		Assert.IsFalse(IdApplicationRowMapper.IsIdentityInUse("id@legal.example", false, null));
		Assert.IsFalse(IdApplicationRowMapper.IsIdentityInUse(null, true, "id@legal.example"));
		Assert.IsFalse(IdApplicationRowMapper.IsIdentityInUse(" ", true, " "));
	}

	/// <summary>Gives each state its own stable key, which automation ids use.</summary>
	[TestMethod]
	public void Test_12_KeyOf_StableAndUnique()
	{
		Dictionary<IdApplicationRowState, string> Expected = new()
		{
			[IdApplicationRowState.None] = "none",
			[IdApplicationRowState.NotSent] = "notsent",
			[IdApplicationRowState.Checking] = "checking",
			[IdApplicationRowState.InReview] = "inreview",
			[IdApplicationRowState.NeedsChanges] = "needschanges",
			[IdApplicationRowState.NotApproved] = "notapproved",
			[IdApplicationRowState.RanOutOfTime] = "ranoutoftime",
			[IdApplicationRowState.Finishing] = "finishing"
		};

		Assert.AreEqual(Expected.Count, Enum.GetValues<IdApplicationRowState>().Length);
		foreach (IdApplicationRowState State in Enum.GetValues<IdApplicationRowState>())
			Assert.AreEqual(Expected[State], IdApplicationRowMapper.KeyOf(State));

		Assert.AreEqual(Expected.Count, Expected.Values.Distinct(StringComparer.Ordinal).Count());
	}

	/// <summary>Titles the row "New Personal ID" under a Personal ID, verified, expiring or expired, and "Personal ID application" under any other card.</summary>
	[TestMethod]
	public void Test_13_TitleKeyOf_PersonalOrNot()
	{
		foreach (IdCardState CardState in Enum.GetValues<IdCardState>())
		{
			bool UnderPersonalId = CardState is IdCardState.Verified or IdCardState.ExpiresSoon or IdCardState.Expired;
			string Expected = UnderPersonalId ? "HomeApplicationRenewal" : "HomeApplicationTitle";

			Assert.AreEqual(Expected, IdApplicationRowMapper.TitleKeyOf(CardState), CardState.ToString());
		}
	}

	/// <summary>Says each state in its own words: the next step of an application that is not sent when it is known, and no state for no row.</summary>
	[TestMethod]
	public void Test_14_StatusKeyOf_EachState()
	{
		Assert.AreEqual("HomeApplicationRowNotSentNext", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.NotSent, IdCardState.BasicId, true));
		Assert.AreEqual("IdCardChipNotSent", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.NotSent, IdCardState.BasicId, false));
		Assert.AreEqual("HomeApplicationRowChecking", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.Checking, IdCardState.BasicId, false));
		Assert.AreEqual("HomeApplicationRowInReview", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.InReview, IdCardState.Verified, false));
		Assert.AreEqual("IdCardChipNeedsChanges", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.NeedsChanges, IdCardState.Expired, false));
		Assert.AreEqual("HomeApplicationRowRanOutOfTime", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.RanOutOfTime, IdCardState.BasicId, false));
		Assert.AreEqual("HomeApplicationRowFinishing", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.Finishing, IdCardState.BasicId, false));
		Assert.IsNull(IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.None, IdCardState.BasicId, false));
	}

	/// <summary>Says a not approved application leaves the user's Personal ID working while that ID can still be used, and otherwise asks the user to see why and apply again, also under an expired Personal ID.</summary>
	[TestMethod]
	public void Test_15_StatusKeyOf_NotApproved_ByCard()
	{
		foreach (IdCardState CardState in new[] { IdCardState.Verified, IdCardState.ExpiresSoon })
			Assert.AreEqual("HomeApplicationRowNotApprovedKeepsId", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.NotApproved, CardState, false), CardState.ToString());

		foreach (IdCardState CardState in new[] { IdCardState.Expired, IdCardState.BasicId, IdCardState.BasicExpiresSoon, IdCardState.BasicExpired, IdCardState.Blocked, IdCardState.NoId })
			Assert.AreEqual("HomeApplicationRowNotApproved", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.NotApproved, CardState, false), CardState.ToString());
	}

	/// <summary>Says only changes asked, not approved and ran out of time in the danger colour, and only a row for an application that is not sent continues the form.</summary>
	[TestMethod]
	public void Test_16_IsWarningAndContinuesForm()
	{
		foreach (IdApplicationRowState State in Enum.GetValues<IdApplicationRowState>())
		{
			bool Warning = State is IdApplicationRowState.NeedsChanges or IdApplicationRowState.NotApproved or IdApplicationRowState.RanOutOfTime;

			Assert.AreEqual(Warning, IdApplicationRowMapper.IsWarning(State), State.ToString());
			Assert.AreEqual(State == IdApplicationRowState.NotSent, IdApplicationRowMapper.ContinuesForm(State), State.ToString());
		}
	}

	/// <summary>Names the first page the form shows that the user has not finished, skipping hidden and finished pages.</summary>
	[TestMethod]
	public void Test_17_NextPageTitle_FirstUnfinishedShownPage()
	{
		IdApplicationDraftPage[] Pages =
		[
			new("Your name", true, true),
			new("Your address", false, false),
			new(" Photo of you ", true, false),
			new("Your passport", true, false)
		];

		Assert.AreEqual("Photo of you", IdApplicationRowMapper.NextPageTitle(Pages));
	}

	/// <summary>Can't tell the next step when every shown page is finished, when there are no pages, or when the next page has no title.</summary>
	[TestMethod]
	public void Test_18_NextPageTitle_CantBeTold()
	{
		IdApplicationDraftPage[] AllFinished = [new("Your name", true, true), new("Your passport", false, false)];
		IdApplicationDraftPage[] NoTitle = [new("Your name", true, true), new(" ", true, false), new("Your passport", true, false)];

		Assert.IsNull(IdApplicationRowMapper.NextPageTitle(AllFinished));
		Assert.IsNull(IdApplicationRowMapper.NextPageTitle(Array.Empty<IdApplicationDraftPage>()));
		Assert.IsNull(IdApplicationRowMapper.NextPageTitle(NoTitle));
	}

	/// <summary>Finds every text the row names in each language kept by hand, with the next step's place in the not sent text, and never a percentage, a middle dot or a dash.</summary>
	[TestMethod]
	public void Test_19_Texts_ExistInHandKeptLanguages()
	{
		Dictionary<string, int> Keys = new(StringComparer.Ordinal)
		{
			[IdApplicationRowMapper.ApplicationTitleKey] = 0,
			[IdApplicationRowMapper.NewPersonalIdTitleKey] = 0,
			[IdApplicationRowMapper.NotSentKey] = 0,
			[IdApplicationRowMapper.NotSentNextKey] = 1,
			[IdApplicationRowMapper.CheckingKey] = 0,
			[IdApplicationRowMapper.InReviewKey] = 0,
			[IdApplicationRowMapper.NeedsChangesKey] = 0,
			[IdApplicationRowMapper.NotApprovedKey] = 0,
			[IdApplicationRowMapper.NotApprovedKeepsIdKey] = 0,
			[IdApplicationRowMapper.RanOutOfTimeKey] = 0,
			[IdApplicationRowMapper.FinishingKey] = 0
		};

		foreach (string Code in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Code);

			foreach (KeyValuePair<string, int> Entry in Keys)
			{
				Assert.IsTrue(Values.TryGetValue(Entry.Key, out string? Value), $"{Code}: missing {Entry.Key}.");

				for (int i = 0; i < Entry.Value; i++)
					Assert.IsTrue(Value.Contains("{" + i + "}", StringComparison.Ordinal), $"{Code}: {Entry.Key} lacks {{{i}}}.");

				Assert.IsFalse(Value.IndexOfAny(['%', '\u00B7', '\u2014', '\u2013']) >= 0, $"{Code}: {Entry.Key} has a percentage, a middle dot or a dash.");
			}
		}
	}

	/// <summary>Makes the facts of an application.</summary>
	private static IdApplicationFacts Facts(IdCardApplicationStage Stage, bool AsksForChanges = false, bool LeavesOpen = false,
		int Confirmed = 0, bool Opened = false) => new()
	{
		Stage = Stage,
		ReviewAsksForChanges = AsksForChanges,
		ReviewLeavesDetailsOpen = LeavesOpen,
		ConfirmedPeerReviews = Confirmed,
		OpenedAfterEnd = Opened
	};

	/// <summary>Reads the texts of a language kept by hand, by name.</summary>
	private static Dictionary<string, string> ReadResources(string Code)
	{
		string Name = Code == "en" ? "AppResources.resx" : $"AppResources.{Code}.resx";
		XDocument Document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "LocalizationSources", Name));
		Dictionary<string, string> Values = new(StringComparer.Ordinal);

		foreach (XElement Entry in Document.Root!.Elements("data"))
		{
			string? Key = (string?)Entry.Attribute("name");
			string? Value = Entry.Element("value")?.Value;

			if (Key is not null && Value is not null)
				Values[Key] = Value;
		}

		return Values;
	}
}
