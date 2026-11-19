using System.Globalization;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UnitTests.Localization;

/// <summary>
/// Checks the culture the app runs with: the app's language for texts, dates and sorting, and the number format of the
/// phone's region.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class AppCultureBuilderTests
{
	private static readonly CultureInfo swedish = CultureInfo.GetCultureInfo("sv");
	private static readonly CultureInfo english = CultureInfo.GetCultureInfo("en");
	private static readonly CultureInfo portuguese = CultureInfo.GetCultureInfo("pt");

	/// <summary>Writes numbers as in the United States for a Swedish app, and keeps Swedish for the rest.</summary>
	[TestMethod]
	public void Test_01_SwedishApp_RegionUnitedStates()
	{
		CultureInfo Culture = AppCultureBuilder.Build(swedish, CultureInfo.GetCultureInfo("en-US"));

		Assert.AreEqual("sv", Culture.Name);
		Assert.AreEqual(".", Culture.NumberFormat.NumberDecimalSeparator);
		Assert.AreEqual(",", Culture.NumberFormat.NumberGroupSeparator);
		Assert.AreEqual("1,250.50", 1250.50m.ToString("#,##0.00", Culture));
		AssertLanguageKept(swedish, Culture);
	}

	/// <summary>Writes numbers as in Sweden for an English app, and keeps English for the rest.</summary>
	[TestMethod]
	public void Test_02_EnglishApp_RegionSweden()
	{
		CultureInfo Culture = AppCultureBuilder.Build(english, CultureInfo.GetCultureInfo("sv-SE"));

		Assert.AreEqual("en", Culture.Name);
		Assert.AreEqual(",", Culture.NumberFormat.NumberDecimalSeparator);
		Assert.IsTrue(IsSpace(Culture.NumberFormat.NumberGroupSeparator));
		AssertLanguageKept(english, Culture);
	}

	/// <summary>Writes numbers as in Brazil for a Portuguese app on a phone set to Brazil.</summary>
	[TestMethod]
	public void Test_03_PortugueseApp_RegionBrazil()
	{
		CultureInfo Culture = AppCultureBuilder.Build(portuguese, CultureInfo.GetCultureInfo("pt-BR"));

		Assert.AreEqual("pt", Culture.Name);
		Assert.AreEqual(",", Culture.NumberFormat.NumberDecimalSeparator);
		Assert.AreEqual(".", Culture.NumberFormat.NumberGroupSeparator);
		AssertLanguageKept(portuguese, Culture);
	}

	/// <summary>Writes numbers as in Portugal, with a space between thousands, for a Portuguese app on a phone set to Portugal.</summary>
	[TestMethod]
	public void Test_04_PortugueseApp_RegionPortugal()
	{
		CultureInfo Culture = AppCultureBuilder.Build(portuguese, CultureInfo.GetCultureInfo("pt-PT"));

		Assert.AreEqual("pt", Culture.Name);
		Assert.AreEqual(",", Culture.NumberFormat.NumberDecimalSeparator);
		Assert.IsTrue(IsSpace(Culture.NumberFormat.NumberGroupSeparator));
		AssertLanguageKept(portuguese, Culture);
	}

	/// <summary>Keeps the language's own number format when the region isn't known.</summary>
	[TestMethod]
	public void Test_05_UnknownRegion_LanguageNumbers()
	{
		CultureInfo Culture = AppCultureBuilder.Build(swedish, null);

		Assert.AreEqual("sv", Culture.Name);
		Assert.AreEqual(swedish.NumberFormat.NumberDecimalSeparator, Culture.NumberFormat.NumberDecimalSeparator);
		Assert.AreEqual(swedish.NumberFormat.NumberGroupSeparator, Culture.NumberFormat.NumberGroupSeparator);
	}

	/// <summary>Gives a culture nobody can change by mistake, and leaves the cultures it was built from as they were.</summary>
	[TestMethod]
	public void Test_06_ReadOnly_InputsUnchanged()
	{
		CultureInfo Region = CultureInfo.GetCultureInfo("en-US");
		CultureInfo Culture = AppCultureBuilder.Build(swedish, Region);

		Assert.IsTrue(Culture.IsReadOnly);
		Assert.IsTrue(Culture.NumberFormat.IsReadOnly);
		Assert.AreEqual(",", swedish.NumberFormat.NumberDecimalSeparator);
		Assert.AreEqual(".", Region.NumberFormat.NumberDecimalSeparator);
	}

	/// <summary>Reads the platform's locale names, with underscores, extensions and Apple's region suffix.</summary>
	[TestMethod]
	public void Test_07_RegionCulture_PlatformNames()
	{
		Assert.AreEqual("en-US", AppCultureBuilder.RegionCulture(new RegionFormat("en_US", null, null))?.Name);
		Assert.AreEqual("sv-SE", AppCultureBuilder.RegionCulture(new RegionFormat("sv-SE-u-fw-mon", null, null))?.Name);
		Assert.AreEqual("en-SE", AppCultureBuilder.RegionCulture(new RegionFormat("en_SE@rg=sezzzz", null, null))?.Name);
		Assert.AreEqual(",", AppCultureBuilder.RegionCulture(new RegionFormat("en-SE", null, null))?.NumberFormat.NumberDecimalSeparator);
	}

	/// <summary>Gives no region when the platform reports none.</summary>
	[TestMethod]
	public void Test_08_RegionCulture_Unknown()
	{
		Assert.IsNull(AppCultureBuilder.RegionCulture(null));
		Assert.IsNull(AppCultureBuilder.RegionCulture(new RegionFormat(null, ".", ",")));
		Assert.IsNull(AppCultureBuilder.RegionCulture(new RegionFormat("  ", ".", ",")));
	}

	/// <summary>Uses the platform's own separators, such as a number format the user picked in the phone's settings.</summary>
	[TestMethod]
	public void Test_09_RegionCulture_PlatformSeparators()
	{
		CultureInfo? Region = AppCultureBuilder.RegionCulture(new RegionFormat("sv-SE", ".", ","));

		Assert.IsNotNull(Region);
		Assert.AreEqual(".", Region.NumberFormat.NumberDecimalSeparator);
		Assert.AreEqual(",", Region.NumberFormat.NumberGroupSeparator);
		Assert.IsTrue(Region.IsReadOnly);
		Assert.AreEqual(",", CultureInfo.GetCultureInfo("sv-SE").NumberFormat.NumberDecimalSeparator);
	}

	/// <summary>Ignores platform separators that would make the decimal and thousands separators the same.</summary>
	[TestMethod]
	public void Test_10_RegionCulture_ConflictingSeparatorsIgnored()
	{
		CultureInfo? Region = AppCultureBuilder.RegionCulture(new RegionFormat("en-US", ",", null));

		Assert.IsNotNull(Region);
		Assert.AreEqual(".", Region.NumberFormat.NumberDecimalSeparator);
		Assert.AreEqual(",", Region.NumberFormat.NumberGroupSeparator);
	}

	/// <summary>Tells when the region's number format changed, so the app applies it again only then.</summary>
	[TestMethod]
	public void Test_11_SameNumberFormat()
	{
		NumberFormatInfo UnitedStates = CultureInfo.GetCultureInfo("en-US").NumberFormat;

		Assert.IsTrue(AppCultureBuilder.SameNumberFormat(UnitedStates, CultureInfo.GetCultureInfo("en-GB").NumberFormat));
		Assert.IsFalse(AppCultureBuilder.SameNumberFormat(UnitedStates, CultureInfo.GetCultureInfo("sv-SE").NumberFormat));
		Assert.IsTrue(AppCultureBuilder.SameNumberFormat(UnitedStates,
			AppCultureBuilder.Build(swedish, CultureInfo.GetCultureInfo("en-US")).NumberFormat));
	}

	/// <summary>Checks that a built culture keeps the language's dates, calendar, sorting and writing direction.</summary>
	/// <param name="Language">The app's language.</param>
	/// <param name="Culture">The built culture.</param>
	private static void AssertLanguageKept(CultureInfo Language, CultureInfo Culture)
	{
		Assert.AreEqual(Language.DateTimeFormat.ShortDatePattern, Culture.DateTimeFormat.ShortDatePattern);
		Assert.AreEqual(Language.DateTimeFormat.GetMonthName(1), Culture.DateTimeFormat.GetMonthName(1));
		Assert.AreEqual(Language.CompareInfo.Name, Culture.CompareInfo.Name);
		Assert.AreEqual(Language.TextInfo.IsRightToLeft, Culture.TextInfo.IsRightToLeft);
		Assert.AreEqual(Language.Parent.Name, Culture.Parent.Name);
	}

	/// <summary>If a separator is a space of some kind, as regions that group thousands with spaces use.</summary>
	/// <param name="Separator">The separator.</param>
	/// <returns>True for a single space character.</returns>
	private static bool IsSpace(string Separator)
	{
		return Separator.Length == 1 && char.IsWhiteSpace(Separator[0]);
	}
}
