using System.Globalization;
using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks how a list of options shows: in the page up to five options for one choice and eight for several, and behind a
/// searchable sheet beyond that; and which options a search in the sheet shows.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormListDisplayTests
{
	/// <summary>Shows one choice in the page with five options or fewer, and in a sheet with six or more.</summary>
	[TestMethod]
	public void Test_01_SingleChoice()
	{
		Assert.IsFalse(FormListDisplay.SingleUsesSheet(0));
		Assert.IsFalse(FormListDisplay.SingleUsesSheet(3));
		Assert.IsFalse(FormListDisplay.SingleUsesSheet(5));
		Assert.IsTrue(FormListDisplay.SingleUsesSheet(6));
		Assert.IsTrue(FormListDisplay.SingleUsesSheet(250));
	}

	/// <summary>Shows several choices in the page with eight options or fewer, and in a sheet with nine or more.</summary>
	[TestMethod]
	public void Test_02_MultipleChoice()
	{
		Assert.IsFalse(FormListDisplay.MultipleUsesSheet(5));
		Assert.IsFalse(FormListDisplay.MultipleUsesSheet(6));
		Assert.IsFalse(FormListDisplay.MultipleUsesSheet(8));
		Assert.IsTrue(FormListDisplay.MultipleUsesSheet(9));
	}

	/// <summary>Finds options by any part of their label, ignoring case and accents, and shows all for an empty search.</summary>
	[TestMethod]
	public void Test_03_Search()
	{
		CultureInfo Culture = CultureInfo.GetCultureInfo("sv-SE");

		Assert.IsTrue(FormListDisplay.MatchesLabel("Sweden", null, Culture));
		Assert.IsTrue(FormListDisplay.MatchesLabel("Sweden", "  ", Culture));
		Assert.IsTrue(FormListDisplay.MatchesLabel("Sweden", "wed", Culture));
		Assert.IsTrue(FormListDisplay.MatchesLabel("Sweden", "SWE", Culture));
		Assert.IsTrue(FormListDisplay.MatchesLabel("Curaçao", "curacao", Culture));
		Assert.IsFalse(FormListDisplay.MatchesLabel("Sweden", "Norway", Culture));
	}
}
