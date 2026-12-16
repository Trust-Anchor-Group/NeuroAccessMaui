using System.Globalization;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>
/// Checks how the wallet reads an amount the user types or pastes: strictly in the phone's language, refusing text that
/// doesn't fit it instead of reading it another way.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class AmountEntryTests
{
	private static readonly CultureInfo english = CultureInfo.GetCultureInfo("en");
	private static readonly CultureInfo swedish = CultureInfo.GetCultureInfo("sv");
	private static readonly CultureInfo spanish = CultureInfo.GetCultureInfo("es");
	private static readonly CultureInfo portuguese = CultureInfo.GetCultureInfo("pt");

	/// <summary>Treats an empty field as not filled in yet, which is not a problem to show.</summary>
	[TestMethod]
	public void Test_01_EmptyText_EmptyWithoutProblem()
	{
		foreach (CultureInfo Culture in new[] { english, swedish, spanish, portuguese })
		{
			foreach (string? Text in new[] { null, string.Empty, "   " })
			{
				AmountCheck Check = AmountEntry.Check(Text, Culture);

				Assert.AreEqual(AmountStatus.Empty, Check.Status);
				Assert.IsFalse(Check.IsValid);
				Assert.IsFalse(Check.HasProblem);
			}
		}
	}

	/// <summary>Reads English amounts with no, two and three decimals, written with a point.</summary>
	[TestMethod]
	public void Test_02_English_Decimals()
	{
		AssertValid("500", english, 500m);
		AssertValid("12.50", english, 12.50m);
		AssertValid("12.5", english, 12.5m);
		AssertValid("0.125", english, 0.125m, 3);
		AssertStatus("0.125", english, AmountStatus.TooManyDecimals);
	}

	/// <summary>Reads English thousands separators only where they group the digits by three.</summary>
	[TestMethod]
	public void Test_03_English_ThousandsSeparators()
	{
		AssertValid("1,250.50", english, 1250.50m);
		AssertValid("1250.50", english, 1250.50m);
		AssertValid("1,250,000", english, 1250000m);
		AssertValid("1,250.125", english, 1250.125m, 3);
		AssertStatus("1,25", english, AmountStatus.BadFormat);
		AssertStatus("12,50", english, AmountStatus.BadFormat);
		AssertStatus("1,2500", english, AmountStatus.BadFormat);
		AssertStatus(",250", english, AmountStatus.BadFormat);
	}

	/// <summary>Refuses an English amount with the separators the wrong way round, or two decimal separators.</summary>
	[TestMethod]
	public void Test_04_English_BothSeparators()
	{
		AssertStatus("1.250,50", english, AmountStatus.BadFormat);
		AssertStatus("1.250.50", english, AmountStatus.BadFormat);
		AssertStatus("1,250.50.5", english, AmountStatus.BadFormat);
	}

	/// <summary>Refuses Swedish spaces in an English amount, rather than reading them away.</summary>
	[TestMethod]
	public void Test_05_English_OtherLanguagesSeparators()
	{
		AssertStatus("1 250,50", english, AmountStatus.BadFormat);
		AssertStatus("1\u00A0250.50", english, AmountStatus.BadFormat);
		AssertStatus("1'250.50", english, AmountStatus.BadFormat);
	}

	/// <summary>Reads Swedish amounts with no, two and three decimals, written with a comma.</summary>
	[TestMethod]
	public void Test_06_Swedish_Decimals()
	{
		AssertValid("500", swedish, 500m);
		AssertValid("12,50", swedish, 12.50m);
		AssertValid("0,125", swedish, 0.125m, 3);
		AssertStatus("0,125", swedish, AmountStatus.TooManyDecimals);
	}

	/// <summary>Reads a normal space, a no-break space and a narrow no-break space as the Swedish thousands separator.</summary>
	[TestMethod]
	public void Test_07_Swedish_ThousandsSeparators()
	{
		AssertValid("1 250,50", swedish, 1250.50m);
		AssertValid("1\u00A0250,50", swedish, 1250.50m);
		AssertValid("1\u202F250,50", swedish, 1250.50m);
		AssertValid("1 250 000", swedish, 1250000m);
		AssertValid("1 250,125", swedish, 1250.125m, 3);
		AssertValid("1250,50", swedish, 1250.50m);
		AssertStatus("1 25", swedish, AmountStatus.BadFormat);
		AssertStatus("12 50", swedish, AmountStatus.BadFormat);
	}

	/// <summary>Refuses a point in a Swedish amount, with its own status so the user can be told to use a comma.</summary>
	[TestMethod]
	public void Test_08_Swedish_PointRefused()
	{
		AssertStatus("1.5", swedish, AmountStatus.WrongSeparator);
		AssertStatus("1,250.50", swedish, AmountStatus.WrongSeparator);
		AssertStatus("1.250,50", swedish, AmountStatus.WrongSeparator);
	}

	/// <summary>Reads Spanish amounts, with a point between thousands and a comma before the decimals.</summary>
	[TestMethod]
	public void Test_09_Spanish_Amounts()
	{
		AssertValid("500", spanish, 500m);
		AssertValid("12,50", spanish, 12.50m);
		AssertValid("0,125", spanish, 0.125m, 3);
		AssertStatus("0,125", spanish, AmountStatus.TooManyDecimals);
		AssertValid("1.250,50", spanish, 1250.50m);
		AssertValid("1250,50", spanish, 1250.50m);
		AssertValid("1.250.000", spanish, 1250000m);
	}

	/// <summary>Refuses English and Swedish ways of writing in a Spanish amount, rather than reading them another way.</summary>
	[TestMethod]
	public void Test_10_Spanish_OtherLanguagesSeparators()
	{
		AssertStatus("1,250.50", spanish, AmountStatus.BadFormat);
		AssertStatus("1.5", spanish, AmountStatus.BadFormat);
		AssertStatus("12.50", spanish, AmountStatus.BadFormat);
		AssertStatus("1 250,50", spanish, AmountStatus.BadFormat);
	}

	/// <summary>Reads Portuguese amounts, with a point between thousands and a comma before the decimals.</summary>
	[TestMethod]
	public void Test_11_Portuguese_Amounts()
	{
		AssertValid("500", portuguese, 500m);
		AssertValid("12,50", portuguese, 12.50m);
		AssertValid("0,125", portuguese, 0.125m, 3);
		AssertStatus("0,125", portuguese, AmountStatus.TooManyDecimals);
		AssertValid("1.250,50", portuguese, 1250.50m);
		AssertValid("1.250.000", portuguese, 1250000m);
	}

	/// <summary>Refuses English and Swedish ways of writing in a Portuguese amount.</summary>
	[TestMethod]
	public void Test_12_Portuguese_OtherLanguagesSeparators()
	{
		AssertStatus("1,250.50", portuguese, AmountStatus.BadFormat);
		AssertStatus("1.5", portuguese, AmountStatus.BadFormat);
		AssertStatus("1 250,50", portuguese, AmountStatus.BadFormat);
	}

	/// <summary>Trims pasted text, and refuses letters, currency signs and other symbols.</summary>
	[TestMethod]
	public void Test_13_PastedText()
	{
		AssertValid("  12.50 \n", english, 12.50m);
		AssertValid("\t1 250,50 ", swedish, 1250.50m);
		AssertStatus("12.50 EUR", english, AmountStatus.Invalid);
		AssertStatus("\u20AC12.50", english, AmountStatus.Invalid);
		AssertStatus("$1,250.50", english, AmountStatus.Invalid);
		AssertStatus("12,50 kr", swedish, AmountStatus.Invalid);
		AssertStatus("1.250,50 \u20AC", spanish, AmountStatus.Invalid);
		AssertStatus("R$ 1.250,50", portuguese, AmountStatus.Invalid);
		AssertStatus("-5", english, AmountStatus.Invalid);
		AssertStatus("1e3", english, AmountStatus.Invalid);
		AssertStatus("abc", swedish, AmountStatus.Invalid);
		AssertStatus("12 50", english, AmountStatus.BadFormat);
	}

	/// <summary>Says a zero amount must be above zero, in every language.</summary>
	[TestMethod]
	public void Test_14_Zero_NotPositive()
	{
		AssertStatus("0", english, AmountStatus.NotPositive);
		AssertStatus("0.00", english, AmountStatus.NotPositive);
		AssertStatus("0,00", swedish, AmountStatus.NotPositive);
		AssertStatus("0,00", spanish, AmountStatus.NotPositive);
		AssertStatus("0,00", portuguese, AmountStatus.NotPositive);
	}

	/// <summary>Allows at most the amount available, read in the phone's language.</summary>
	[TestMethod]
	public void Test_15_Available_Limit()
	{
		Assert.AreEqual(AmountStatus.Valid, AmountEntry.Check("1,250.50", english, 1250.50m).Status);
		Assert.AreEqual(AmountStatus.MoreThanAvailable, AmountEntry.Check("1,250.51", english, 1250.50m).Status);
		Assert.AreEqual(AmountStatus.MoreThanAvailable, AmountEntry.Check("1 250,51", swedish, 1250.50m).Status);
	}

	/// <summary>Says an amount is too large only when it is otherwise valid.</summary>
	[TestMethod]
	public void Test_16_ProblemsBeforeLimit()
	{
		Assert.AreEqual(AmountStatus.Invalid, AmountEntry.Check("x", english, 0m).Status);
		Assert.AreEqual(AmountStatus.NotPositive, AmountEntry.Check("0", english, 0m).Status);
		Assert.AreEqual(AmountStatus.TooManyDecimals, AmountEntry.Check("5000.001", english, 1m).Status);
		Assert.AreEqual(AmountStatus.WrongSeparator, AmountEntry.Check("5000.5", swedish, 1m).Status);
	}

	/// <summary>Allows as many decimals as the known amounts have, and two when they have fewer.</summary>
	[TestMethod]
	public void Test_17_DecimalsFor_KnownAmounts()
	{
		Assert.AreEqual(2, AmountEntry.DecimalsFor());
		Assert.AreEqual(2, AmountEntry.DecimalsFor(1250m, 12.5m));
		Assert.AreEqual(3, AmountEntry.DecimalsFor(1250m, 0.125m));
		Assert.AreEqual(2, AmountEntry.DecimalsFor(1250.000m));
	}

	/// <summary>Counts decimals without the zeros at the end.</summary>
	[TestMethod]
	public void Test_18_DecimalsOf()
	{
		Assert.AreEqual(0, AmountEntry.DecimalsOf(1250m));
		Assert.AreEqual(0, AmountEntry.DecimalsOf(1250.00m));
		Assert.AreEqual(1, AmountEntry.DecimalsOf(12.50m));
		Assert.AreEqual(3, AmountEntry.DecimalsOf(-0.125m));
	}

	/// <summary>
	/// Never reads "1,250" as 1.25 in English, also when the balance has three decimals and an amount like 1.250 would be
	/// allowed.
	/// </summary>
	[TestMethod]
	public void Test_19_ThreeDecimalBalance_GroupNotReadAsDecimals()
	{
		int MaxDecimals = AmountEntry.DecimalsFor(1250.125m);

		AssertValid("1,250", english, 1250m, MaxDecimals);
		AssertValid("1.250", english, 1.25m, MaxDecimals);
		AssertValid("1 250", swedish, 1250m, MaxDecimals);
		AssertValid("1,250", swedish, 1.25m, MaxDecimals);
	}

	/// <summary>Gives the calculator the amount with a point, and puts its result back in the phone's language.</summary>
	[TestMethod]
	public void Test_20_Calculator()
	{
		Assert.AreEqual("1250.50", AmountEntry.ForCalculator("1 250,50", swedish));
		Assert.AreEqual("1250.50", AmountEntry.ForCalculator("1,250.50", english));
		Assert.AreEqual(string.Empty, AmountEntry.ForCalculator("1.5", swedish));
		Assert.AreEqual(string.Empty, AmountEntry.ForCalculator(null, english));

		Assert.AreEqual("1250,5", AmountEntry.FromCalculator("1250.5", swedish));
		Assert.AreEqual("1250.5", AmountEntry.FromCalculator("1250.5", english));
		Assert.AreEqual("0,125", AmountEntry.FromCalculator("0.125", portuguese));
		Assert.AreEqual(string.Empty, AmountEntry.FromCalculator(" ", english));
		Assert.AreEqual("Error", AmountEntry.FromCalculator("Error", english));
	}

	/// <summary>
	/// Refuses an amount whose first group of thousands starts with zero, which no language writes and which someone used to
	/// the other separators means as a decimal amount.
	/// </summary>
	[TestMethod]
	public void Test_21_FirstGroupStartingWithZero_Refused()
	{
		AssertStatus("0,250", english, AmountStatus.BadFormat);
		AssertStatus("0.250", portuguese, AmountStatus.BadFormat);
		AssertStatus("0.250", spanish, AmountStatus.BadFormat);
		AssertStatus("0 250", swedish, AmountStatus.BadFormat);
		AssertValid("0.25", english, 0.25m);
		AssertValid("0,25", swedish, 0.25m);
	}

	/// <summary>Reads amounts grouped as in India, three digits and then two, as the wallet also writes them there.</summary>
	[TestMethod]
	public void Test_22_IndianGrouping()
	{
		CultureInfo India = CultureInfo.GetCultureInfo("en-IN");
		string Written = AmountFormat.Format(100000m, India);

		Assert.AreEqual("1,00,000.00", Written);
		AssertValid(Written, India, 100000m);
		AssertValid("10,00,000.50", India, 1000000.50m);
		AssertStatus("1,000,000.00", India, AmountStatus.BadFormat);
	}

	/// <summary>Checks that a text is a valid amount in a language.</summary>
	/// <param name="Text">The text.</param>
	/// <param name="Culture">The language.</param>
	/// <param name="Expected">The amount it should be read as.</param>
	/// <param name="MaxDecimals">The number of decimals allowed.</param>
	private static void AssertValid(string Text, CultureInfo Culture, decimal Expected, int MaxDecimals = AmountEntry.DefaultMaxDecimals)
	{
		AmountCheck Check = AmountEntry.Check(Text, Culture, null, MaxDecimals);

		Assert.AreEqual(AmountStatus.Valid, Check.Status, Culture.Name + ": " + Text);
		Assert.AreEqual(Expected, Check.Amount, Culture.Name + ": " + Text);
	}

	/// <summary>Checks what a text is read as in a language.</summary>
	/// <param name="Text">The text.</param>
	/// <param name="Culture">The language.</param>
	/// <param name="Expected">What the text should be read as.</param>
	private static void AssertStatus(string Text, CultureInfo Culture, AmountStatus Expected)
	{
		Assert.AreEqual(Expected, AmountEntry.Check(Text, Culture).Status, Culture.Name + ": " + Text);
	}
}
