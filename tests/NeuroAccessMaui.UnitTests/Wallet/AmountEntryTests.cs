using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks how the wallet reads and checks an amount the user types when adding money or cashing out.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AmountEntryTests
{
	/// <summary>Treats an empty field as not filled in yet, which is not a problem to show.</summary>
	[TestMethod]
	public void Test_01_EmptyText_EmptyWithoutProblem()
	{
		foreach (string? Text in new[] { null, string.Empty, "   " })
		{
			AmountCheck Check = AmountEntry.Check(Text, null);

			Assert.AreEqual(AmountStatus.Empty, Check.Status);
			Assert.IsFalse(Check.IsValid);
			Assert.IsFalse(Check.HasProblem);
		}
	}

	/// <summary>Reads whole amounts.</summary>
	[TestMethod]
	public void Test_02_WholeAmount_Valid()
	{
		AmountCheck Check = AmountEntry.Check("500", null);

		Assert.AreEqual(AmountStatus.Valid, Check.Status);
		Assert.AreEqual(500m, Check.Amount);
		Assert.IsTrue(Check.IsValid);
	}

	/// <summary>Reads both a point and a comma as the decimal separator, whatever the phone's language.</summary>
	[TestMethod]
	public void Test_03_PointOrComma_SameAmount()
	{
		Assert.AreEqual(12.50m, AmountEntry.Check("12.50", null).Amount);
		Assert.AreEqual(12.50m, AmountEntry.Check("12,50", null).Amount);
		Assert.AreEqual(AmountStatus.Valid, AmountEntry.Check("12,5", null).Status);
	}

	/// <summary>Ignores spaces, also the no-break spaces some languages group thousands with.</summary>
	[TestMethod]
	public void Test_04_GroupedWithSpaces_Read()
	{
		Assert.AreEqual(1250.50m, AmountEntry.Check(" 1 250.50 ", null).Amount);
		Assert.AreEqual(1250.50m, AmountEntry.Check("1 250,50", null).Amount);
		Assert.AreEqual(1250m, AmountEntry.Check("1 250", null).Amount);
	}

	/// <summary>Accepts a separator first or last.</summary>
	[TestMethod]
	public void Test_05_SeparatorAtEdge_Valid()
	{
		Assert.AreEqual(0.5m, AmountEntry.Check(".5", null).Amount);
		Assert.AreEqual(5m, AmountEntry.Check("5.", null).Amount);
	}

	/// <summary>Rejects text that is not an amount, including a minus sign and grouping with points or commas, so an amount is
	/// never read as another than the user meant.</summary>
	[TestMethod]
	public void Test_06_NotAnAmount_Invalid()
	{
		foreach (string Text in new[] { "abc", "12a", "-5", "+5", "1,250.50", "1.2.3", ".", ",", "99999999999999999999999999999999" })
		{
			AmountCheck Check = AmountEntry.Check(Text, null);

			Assert.AreEqual(AmountStatus.Invalid, Check.Status, Text);
			Assert.IsTrue(Check.HasProblem, Text);
		}
	}

	/// <summary>Rejects zero.</summary>
	[TestMethod]
	public void Test_07_Zero_NotPositive()
	{
		Assert.AreEqual(AmountStatus.NotPositive, AmountEntry.Check("0", null).Status);
		Assert.AreEqual(AmountStatus.NotPositive, AmountEntry.Check("0,00", null).Status);
	}

	/// <summary>Rejects more decimals than the currency uses, so "1,250" typed with a comma for thousands is not read as
	/// 1.25.</summary>
	[TestMethod]
	public void Test_08_ThreeDecimals_TooManyDecimals()
	{
		AmountCheck Check = AmountEntry.Check("1,250", null);

		Assert.AreEqual(AmountStatus.TooManyDecimals, Check.Status);
		Assert.AreEqual(1.25m, Check.Amount);
		Assert.AreEqual(AmountStatus.Valid, AmountEntry.Check("1.125", null, 3).Status);
	}

	/// <summary>Accepts up to the available amount, and rejects more.</summary>
	[TestMethod]
	public void Test_09_Available_Limit()
	{
		Assert.AreEqual(AmountStatus.Valid, AmountEntry.Check("200", 1085m).Status);
		Assert.AreEqual(AmountStatus.Valid, AmountEntry.Check("1085", 1085m).Status);

		AmountCheck Check = AmountEntry.Check("1085.01", 1085m);
		Assert.AreEqual(AmountStatus.MoreThanAvailable, Check.Status);
		Assert.AreEqual(1085.01m, Check.Amount);
	}

	/// <summary>Allows as many decimals as the known amounts have, and two when they have fewer.</summary>
	[TestMethod]
	public void Test_09a_DecimalsFor_KnownAmounts()
	{
		Assert.AreEqual(2, AmountEntry.DecimalsFor());
		Assert.AreEqual(2, AmountEntry.DecimalsFor(1250m, 12.5m));
		Assert.AreEqual(3, AmountEntry.DecimalsFor(1250m, 0.125m));
		Assert.AreEqual(2, AmountEntry.DecimalsFor(1250.000m));
		Assert.AreEqual(AmountStatus.Valid, AmountEntry.Check("0.125", null, AmountEntry.DecimalsFor(0.125m)).Status);
	}

	/// <summary>Counts decimals without the zeros at the end.</summary>
	[TestMethod]
	public void Test_09b_DecimalsOf()
	{
		Assert.AreEqual(0, AmountEntry.DecimalsOf(1250m));
		Assert.AreEqual(0, AmountEntry.DecimalsOf(1250.00m));
		Assert.AreEqual(1, AmountEntry.DecimalsOf(12.50m));
		Assert.AreEqual(3, AmountEntry.DecimalsOf(-0.125m));
	}

	/// <summary>Says an amount is too large only when it is otherwise valid.</summary>
	[TestMethod]
	public void Test_10_ProblemsBeforeLimit()
	{
		Assert.AreEqual(AmountStatus.Invalid, AmountEntry.Check("x", 0m).Status);
		Assert.AreEqual(AmountStatus.NotPositive, AmountEntry.Check("0", 0m).Status);
		Assert.AreEqual(AmountStatus.TooManyDecimals, AmountEntry.Check("5000.001", 1m).Status);
	}
}
