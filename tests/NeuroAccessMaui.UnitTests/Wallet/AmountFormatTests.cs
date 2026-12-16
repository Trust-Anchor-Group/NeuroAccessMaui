using System.Globalization;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks how the wallet writes amounts of money.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AmountFormatTests
{
	/// <summary>Writes grouped thousands and two decimals, and more decimals only when the amount has them.</summary>
	[TestMethod]
	public void Test_01_Format_TwoDecimalsOrMore()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("1,250.00", AmountFormat.Format(1250m, Culture));
		Assert.AreEqual("0.125", AmountFormat.Format(0.125m, Culture));
		Assert.AreEqual("45.00", AmountFormat.Format(-45m, Culture));
	}

	/// <summary>Writes the currency after the amount, and leaves it out when it is unknown.</summary>
	[TestMethod]
	public void Test_02_FormatWithCurrency()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("165.00 TST", AmountFormat.FormatWithCurrency(165m, "TST", Culture));
		Assert.AreEqual("165.00", AmountFormat.FormatWithCurrency(165m, null, Culture));
		Assert.AreEqual("165.00", AmountFormat.FormatWithCurrency(165m, string.Empty, Culture));
	}

	/// <summary>Writes money in with a plus and money out with a minus, so they are told apart without colour.</summary>
	[TestMethod]
	public void Test_03_FormatSigned()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("+250.00", AmountFormat.FormatSigned(250m, Culture));
		Assert.AreEqual("-45.00", AmountFormat.FormatSigned(-45m, Culture));
		Assert.AreEqual("0.00", AmountFormat.FormatSigned(0m, Culture));
	}

	/// <summary>Uses the separators and signs of the phone's language.</summary>
	[TestMethod]
	public void Test_04_Format_Culture()
	{
		CultureInfo Culture = CultureInfo.GetCultureInfo("sv-SE");
		NumberFormatInfo Numbers = Culture.NumberFormat;

		Assert.AreEqual("1" + Numbers.NumberGroupSeparator + "250" + Numbers.NumberDecimalSeparator + "50",
			AmountFormat.Format(1250.5m, Culture));
		Assert.AreEqual(Numbers.NegativeSign + "45" + Numbers.NumberDecimalSeparator + "00",
			AmountFormat.FormatSigned(-45m, Culture));
	}
}
