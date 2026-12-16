using NeuroAccessMaui.UI.Pages.Contracts.NewContract;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks what the "needs a fix" banner on Fill in says and which field it shows, and which field the row of details
/// not filled in yet on Read the contract leads back to.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractFillRulesTests
{
	/// <summary>Counts only the fields that need a fix.</summary>
	[TestMethod]
	public void Test_01_CountFixes_OnlyFieldsThatNeedAFix()
	{
		ContractFieldState[] Fields =
		[
			Field("What"),
			Field("Price", NeedsFix: true, IsBlank: true),
			Field("Quantity", NeedsFix: true),
			Field("Total", IsBlank: true)
		];

		Assert.AreEqual(2, ContractFillRules.CountFixes(Fields));
		Assert.AreEqual(0, ContractFillRules.CountFixes([]));
	}

	/// <summary>Hides the banner when nothing needs a fix, even when the text still has blanks.</summary>
	[TestMethod]
	public void Test_02_GetFixTitle_NothingToFix_None()
	{
		Assert.AreEqual(ContractFixTitle.None, ContractFillRules.GetFixTitle([]));
		Assert.AreEqual(ContractFixTitle.None, ContractFillRules.GetFixTitle([Field("What"), Field("Total", IsBlank: true)]));
	}

	/// <summary>Says "1 field needs a fix" for one field, and the plural form for more.</summary>
	[TestMethod]
	public void Test_03_GetFixTitle_CountsFields_OneOrSeveral()
	{
		Assert.AreEqual(ContractFixTitle.OneField, ContractFillRules.GetFixTitle([Field("What"), Field("Price", NeedsFix: true)]));
		Assert.AreEqual(ContractFixTitle.SeveralFields,
			ContractFillRules.GetFixTitle([Field("Price", NeedsFix: true), Field("Quantity", NeedsFix: true)]));
	}

	/// <summary>Counts a file the user still has to choose like any other field that needs a fix.</summary>
	[TestMethod]
	public void Test_04_GetFixTitle_MissingFile_CountsAsField()
	{
		Assert.AreEqual(ContractFixTitle.OneField, ContractFillRules.GetFixTitle([MissingFile("Deed")]));
		Assert.AreEqual(ContractFixTitle.SeveralFields,
			ContractFillRules.GetFixTitle([Field("Price", NeedsFix: true), MissingFile("Deed"), Field("Quantity", NeedsFix: true)]));
	}

	/// <summary>Names the first field that needs a fix, in the contract's order.</summary>
	[TestMethod]
	public void Test_05_FindFixTarget_FirstFieldThatNeedsAFix()
	{
		ContractFieldState[] Fields = [Field("What"), Field("Price", NeedsFix: true), Field("Quantity", NeedsFix: true)];

		Assert.AreEqual(1, ContractFillRules.FindFixTarget(Fields));
	}

	/// <summary>Names a missing file in the contract's order, after an earlier field that needs a fix.</summary>
	[TestMethod]
	public void Test_06_FindFixTarget_MissingFile_InOrder()
	{
		Assert.AreEqual(0, ContractFillRules.FindFixTarget([Field("Price", NeedsFix: true), Field("What"), MissingFile("Deed")]));
		Assert.AreEqual(1, ContractFillRules.FindFixTarget([Field("What"), MissingFile("Deed"), Field("Price", NeedsFix: true)]));
	}

	/// <summary>Names no field when nothing needs a fix.</summary>
	[TestMethod]
	public void Test_07_FindFixTarget_NothingToFix_None()
	{
		Assert.AreEqual(-1, ContractFillRules.FindFixTarget([]));
		Assert.AreEqual(-1, ContractFillRules.FindFixTarget([Field("What"), Field("Total", IsBlank: true)]));
	}

	/// <summary>Leads to the first field in the form's order that the text shows as a blank, not the first blank in the
	/// text.</summary>
	[TestMethod]
	public void Test_08_FindFirstMissing_FirstBlankInFormOrder()
	{
		ContractFieldState[] Fields =
		[
			Field("What"),
			Field("Price", NeedsFix: true, IsBlank: true),
			Field("Date", NeedsFix: true, IsBlank: true)
		];

		Assert.AreEqual(1, ContractFillRules.FindFirstMissing(Fields, Names("Date", "Price", "What")));
	}

	/// <summary>Skips an empty field the text doesn't use, when a later one that the text uses is empty.</summary>
	[TestMethod]
	public void Test_09_FindFirstMissing_SkipsBlanksNotInText()
	{
		ContractFieldState[] Fields =
		[
			Field("Note", IsBlank: true),
			Field("Price", NeedsFix: true, IsBlank: true)
		];

		Assert.AreEqual(1, ContractFillRules.FindFirstMissing(Fields, Names("Price", "Total")));
	}

	/// <summary>Leads to the first empty field when the text's blanks are only values the user doesn't type in, such as a
	/// calculated total.</summary>
	[TestMethod]
	public void Test_10_FindFirstMissing_OnlyCalculatedBlanks_FirstEmptyField()
	{
		ContractFieldState[] Fields =
		[
			Field("What"),
			Field("Price", NeedsFix: true, IsBlank: true)
		];

		Assert.AreEqual(1, ContractFillRules.FindFirstMissing(Fields, Names("What", "Total")));
	}

	/// <summary>Leads to the first field that needs a fix when no field is empty.</summary>
	[TestMethod]
	public void Test_11_FindFirstMissing_NoEmptyField_FirstThatNeedsAFix()
	{
		ContractFieldState[] Fields = [Field("What"), Field("Quantity", NeedsFix: true)];

		Assert.AreEqual(1, ContractFillRules.FindFirstMissing(Fields, Names("What", "Quantity", "Total")));
	}

	/// <summary>Never leads to a value that isn't a blank to fill in, such as one taken from a signer's ID, and leads nowhere
	/// when nothing is missing.</summary>
	[TestMethod]
	public void Test_12_FindFirstMissing_NothingMissing_None()
	{
		ContractFieldState[] Fields = [Field("What"), Field("Buyer.FIRST")];

		Assert.AreEqual(-1, ContractFillRules.FindFirstMissing(Fields, Names("What", "Buyer.FIRST")));
		Assert.AreEqual(-1, ContractFillRules.FindFirstMissing([], Names("Price")));
	}

	/// <summary>Never counts a role reference as missing, empty or not, since it is taken from the signer's ID when they sign.
	/// References that show their labels aren't counted either.</summary>
	[TestMethod]
	public void Test_13_IsBlankToFill_RoleReferenceOrLabels_NotMissing()
	{
		Assert.IsFalse(ContractFillRules.IsBlankToFill(true, false, string.Empty));
		Assert.IsFalse(ContractFillRules.IsBlankToFill(true, false, null));
		Assert.IsFalse(ContractFillRules.IsBlankToFill(false, true, null));
	}

	/// <summary>Counts a value the user fills in, a file included, as missing while it is empty or only spaces.</summary>
	[TestMethod]
	public void Test_14_IsBlankToFill_EmptyValue_Missing()
	{
		Assert.IsTrue(ContractFillRules.IsBlankToFill(false, false, null));
		Assert.IsTrue(ContractFillRules.IsBlankToFill(false, false, "  "));
		Assert.IsTrue(ContractFillRules.IsBlankToFill(false, false, string.Empty));
		Assert.IsFalse(ContractFillRules.IsBlankToFill(false, false, "1 500"));
		Assert.IsFalse(ContractFillRules.IsBlankToFill(false, false, "ReferralNote.xml"));
	}

	private static ContractFieldState Field(string Name, bool NeedsFix = false, bool IsBlank = false)
	{
		return new ContractFieldState(Name, NeedsFix, IsBlank);
	}

	private static ContractFieldState MissingFile(string Name)
	{
		return new ContractFieldState(Name, true, true);
	}

	private static HashSet<string> Names(params string[] Values)
	{
		return new HashSet<string>(Values, StringComparer.Ordinal);
	}
}
