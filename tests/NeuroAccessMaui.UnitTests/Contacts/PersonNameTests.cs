using NeuroAccessMaui.Services.Contacts;

namespace NeuroAccessMaui.UnitTests.Contacts;

/// <summary>Checks how names from an ID are shown: capitals where names have them, and the name a person goes by.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PersonNameTests
{
	/// <summary>Normalizes uniform case while respecting particles, punctuation and mixed case.</summary>
	/// <param name="Value">Name from the identity.</param>
	/// <param name="StartsName">Whether this is the beginning of the displayed name.</param>
	/// <param name="Expected">Display text.</param>
	[TestMethod]
	[DataRow("anna svensson", true, "Anna Svensson")]
	[DataRow(" McDonald ", true, "McDonald")]
	[DataRow("van der Berg", true, "van der Berg")]
	[DataRow("ÅSA ÖBERG", true, "Åsa Öberg")]
	[DataRow("JOSÉ NÚÑEZ", true, "José Núñez")]
	[DataRow("ANNA-LENA", true, "Anna-Lena")]
	[DataRow("O'BRIEN", true, "O'Brien")]
	[DataRow("D’ARTAGNAN", true, "D’Artagnan")]
	[DataRow("VAN BEETHOVEN", true, "Van Beethoven")]
	[DataRow("VAN BEETHOVEN", false, "van Beethoven")]
	[DataRow("DE LA CRUZ", true, "De la Cruz")]
	[DataRow(null, true, "")]
	[DataRow("   ", true, "")]
	[DataRow("王小明", true, "王小明")]
	public void Test_01_Capitalize(string? Value, bool StartsName, string Expected)
	{
		Assert.AreEqual(Expected, PersonName.Capitalize(Value, StartsName));
	}

	/// <summary>Keeps the first given name and the full surname, including particles.</summary>
	/// <param name="FirstName">The first names in the ID, of which the first is used.</param>
	/// <param name="LastNames">The last names in the ID, all of which are used.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("MAXIMILIAM FREDRIK", "BERGGREN", "Maximiliam Berggren")]
	[DataRow("LUDWIG", "VAN BEETHOVEN", "Ludwig van Beethoven")]
	[DataRow("GABRIEL JOSÉ", "GARCÍA MÁRQUEZ", "Gabriel García Márquez")]
	[DataRow("ANNA-LENA MARIA", "SMITH-JONES", "Anna-Lena Smith-Jones")]
	[DataRow("CHER", null, "Cher")]
	[DataRow(null, "VAN GOGH", "Van Gogh")]
	[DataRow(" ", "", "")]
	[DataRow("Jean-Luc", "DeVries", "Jean-Luc DeVries")]
	public void Test_08_Short(string? FirstName, string? LastNames, string Expected)
	{
		Assert.AreEqual(Expected, PersonName.Short(FirstName, LastNames));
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
