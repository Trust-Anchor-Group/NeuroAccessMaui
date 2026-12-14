using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UnitTests.Home;

/// <summary>Checks the row under the ID card for the latest application for a Personal ID: its state from the application alone, if Home shows it, and its words.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdApplicationRowMapperTests
{
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];

	/// <summary>Maps saved, active and completed applications to the row on Home.</summary>
	/// <param name="Stage">Stage of the application.</param>
	/// <param name="Expected">State before opening the application.</param>
	[TestMethod]
	[DataRow(IdCardApplicationStage.None, IdApplicationRowState.None)]
	[DataRow(IdCardApplicationStage.Draft, IdApplicationRowState.NotSent)]
	[DataRow(IdCardApplicationStage.Checking, IdApplicationRowState.Checking)]
	[DataRow(IdCardApplicationStage.NeedsChanges, IdApplicationRowState.NeedsChanges)]
	[DataRow(IdCardApplicationStage.Finishing, IdApplicationRowState.Finishing)]
	[DataRow(IdCardApplicationStage.Rejected, IdApplicationRowState.NotApproved)]
	[DataRow(IdCardApplicationStage.RanOutOfTime, IdApplicationRowState.RanOutOfTime)]
	public void Test_01_Map(IdCardApplicationStage Stage, IdApplicationRowState Expected)
	{
		Assert.AreEqual(Expected, IdApplicationRowMapper.Map(Facts(Stage)));
	}

	/// <summary>Review feedback takes priority over confirmations and persists after opening a rejection.</summary>
	[TestMethod]
	public void Test_02_ReviewFeedback()
	{
		IdApplicationFacts Checking = Facts(IdCardApplicationStage.Checking);
		Assert.AreEqual(IdApplicationRowState.InReview, IdApplicationRowMapper.Map(Checking with { ReviewLeavesDetailsOpen = true }));
		Assert.AreEqual(IdApplicationRowState.InReview, IdApplicationRowMapper.Map(Checking with { ConfirmedPeerReviews = 1 }));
		Assert.AreEqual(IdApplicationRowState.NeedsChanges, IdApplicationRowMapper.Map(
			Facts(IdCardApplicationStage.Checking, AsksForChanges: true, LeavesOpen: true, Confirmed: 2)));
		Assert.AreEqual(IdApplicationRowState.NeedsChanges, IdApplicationRowMapper.Map(
			Facts(IdCardApplicationStage.Rejected, AsksForChanges: true, Opened: true)));
	}

	/// <summary>Opening a rejected or timed-out application dismisses the row.</summary>
	[TestMethod]
	public void Test_03_OpenedAfterEnd()
	{
		Assert.AreEqual(IdApplicationRowState.None, IdApplicationRowMapper.Map(Facts(IdCardApplicationStage.Rejected, Opened: true)));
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

	/// <summary>Checks each row's automation key, visibility, warning colour and localized label.</summary>
	/// <param name="State">State of the application row.</param>
	/// <param name="Key">Stable automation key.</param>
	/// <param name="Label">Resource key, or null for a hidden row.</param>
	/// <param name="Warning">Whether the row needs warning styling.</param>
	[TestMethod]
	[DataRow(IdApplicationRowState.None, "none", null, false)]
	[DataRow(IdApplicationRowState.NotSent, "notsent", null, false)]
	[DataRow(IdApplicationRowState.Checking, "checking", "HomeApplicationRowChecking", false)]
	[DataRow(IdApplicationRowState.InReview, "inreview", "HomeApplicationRowInReview", false)]
	[DataRow(IdApplicationRowState.NeedsChanges, "needschanges", "IdCardChipNeedsChanges", true)]
	[DataRow(IdApplicationRowState.NotApproved, "notapproved", "HomeApplicationRowNotApproved", true)]
	[DataRow(IdApplicationRowState.RanOutOfTime, "ranoutoftime", "HomeApplicationRowRanOutOfTime", true)]
	[DataRow(IdApplicationRowState.Finishing, "finishing", "HomeApplicationRowFinishing", false)]
	public void Test_12_RowPresentation(IdApplicationRowState State, string Key, string? Label, bool Warning)
	{
		Assert.AreEqual(Key, IdApplicationRowMapper.KeyOf(State));
		Assert.AreEqual(Label, IdApplicationRowMapper.StatusKeyOf(State));
		Assert.AreEqual(Label is not null, IdApplicationRowMapper.ShowsOnHome(State));
		Assert.AreEqual(Warning, IdApplicationRowMapper.IsWarning(State));

		if (Label is null)
			return;

		foreach (string Code in handKeptLanguages)
		{
			string Value = new AppTranslations(Code)[Label];
			Assert.AreEqual(-1, Value.IndexOfAny(['.', '%', '\u00B7', '\u2014', '\u2013']), $"{Code}: {Label} must be a short label.");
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
}
