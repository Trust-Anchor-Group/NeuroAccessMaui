using NeuroAccessMaui.Services.Contacts;

namespace NeuroAccessMaui.UnitTests.Contacts;

/// <summary>Checks how names from an ID are shown: capitals where names have them, and the name a person goes by.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PersonNameTests
{
	/// <summary>Writes a name in capitals with a capital at the start of each word.</summary>
	[TestMethod]
	public void Test_01_Capitalize_AllCapitals_TitleCase()
	{
		Assert.AreEqual("Maximiliam Fredrik", PersonName.Capitalize("MAXIMILIAM FREDRIK"));
	}

	/// <summary>Writes a name in small letters with a capital at the start of each word.</summary>
	[TestMethod]
	public void Test_02_Capitalize_AllSmall_TitleCase()
	{
		Assert.AreEqual("Anna Svensson", PersonName.Capitalize("anna svensson"));
	}

	/// <summary>Leaves a name with both capitals and small letters as it was written, only trimmed.</summary>
	[TestMethod]
	public void Test_03_Capitalize_MixedCase_Unchanged()
	{
		Assert.AreEqual("McDonald", PersonName.Capitalize(" McDonald "));
		Assert.AreEqual("van der Berg", PersonName.Capitalize("van der Berg"));
		Assert.AreEqual("DeAndre", PersonName.Capitalize("DeAndre"));
	}

	/// <summary>Handles Swedish, Nordic and accented letters.</summary>
	[TestMethod]
	public void Test_04_Capitalize_NordicAndAccented_TitleCase()
	{
		Assert.AreEqual("Åsa Öberg", PersonName.Capitalize("ÅSA ÖBERG"));
		Assert.AreEqual("Ægir Ørsted", PersonName.Capitalize("ÆGIR ØRSTED"));
		Assert.AreEqual("José Núñez", PersonName.Capitalize("JOSÉ NÚÑEZ"));
		Assert.AreEqual("Ängel", PersonName.Capitalize("ängel"));
	}

	/// <summary>Starts each part of a name joined by a hyphen or an apostrophe with a capital.</summary>
	[TestMethod]
	public void Test_05_Capitalize_HyphenAndApostrophe_EachPart()
	{
		Assert.AreEqual("Anna-Lena", PersonName.Capitalize("ANNA-LENA"));
		Assert.AreEqual("O'Brien", PersonName.Capitalize("O'BRIEN"));
		Assert.AreEqual("D’Artagnan", PersonName.Capitalize("D’ARTAGNAN"));
	}

	/// <summary>Keeps small words such as "van" in small letters, except at the start of the shown name.</summary>
	[TestMethod]
	public void Test_06_Capitalize_Particles_SmallUnlessFirst()
	{
		Assert.AreEqual("Van Beethoven", PersonName.Capitalize("VAN BEETHOVEN"));
		Assert.AreEqual("van Beethoven", PersonName.Capitalize("VAN BEETHOVEN", false));
		Assert.AreEqual("De la Cruz", PersonName.Capitalize("DE LA CRUZ"));
		Assert.AreEqual("af Klint", PersonName.Capitalize("AF KLINT", false));
	}

	/// <summary>Gives nothing for no name, and keeps a name without letters that have a case.</summary>
	[TestMethod]
	public void Test_07_Capitalize_EmptyOrUncased_AsIs()
	{
		Assert.AreEqual(string.Empty, PersonName.Capitalize(null));
		Assert.AreEqual(string.Empty, PersonName.Capitalize("   "));
		Assert.AreEqual("王小明", PersonName.Capitalize("王小明"));
		Assert.AreEqual("12", PersonName.Capitalize(" 12 "));
	}

	/// <summary>Shows the first given name and the last names, without the other given names.</summary>
	[TestMethod]
	public void Test_08_Short_FirstAndLast_NoMiddle()
	{
		Assert.AreEqual("Maximiliam Berggren", PersonName.Short("MAXIMILIAM FREDRIK", "BERGGREN"));
	}

	/// <summary>Keeps every last name, double last names and particles included.</summary>
	[TestMethod]
	public void Test_09_Short_DoubleLastNamesAndParticles_AllKept()
	{
		Assert.AreEqual("Ludwig van Beethoven", PersonName.Short("LUDWIG", "VAN BEETHOVEN"));
		Assert.AreEqual("Gabriel García Márquez", PersonName.Short("GABRIEL JOSÉ", "GARCÍA MÁRQUEZ"));
		Assert.AreEqual("Anna-Lena Smith-Jones", PersonName.Short("ANNA-LENA MARIA", "SMITH-JONES"));
	}

	/// <summary>Shows the one name there is when the ID has only a first name or only last names.</summary>
	[TestMethod]
	public void Test_10_Short_SingleName_ThatName()
	{
		Assert.AreEqual("Cher", PersonName.Short("CHER", null));
		Assert.AreEqual("Van Gogh", PersonName.Short(null, "VAN GOGH"));
		Assert.AreEqual(string.Empty, PersonName.Short(" ", ""));
	}

	/// <summary>Leaves names that are written with both capitals and small letters as they are.</summary>
	[TestMethod]
	public void Test_11_Short_MixedCase_Unchanged()
	{
		Assert.AreEqual("Maximiliam Berggren", PersonName.Short("Maximiliam Fredrik", "Berggren"));
		Assert.AreEqual("Jean-Luc DeVries", PersonName.Short("Jean-Luc", "DeVries"));
	}

	/// <summary>Shows the whole name, with every given, middle and last name, with capitals where names have them.</summary>
	[TestMethod]
	public void Test_12_Full_AllNames_Capitalized()
	{
		Assert.AreEqual("Maximiliam Fredrik Berggren", PersonName.Full("MAXIMILIAM FREDRIK", null, "BERGGREN"));
		Assert.AreEqual("Anna Maria van der Berg", PersonName.Full("ANNA", "MARIA", "VAN DER BERG"));
		Assert.AreEqual(string.Empty, PersonName.Full(null, " ", null));
	}

	/// <summary>Gives the first given name only, with capitals where names have them.</summary>
	[TestMethod]
	public void Test_13_FirstGiven_FirstWord()
	{
		Assert.AreEqual("Maximiliam", PersonName.FirstGiven("MAXIMILIAM FREDRIK"));
		Assert.AreEqual("Anna-Lena", PersonName.FirstGiven("anna-lena maria"));
		Assert.AreEqual(string.Empty, PersonName.FirstGiven(null));
	}
}
