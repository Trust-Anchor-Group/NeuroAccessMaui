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

	/// <summary>Says who verified a verified ID that was checked now, as the user's own ID always is.</summary>
	[TestMethod]
	public void Test_01_ShowsVerifiedBy_VerifiedChecked_True()
	{
		Assert.IsTrue(IdentityCardRules.ShowsVerifiedBy(IdCardState.Verified, IdCheck.Checked, provider));
	}

	/// <summary>Says who verified an ID that expires soon, since it can still be used.</summary>
	[TestMethod]
	public void Test_02_ShowsVerifiedBy_ExpiresSoon_True()
	{
		Assert.IsTrue(IdentityCardRules.ShowsVerifiedBy(IdCardState.ExpiresSoon, IdCheck.Checked, provider));
	}

	/// <summary>Says nothing about who verified an ID that names no provider.</summary>
	[TestMethod]
	public void Test_03_ShowsVerifiedBy_NoProvider_False()
	{
		Assert.IsFalse(IdentityCardRules.ShowsVerifiedBy(IdCardState.Verified, IdCheck.Checked, null));
		Assert.IsFalse(IdentityCardRules.ShowsVerifiedBy(IdCardState.Verified, IdCheck.Checked, string.Empty));
		Assert.IsFalse(IdentityCardRules.ShowsVerifiedBy(IdCardState.Verified, IdCheck.Checked, "  "));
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
