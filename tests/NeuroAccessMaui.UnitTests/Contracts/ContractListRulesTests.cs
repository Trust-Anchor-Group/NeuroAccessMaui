using System.Globalization;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks the rules of the list of contracts: groups, counts, chips and days.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractListRulesTests
{
	/// <summary>Lists what needs the user first, then what waits for others, what is active, and what has ended.</summary>
	[TestMethod]
	public void Test_01_GroupOrder_NeedsYouFirst()
	{
		CollectionAssert.AreEqual(
			new[] { ContractListGroup.NeedsAction, ContractListGroup.InProgress, ContractListGroup.Signed, ContractListGroup.Ended },
			ContractListRules.GroupOrder.ToArray());
	}

	/// <summary>Folds contracts with the same name only where nothing waits for the user.</summary>
	[TestMethod]
	public void Test_02_FoldsSimilar_OnlyActiveAndEnded()
	{
		Assert.IsFalse(ContractListRules.FoldsSimilar(ContractListGroup.NeedsAction));
		Assert.IsFalse(ContractListRules.FoldsSimilar(ContractListGroup.InProgress));
		Assert.IsTrue(ContractListRules.FoldsSimilar(ContractListGroup.Signed));
		Assert.IsTrue(ContractListRules.FoldsSimilar(ContractListGroup.Ended));
	}

	/// <summary>Shows only the ended contracts as one row until the user opens them.</summary>
	[TestMethod]
	public void Test_03_IsFoldable_OnlyEnded()
	{
		Assert.IsFalse(ContractListRules.IsFoldable(ContractListGroup.NeedsAction));
		Assert.IsFalse(ContractListRules.IsFoldable(ContractListGroup.InProgress));
		Assert.IsFalse(ContractListRules.IsFoldable(ContractListGroup.Signed));
		Assert.IsTrue(ContractListRules.IsFoldable(ContractListGroup.Ended));
	}

	/// <summary>Counts only the group that needs the user, as the Contracts tab does.</summary>
	[TestMethod]
	public void Test_04_ShowsCount_OnlyNeedsYou()
	{
		Assert.IsTrue(ContractListRules.ShowsCount(ContractListGroup.NeedsAction));
		Assert.IsFalse(ContractListRules.ShowsCount(ContractListGroup.InProgress));
		Assert.IsFalse(ContractListRules.ShowsCount(ContractListGroup.Signed));
		Assert.IsFalse(ContractListRules.ShowsCount(ContractListGroup.Ended));
	}

	/// <summary>Gives every group its own stable key for automation ids.</summary>
	[TestMethod]
	public void Test_05_GroupKey_StableAndDistinct()
	{
		Assert.AreEqual("needsyou", ContractListRules.GroupKey(ContractListGroup.NeedsAction));
		Assert.AreEqual("waiting", ContractListRules.GroupKey(ContractListGroup.InProgress));
		Assert.AreEqual("active", ContractListRules.GroupKey(ContractListGroup.Signed));
		Assert.AreEqual("ended", ContractListRules.GroupKey(ContractListGroup.Ended));
		Assert.AreEqual(ContractListRules.GroupOrder.Count, ContractListRules.GroupOrder.Select(ContractListRules.GroupKey).Distinct(StringComparer.Ordinal).Count());
	}

	/// <summary>Adds the requests to see a contract to the contracts that need the user, and never counts below zero.</summary>
	[TestMethod]
	public void Test_06_NeedsYouCount_SumsContractsAndRequests()
	{
		Assert.AreEqual(0, ContractListRules.NeedsYouCount(0, 0));
		Assert.AreEqual(3, ContractListRules.NeedsYouCount(2, 1));
		Assert.AreEqual(2, ContractListRules.NeedsYouCount(-1, 2));
	}

	/// <summary>Shows no count for nothing, a "+" when more can be loaded, and 99+ above 99.</summary>
	[TestMethod]
	public void Test_07_CountText_FormatsLikeTheTabBar()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.IsNull(ContractListRules.CountText(0, false, Culture));
		Assert.IsNull(ContractListRules.CountText(0, true, Culture));
		Assert.AreEqual("3", ContractListRules.CountText(3, false, Culture));
		Assert.AreEqual("10+", ContractListRules.CountText(10, true, Culture));
		Assert.AreEqual("99", ContractListRules.CountText(99, false, Culture));
		Assert.AreEqual("99+", ContractListRules.CountText(100, false, Culture));
		Assert.AreEqual("99+", ContractListRules.CountText(150, true, Culture));
	}

	/// <summary>Chooses the chip for each contract group and invitation state.</summary>
	/// <param name="Group">The group the contract is listed under.</param>
	/// <param name="IsLoaded">If the contract has been read, so its state is known.</param>
	/// <param name="HasOpenInvitation">If the user is invited to sign and hasn't answered.</param>
	/// <param name="IsDeletedOnServer">If the contract was deleted on the server.</param>
	/// <param name="IsClosed">If the contract's state ended it: withdrawn, failed, rejected or deleted.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(ContractListGroup.NeedsAction, false, true, false, false, ContractChipKind.Invitation)]
	[DataRow(ContractListGroup.NeedsAction, true, true, false, false, ContractChipKind.Invitation)]
	[DataRow(ContractListGroup.NeedsAction, true, false, false, false, ContractChipKind.SignNow)]
	[DataRow(ContractListGroup.InProgress, true, false, false, false, ContractChipKind.State)]
	[DataRow(ContractListGroup.InProgress, false, false, false, false, ContractChipKind.None)]
	[DataRow(ContractListGroup.Signed, true, false, false, false, ContractChipKind.Signed)]
	[DataRow(ContractListGroup.Ended, true, false, true, false, ContractChipKind.Deleted)]
	[DataRow(ContractListGroup.Ended, false, false, true, false, ContractChipKind.Deleted)]
	[DataRow(ContractListGroup.Ended, true, false, false, true, ContractChipKind.State)]
	[DataRow(ContractListGroup.Ended, true, false, false, false, ContractChipKind.Expired)]
	[DataRow(ContractListGroup.Ended, false, false, false, false, ContractChipKind.None)]
	public void Test_08_GetChipKind(ContractListGroup Group, bool IsLoaded, bool HasOpenInvitation, bool IsDeletedOnServer,
		bool IsClosed, ContractChipKind Expected)
	{
		Assert.AreEqual(Expected, ContractListRules.GetChipKind(Group, IsLoaded, HasOpenInvitation, IsDeletedOnServer, IsClosed));
	}

	/// <summary>Tints chips teal for signed, blue for answers, orange while waiting and grey once ended.</summary>
	[TestMethod]
	public void Test_12_ChipTint_ByKindAndGroup()
	{
		Assert.AreEqual(Tint.Teal, ContractListRules.GetChipTint(ContractChipKind.SignNow, ContractListGroup.NeedsAction));
		Assert.AreEqual(Tint.Teal, ContractListRules.GetChipTint(ContractChipKind.Signed, ContractListGroup.Signed));
		Assert.AreEqual(Tint.Blue, ContractListRules.GetChipTint(ContractChipKind.Invitation, ContractListGroup.NeedsAction));
		Assert.AreEqual(Tint.Blue, ContractListRules.GetChipTint(ContractChipKind.Request, ContractListGroup.NeedsAction));
		Assert.AreEqual(Tint.Orange, ContractListRules.GetChipTint(ContractChipKind.State, ContractListGroup.InProgress));
		Assert.AreEqual(Tint.Grey, ContractListRules.GetChipTint(ContractChipKind.State, ContractListGroup.Ended));
		Assert.AreEqual(Tint.Grey, ContractListRules.GetChipTint(ContractChipKind.Expired, ContractListGroup.Ended));
		Assert.AreEqual(Tint.Grey, ContractListRules.GetChipTint(ContractChipKind.Deleted, ContractListGroup.Ended));
	}

	/// <summary>Shows the day and month in the current year, and the full date otherwise.</summary>
	[TestMethod]
	public void Test_13_FormatDay_YearOnlyWhenNotThisYear()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;
		DateTime Today = new(2026, 11, 19);

		Assert.AreEqual(new DateTime(2026, 11, 14).ToString("M", Culture), ContractListRules.FormatDay(new DateTime(2026, 11, 14), Today, Culture));
		Assert.AreEqual(new DateTime(2025, 11, 14).ToString("d", Culture), ContractListRules.FormatDay(new DateTime(2025, 11, 14), Today, Culture));
		Assert.IsFalse(ContractListRules.FormatDay(new DateTime(2026, 11, 14), Today, Culture).Contains("2026", StringComparison.Ordinal));
	}

	/// <summary>Keys contracts with the same name by the one created first, so the key stays as newer ones join, also with lower IDs.</summary>
	[TestMethod]
	public void Test_14_FamilyKey_EarliestCreatedIgnoringEmpty()
	{
		DateTime First = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		DateTime Second = First.AddDays(1);
		DateTime Third = First.AddDays(2);

		Assert.AreEqual("c@x", ContractListRules.FamilyKey([("c@x", First), ("d@x", Second)]));
		Assert.AreEqual("c@x", ContractListRules.FamilyKey([("c@x", First), ("d@x", Second), ("a@x", Third)]));
		Assert.AreEqual("b@x", ContractListRules.FamilyKey([("", First), ("b@x", Second)]));
		Assert.AreEqual("a@x", ContractListRules.FamilyKey([("b@x", First), ("a@x", First)]));
		Assert.AreEqual(string.Empty, ContractListRules.FamilyKey([]));
	}

	/// <summary>Says "1 contract" only for exactly one, and never while more can be loaded.</summary>
	[TestMethod]
	public void Test_15_UsesSingular_OnlyForExactlyOne()
	{
		Assert.IsTrue(ContractListRules.UsesSingular(1, false));
		Assert.IsFalse(ContractListRules.UsesSingular(1, true));
		Assert.IsFalse(ContractListRules.UsesSingular(0, false));
		Assert.IsFalse(ContractListRules.UsesSingular(2, false));
	}
}
