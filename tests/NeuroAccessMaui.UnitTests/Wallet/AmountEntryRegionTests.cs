using System.Globalization;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>
/// Checks that amounts are read strictly with the culture the app runs with, where the number format comes from the
/// phone's region and the texts from the app's language.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class AmountEntryRegionTests
{
	/// <summary>Reads amounts as in the United States in a Swedish app on a phone set to the United States.</summary>
	[TestMethod]
	public void Test_01_SwedishApp_RegionUnitedStates()
	{
		CultureInfo Culture = Combined("sv", "en-US");

		AssertValid("1,250.50", Culture, 1250.50m);
		AssertValid("12.50", Culture, 12.50m);
		AssertValid("0.125", Culture, 0.125m, 3);
		AssertStatus("1,25", Culture, AmountStatus.BadFormat);
		AssertStatus("1.250,50", Culture, AmountStatus.BadFormat);
		AssertStatus("1 250,50", Culture, AmountStatus.BadFormat);
		AssertStatus("12,50 kr", Culture, AmountStatus.Invalid);
		Assert.AreEqual("1,250.50", AmountFormat.Format(1250.50m, Culture));
	}

	/// <summary>Reads amounts as in Sweden in an English app on a phone set to Sweden.</summary>
	[TestMethod]
	public void Test_02_EnglishApp_RegionSweden()
	{
		CultureInfo Culture = Combined("en", "sv-SE");

		AssertValid("1 250,50", Culture, 1250.50m);
		AssertValid("1\u00A0250,50", Culture, 1250.50m);
		AssertValid("12,50", Culture, 12.50m);
		AssertValid("0,125", Culture, 0.125m, 3);
		AssertStatus("1.5", Culture, AmountStatus.WrongSeparator);
		AssertStatus("1,250.50", Culture, AmountStatus.WrongSeparator);
		AssertStatus("12.50 EUR", Culture, AmountStatus.Invalid);
	}

	/// <summary>Reads amounts as in Brazil in a Portuguese app on a phone set to Brazil.</summary>
	[TestMethod]
	public void Test_03_PortugueseApp_RegionBrazil()
	{
		CultureInfo Culture = Combined("pt", "pt-BR");

		AssertValid("1.250,50", Culture, 1250.50m);
		AssertValid("12,50", Culture, 12.50m);
		AssertValid("0,125", Culture, 0.125m, 3);
		AssertStatus("1,250.50", Culture, AmountStatus.BadFormat);
		AssertStatus("1.5", Culture, AmountStatus.BadFormat);
		AssertStatus("R$ 12,50", Culture, AmountStatus.Invalid);
	}

	/// <summary>Reads amounts as in Portugal, with spaces between thousands, in a Portuguese app on a phone set to Portugal.</summary>
	[TestMethod]
	public void Test_04_PortugueseApp_RegionPortugal()
	{
		CultureInfo Culture = Combined("pt", "pt-PT");

		AssertValid("1 250,50", Culture, 1250.50m);
		AssertValid("1250,50", Culture, 1250.50m);
		AssertValid("0,125", Culture, 0.125m, 3);
		AssertStatus("1.250,50", Culture, AmountStatus.WrongSeparator);
		AssertStatus("1.5", Culture, AmountStatus.WrongSeparator);
		AssertStatus("12,50 \u20AC", Culture, AmountStatus.Invalid);
	}

	/// <summary>Writes amounts for the field and reads them back the same, in every combination.</summary>
	[TestMethod]
	public void Test_05_RoundTrip()
	{
		foreach ((string Language, string Region) in new[] { ("sv", "en-US"), ("en", "sv-SE"), ("pt", "pt-BR"), ("pt", "pt-PT") })
		{
			CultureInfo Culture = Combined(Language, Region);

			AssertValid(AmountFormat.Format(1250.125m, Culture), Culture, 1250.125m, 3);
			AssertValid(AmountFormat.FormatForEntry(1250.5m, Culture), Culture, 1250.5m);
			Assert.AreEqual("1250.5", AmountEntry.ForCalculator(AmountEntry.FromCalculator("1250.5", Culture), Culture), Culture.Name + " " + Region);
		}
	}

	/// <summary>Builds the culture the app runs with, from the app's language and the phone's region.</summary>
	/// <param name="Language">The app's language.</param>
	/// <param name="Region">The phone's region.</param>
	/// <returns>The culture.</returns>
	private static CultureInfo Combined(string Language, string Region)
	{
		return AppCultureBuilder.Build(CultureInfo.GetCultureInfo(Language), CultureInfo.GetCultureInfo(Region));
	}

	/// <summary>Checks that a text is a valid amount in a culture.</summary>
	/// <param name="Text">The text.</param>
	/// <param name="Culture">The culture.</param>
	/// <param name="Expected">The amount it should be read as.</param>
	/// <param name="MaxDecimals">The number of decimals allowed.</param>
	private static void AssertValid(string Text, CultureInfo Culture, decimal Expected, int MaxDecimals = AmountEntry.DefaultMaxDecimals)
	{
		AmountCheck Check = AmountEntry.Check(Text, Culture, null, MaxDecimals);

		Assert.AreEqual(AmountStatus.Valid, Check.Status, Culture.Name + ": " + Text);
		Assert.AreEqual(Expected, Check.Amount, Culture.Name + ": " + Text);
	}

	/// <summary>Checks what a text is read as in a culture.</summary>
	/// <param name="Text">The text.</param>
	/// <param name="Culture">The culture.</param>
	/// <param name="Expected">What the text should be read as.</param>
	private static void AssertStatus(string Text, CultureInfo Culture, AmountStatus Expected)
	{
		Assert.AreEqual(Expected, AmountEntry.Check(Text, Culture).Status, Culture.Name + ": " + Text);
	}
}
