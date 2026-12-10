using System.Xml.Linq;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UnitTests.Home;

/// <summary>Checks the row under the ID card for the latest application for a Personal ID: its state from the application alone, if Home shows it, and its words.</summary>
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

	/// <summary>Shows a state on Home only for a sent application, never for one that is not sent, which waits in the list of applications, and never without a row.</summary>
	[TestMethod]
	public void Test_13_ShowsOnHome_OnlySentApplications()
	{
		foreach (IdApplicationRowState State in Enum.GetValues<IdApplicationRowState>())
		{
			bool Expected = State is not (IdApplicationRowState.None or IdApplicationRowState.NotSent);
			Assert.AreEqual(Expected, IdApplicationRowMapper.ShowsOnHome(State), State.ToString());
		}
	}

	/// <summary>Says each sent state in its own short words, the same under any ID, and no words for an application that is not sent or no row.</summary>
	[TestMethod]
	public void Test_14_StatusKeyOf_EachState()
	{
		Assert.AreEqual("HomeApplicationRowChecking", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.Checking));
		Assert.AreEqual("HomeApplicationRowInReview", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.InReview));
		Assert.AreEqual("IdCardChipNeedsChanges", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.NeedsChanges));
		Assert.AreEqual("HomeApplicationRowNotApproved", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.NotApproved));
		Assert.AreEqual("HomeApplicationRowRanOutOfTime", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.RanOutOfTime));
		Assert.AreEqual("HomeApplicationRowFinishing", IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.Finishing));
		Assert.IsNull(IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.NotSent));
		Assert.IsNull(IdApplicationRowMapper.StatusKeyOf(IdApplicationRowState.None));
	}

	/// <summary>Has words for every state Home shows, and for no other.</summary>
	[TestMethod]
	public void Test_15_StatusKeyOf_WordsExactlyWhenShown()
	{
		foreach (IdApplicationRowState State in Enum.GetValues<IdApplicationRowState>())
			Assert.AreEqual(IdApplicationRowMapper.ShowsOnHome(State), IdApplicationRowMapper.StatusKeyOf(State) is not null, State.ToString());
	}

	/// <summary>Says only changes asked, not approved and ran out of time in the danger colour.</summary>
	[TestMethod]
	public void Test_16_IsWarning_OnlyWhenSomethingIsWrong()
	{
		foreach (IdApplicationRowState State in Enum.GetValues<IdApplicationRowState>())
		{
			bool Warning = State is IdApplicationRowState.NeedsChanges or IdApplicationRowState.NotApproved or IdApplicationRowState.RanOutOfTime;
			Assert.AreEqual(Warning, IdApplicationRowMapper.IsWarning(State), State.ToString());
		}
	}

	/// <summary>Finds every text the row names in each language kept by hand, each a word or two rather than a sentence, and never a percentage, a middle dot or a dash.</summary>
	[TestMethod]
	public void Test_17_Texts_ExistInHandKeptLanguages()
	{
		string[] Keys =
		[
			IdApplicationRowMapper.CheckingKey,
			IdApplicationRowMapper.InReviewKey,
			IdApplicationRowMapper.NeedsChangesKey,
			IdApplicationRowMapper.NotApprovedKey,
			IdApplicationRowMapper.RanOutOfTimeKey,
			IdApplicationRowMapper.FinishingKey
		];

		foreach (string Code in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Code);

			foreach (string Key in Keys)
			{
				Assert.IsTrue(Values.TryGetValue(Key, out string? Value), $"{Code}: missing {Key}.");
				Assert.IsFalse(string.IsNullOrWhiteSpace(Value), $"{Code}: {Key} is empty.");
				Assert.IsFalse(Value.Contains('.', StringComparison.Ordinal), $"{Code}: {Key} reads as a sentence.");
				Assert.IsFalse(Value.IndexOfAny(['%', '\u00B7', '\u2014', '\u2013']) >= 0, $"{Code}: {Key} has a percentage, a middle dot or a dash.");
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
