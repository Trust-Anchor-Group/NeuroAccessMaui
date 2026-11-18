using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>Checks the initials avatars show for names.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AvatarInitialsTests
{
	/// <summary>Takes the first letter of each of the first two words, in upper case.</summary>
	[TestMethod]
	public void Test_01_TwoWords_FirstLetters()
	{
		Assert.AreEqual("EB", AvatarInitials.From("Elin Berg"));
		Assert.AreEqual("LP", AvatarInitials.From("lucas pereira andersson"));
	}

	/// <summary>Uses one letter for a single word.</summary>
	[TestMethod]
	public void Test_02_OneWord_OneLetter()
	{
		Assert.AreEqual("M", AvatarInitials.From("Maria"));
	}

	/// <summary>Gives no initials for a missing or blank name, so the avatar shows a person icon.</summary>
	[TestMethod]
	public void Test_03_MissingName_Empty()
	{
		Assert.AreEqual(string.Empty, AvatarInitials.From(null));
		Assert.AreEqual(string.Empty, AvatarInitials.From("   "));
		Assert.AreEqual(string.Empty, AvatarInitials.From("- ( )"));
	}

	/// <summary>Skips punctuation and extra white space before a word's first letter or digit.</summary>
	[TestMethod]
	public void Test_04_Punctuation_Skipped()
	{
		Assert.AreEqual("AW", AvatarInitials.From("  Anna\t(work) "));
		Assert.AreEqual("J2", AvatarInitials.From("Johan \"2nd\""));
	}

	/// <summary>Keeps letters with accents and letters outside the basic plane whole.</summary>
	[TestMethod]
	public void Test_05_Unicode_KeptWhole()
	{
		Assert.AreEqual("ÅÖ", AvatarInitials.From("åsa öberg"));
		Assert.AreEqual("ÉL", AvatarInitials.From("émile Lund"));
		Assert.AreEqual("\U0001D49CB", AvatarInitials.From("\U0001D49Cda Berg"));
	}
}
