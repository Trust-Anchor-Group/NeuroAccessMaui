using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.IdentityCard;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks what the ID card that Your ID and Show my ID share says beyond the plain values of the ID: who verified it, the
/// date of birth, and the nationality.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdentityCardRulesTests
{
	private const string provider = "example.org";

	/// <summary>Only credits the provider for a checked and usable identity.</summary>
	/// <param name="State">The state of the ID.</param>
	/// <param name="Check">Identity check result, treating the user's own ID as checked.</param>
	/// <param name="ProviderName">The name of the provider that verified the ID, if the ID names one.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(IdCardState.Verified, IdCheck.Checked, provider, true)]
	[DataRow(IdCardState.ExpiresSoon, IdCheck.Checked, provider, true)]
	[DataRow(IdCardState.Verified, IdCheck.Checked, null, false)]
	[DataRow(IdCardState.Verified, IdCheck.Checked, "", false)]
	[DataRow(IdCardState.Verified, IdCheck.Checked, "  ", false)]
	public void Test_01_ShowsVerifiedBy(IdCardState State, IdCheck Check, string? ProviderName, bool Expected)
	{
		Assert.AreEqual(Expected, IdentityCardRules.ShowsVerifiedBy(State, Check, ProviderName));
	}

	/// <summary>Never says who verified an ID that was found authentic only before, could not be checked, or may be forged.</summary>
	[TestMethod]
	public void Test_04_ShowsVerifiedBy_NotCheckedNow_False()
	{
		foreach (IdCheck Check in new[] { IdCheck.CheckedEarlier, IdCheck.CouldNotCheck, IdCheck.NotAuthentic })
			Assert.IsFalse(IdentityCardRules.ShowsVerifiedBy(IdCardState.Verified, Check, provider), Check.ToString());
	}

	/// <summary>Never says who verified an ID in a state that can't be used, nor the basic ID, which only confirms a phone number
	/// or an email address.</summary>
	[TestMethod]
	public void Test_05_ShowsVerifiedBy_OtherStates_False()
	{
		foreach (IdCardState State in Enum.GetValues<IdCardState>())
		{
			if (State is IdCardState.Verified or IdCardState.ExpiresSoon)
				continue;

			Assert.IsFalse(IdentityCardRules.ShowsVerifiedBy(State, IdCheck.Checked, provider), State.ToString());
		}
	}

	/// <summary>Reads a date of birth from its day, month and year, with or without leading zeros.</summary>
	[TestMethod]
	public void Test_06_BirthDateOf_Valid()
	{
		Assert.AreEqual(new DateTime(1990, 6, 4), IdentityCardRules.BirthDateOf("4", "6", "1990"));
		Assert.AreEqual(new DateTime(1990, 6, 4), IdentityCardRules.BirthDateOf("04", "06", "1990"));
		Assert.AreEqual(new DateTime(2000, 2, 29), IdentityCardRules.BirthDateOf("29", "2", "2000"));
	}

	/// <summary>Shows no date of birth when a part is missing, is not a number, or the parts make no date.</summary>
	[TestMethod]
	public void Test_07_BirthDateOf_Invalid_Null()
	{
		Assert.IsNull(IdentityCardRules.BirthDateOf(null, "6", "1990"));
		Assert.IsNull(IdentityCardRules.BirthDateOf("4", string.Empty, "1990"));
		Assert.IsNull(IdentityCardRules.BirthDateOf("4", "6", "nineteen"));
		Assert.IsNull(IdentityCardRules.BirthDateOf("31", "2", "1990"));
		Assert.IsNull(IdentityCardRules.BirthDateOf("29", "2", "1900"));
		Assert.IsNull(IdentityCardRules.BirthDateOf("4", "13", "1990"));
		Assert.IsNull(IdentityCardRules.BirthDateOf("0", "6", "1990"));
		Assert.IsNull(IdentityCardRules.BirthDateOf("4", "6", "0"));
		Assert.IsNull(IdentityCardRules.BirthDateOf("4", "6", "10000"));
	}

	/// <summary>Takes the nationality's country code without white space, and none when the ID has none.</summary>
	[TestMethod]
	public void Test_08_NationalityCodeOf()
	{
		Assert.AreEqual("SE", IdentityCardRules.NationalityCodeOf("SE"));
		Assert.AreEqual("SE", IdentityCardRules.NationalityCodeOf(" SE "));
		Assert.IsNull(IdentityCardRules.NationalityCodeOf(null));
		Assert.IsNull(IdentityCardRules.NationalityCodeOf(string.Empty));
		Assert.IsNull(IdentityCardRules.NationalityCodeOf("   "));
	}
}
