using System.Globalization;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UnitTests.Localization;

/// <summary>
/// Checks how a number the user types or pastes is read: strictly as the culture writes numbers, with its separators,
/// its grouping and, where allowed, a sign.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class StrictNumberTests
{
	private static readonly CultureInfo unitedStates = CultureInfo.GetCultureInfo("en-US");
	private static readonly CultureInfo sweden = CultureInfo.GetCultureInfo("sv-SE");

	/// <summary>Reads a minus or plus sign where signs are allowed, as typed or as the culture writes it.</summary>
	[TestMethod]
	public void Test_01_Signs()
	{
		AssertNumber("-12.5", unitedStates, -12.5m, true);
		AssertNumber("+12.5", unitedStates, 12.5m, true);
		AssertNumber("-12,5", sweden, -12.5m, true);
		AssertNumber(sweden.NumberFormat.NegativeSign + "12,5", sweden, -12.5m, true);
		AssertNumber("-1,250.50", unitedStates, -1250.50m, true);
	}

	/// <summary>Refuses a sign where none is allowed, and signs in the wrong place.</summary>
	[TestMethod]
	public void Test_02_MisplacedSigns()
	{
		AssertStatus("-12.5", unitedStates, NumberReadingStatus.Invalid, false);
		AssertStatus("--5", unitedStates, NumberReadingStatus.Invalid, true);
		AssertStatus("5-", unitedStates, NumberReadingStatus.Invalid, true);
		AssertStatus("-", unitedStates, NumberReadingStatus.Invalid, true);
		AssertStatus("1-000", unitedStates, NumberReadingStatus.Invalid, true);
	}

	/// <summary>Counts the decimals as written, zeros at the end included.</summary>
	[TestMethod]
	public void Test_03_Decimals()
	{
		Assert.AreEqual(3, StrictNumber.Read("1,250.125", unitedStates, false).Decimals);
		Assert.AreEqual(2, StrictNumber.Read("12,50", sweden, false).Decimals);
		Assert.AreEqual(0, StrictNumber.Read("500", sweden, false).Decimals);
	}

	/// <summary>Refuses a first group of thousands that starts with zero, which no culture writes, in every culture.</summary>
	[TestMethod]
	public void Test_04_FirstGroupStartingWithZero()
	{
		AssertStatus("0,250", unitedStates, NumberReadingStatus.BadFormat, false);
		AssertStatus("00,250", unitedStates, NumberReadingStatus.BadFormat, false);
		AssertStatus("0 250", sweden, NumberReadingStatus.BadFormat, false);
		AssertStatus("0.250", CultureInfo.GetCultureInfo("pt-BR"), NumberReadingStatus.BadFormat, false);
		AssertStatus("0.250", CultureInfo.GetCultureInfo("es-ES"), NumberReadingStatus.BadFormat, false);
		AssertNumber("0", unitedStates, 0m, false);
		AssertNumber("0.25", unitedStates, 0.25m, false);
		AssertNumber("0,25", sweden, 0.25m, false);
		AssertNumber("10,250", unitedStates, 10250m, false);
	}

	/// <summary>Reads the Indian grouping, three digits and then two, and refuses other grouping there.</summary>
	[TestMethod]
	public void Test_05_IndianGrouping()
	{
		CultureInfo India = CultureInfo.GetCultureInfo("en-IN");

		AssertNumber("1,00,000.50", India, 100000.50m, false);
		AssertNumber("10,00,000", India, 1000000m, false);
		AssertNumber("1,00,00,000", India, 10000000m, false);
		AssertNumber("1,000", India, 1000m, false);
		AssertNumber("100000", India, 100000m, false);
		AssertStatus("1,000,000", India, NumberReadingStatus.BadFormat, false);
		AssertStatus("100,000", India, NumberReadingStatus.BadFormat, false);
	}

	/// <summary>Reads both apostrophes in a culture that groups with an apostrophe, since keyboards type either.</summary>
	[TestMethod]
	public void Test_06_ApostropheGrouping()
	{
		CultureInfo Switzerland = WithGroups(CultureInfo.GetCultureInfo("de-CH"), "\u2019", [3]);

		AssertNumber("1'250.50", Switzerland, 1250.50m, false);
		AssertNumber("1\u2019250.50", Switzerland, 1250.50m, false);
		AssertStatus("1'25", Switzerland, NumberReadingStatus.BadFormat, false);
	}

	/// <summary>Reads group sizes that end in zero, after which the digits aren't grouped, and refuses grouping where none is used.</summary>
	[TestMethod]
	public void Test_07_GroupSizesWithZero()
	{
		CultureInfo OneGroup = WithGroups(unitedStates, ",", [3, 0]);
		CultureInfo NoGroups = WithGroups(unitedStates, ",", [0]);

		AssertNumber("1234,567", OneGroup, 1234567m, false);
		AssertStatus("1,234,567", OneGroup, NumberReadingStatus.BadFormat, false);
		AssertNumber("1250", NoGroups, 1250m, false);
		AssertStatus("1,250", NoGroups, NumberReadingStatus.BadFormat, false);
	}

	/// <summary>Tells empty text, letters and a separator the culture doesn't use apart.</summary>
	[TestMethod]
	public void Test_08_Statuses()
	{
		AssertStatus("   ", unitedStates, NumberReadingStatus.Empty, true);
		AssertStatus(null, unitedStates, NumberReadingStatus.Empty, true);
		AssertStatus("12 EUR", unitedStates, NumberReadingStatus.Invalid, true);
		AssertStatus("1.5", sweden, NumberReadingStatus.WrongSeparator, true);
		AssertStatus("1 250.50", unitedStates, NumberReadingStatus.BadFormat, true);
		AssertStatus("1.2.3", unitedStates, NumberReadingStatus.BadFormat, true);
		AssertStatus(".", unitedStates, NumberReadingStatus.Invalid, true);
	}

	/// <summary>Checks that a text is read as a number.</summary>
	/// <param name="Text">The text.</param>
	/// <param name="Culture">The culture.</param>
	/// <param name="Expected">The number it should be read as.</param>
	/// <param name="AllowSign">If a sign is allowed.</param>
	private static void AssertNumber(string Text, CultureInfo Culture, decimal Expected, bool AllowSign)
	{
		NumberReading Reading = StrictNumber.Read(Text, Culture, AllowSign);

		Assert.AreEqual(NumberReadingStatus.Number, Reading.Status, Culture.Name + ": " + Text);
		Assert.AreEqual(Expected, Reading.Value, Culture.Name + ": " + Text);
	}

	/// <summary>Checks what a text is read as.</summary>
	/// <param name="Text">The text.</param>
	/// <param name="Culture">The culture.</param>
	/// <param name="Expected">What the text should be read as.</param>
	/// <param name="AllowSign">If a sign is allowed.</param>
	private static void AssertStatus(string? Text, CultureInfo Culture, NumberReadingStatus Expected, bool AllowSign)
	{
		Assert.AreEqual(Expected, StrictNumber.Read(Text, Culture, AllowSign).Status, Culture.Name + ": " + Text);
	}

	/// <summary>Makes a copy of a culture that groups digits in another way.</summary>
	/// <param name="Culture">The culture.</param>
	/// <param name="GroupSeparator">The thousands separator.</param>
	/// <param name="GroupSizes">The group sizes.</param>
	/// <returns>The copy.</returns>
	private static CultureInfo WithGroups(CultureInfo Culture, string GroupSeparator, int[] GroupSizes)
	{
		CultureInfo Copy = (CultureInfo)Culture.Clone();
		Copy.NumberFormat.NumberGroupSeparator = GroupSeparator;
		Copy.NumberFormat.NumberGroupSizes = GroupSizes;

		return Copy;
	}
}
