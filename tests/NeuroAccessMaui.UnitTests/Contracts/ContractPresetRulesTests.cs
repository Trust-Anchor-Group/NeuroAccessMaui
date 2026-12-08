using System.Globalization;
using NeuroAccessMaui.UI.Pages.Contracts.NewContract;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks how the values a new contract is given are read: the terms a payment service gives, with Min and Max keys
/// and several offers to choose from, and the values in an iotsc contract link.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractPresetRulesTests
{
	/// <summary>A plain key sets the value of the parameter with that name, as written.</summary>
	[TestMethod]
	public void Test_01_ParseKey_PlainName_Value()
	{
		Assert.AreEqual(ContractOptionKeyKind.Value, ContractPresetRules.ParseKey("Account", out string Name));
		Assert.AreEqual("Account", Name);
	}

	/// <summary>Min(...) and Max(...) set the limits of the named parameter, in any letter case and with spaces inside.</summary>
	[TestMethod]
	public void Test_02_ParseKey_MinAndMax_Limits()
	{
		Assert.AreEqual(ContractOptionKeyKind.Minimum, ContractPresetRules.ParseKey("Min(Amount)", out string MinName));
		Assert.AreEqual("Amount", MinName);

		Assert.AreEqual(ContractOptionKeyKind.Maximum, ContractPresetRules.ParseKey("MAX( Amount )", out string MaxName));
		Assert.AreEqual("Amount", MaxName);

		Assert.AreEqual(ContractOptionKeyKind.Maximum, ContractPresetRules.ParseKey(" max(Amount) ", out string Spaced));
		Assert.AreEqual("Amount", Spaced);
	}

	/// <summary>A key that only looks like a limit, with no name or no closing parenthesis, is a plain name.</summary>
	[TestMethod]
	public void Test_03_ParseKey_IncompleteLimit_Value()
	{
		Assert.AreEqual(ContractOptionKeyKind.Value, ContractPresetRules.ParseKey("Max()", out string Empty));
		Assert.AreEqual("Max()", Empty);

		Assert.AreEqual(ContractOptionKeyKind.Value, ContractPresetRules.ParseKey("Max(Amount", out string Open));
		Assert.AreEqual("Max(Amount", Open);

		Assert.AreEqual(ContractOptionKeyKind.Value, ContractPresetRules.ParseKey("Maximum", out string Word));
		Assert.AreEqual("Maximum", Word);
	}

	/// <summary>Text, numbers, yes or no and times are plain values; lists and nested objects are not.</summary>
	[TestMethod]
	public void Test_04_IsPlainValue_OnlySingleValues()
	{
		Assert.IsTrue(ContractPresetRules.IsPlainValue(null));
		Assert.IsTrue(ContractPresetRules.IsPlainValue("SE45 5000 0000 0583 9825 7466"));
		Assert.IsTrue(ContractPresetRules.IsPlainValue(1000.5));
		Assert.IsTrue(ContractPresetRules.IsPlainValue(1000.5m));
		Assert.IsTrue(ContractPresetRules.IsPlainValue(25));
		Assert.IsTrue(ContractPresetRules.IsPlainValue(25L));
		Assert.IsTrue(ContractPresetRules.IsPlainValue(true));
		Assert.IsTrue(ContractPresetRules.IsPlainValue(new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc)));
		Assert.IsTrue(ContractPresetRules.IsPlainValue(TimeSpan.FromHours(1)));

		Assert.IsFalse(ContractPresetRules.IsPlainValue(new object[] { "a", "b" }));
		Assert.IsFalse(ContractPresetRules.IsPlainValue(new string[] { "a", "b" }));
		Assert.IsFalse(ContractPresetRules.IsPlainValue(new Dictionary<string, object> { ["Bank"] = "SEB" }));
	}

	/// <summary>Numbers are compared as the same text whatever the phone's region.</summary>
	[TestMethod]
	public void Test_05_InvariantText_SameInEveryRegion()
	{
		CultureInfo Before = CultureInfo.CurrentCulture;
		try
		{
			CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
			Assert.AreEqual("1000.5", ContractPresetRules.InvariantText(1000.5));
			Assert.AreEqual("1000.5", ContractPresetRules.InvariantText(1000.5m));
			Assert.AreEqual(string.Empty, ContractPresetRules.InvariantText(null));
		}
		finally
		{
			CultureInfo.CurrentCulture = Before;
		}
	}

	/// <summary>Offers that are the same key for key, in any order and letter case, are shown once.</summary>
	[TestMethod]
	public void Test_06_RemoveRepeats_SameOffersOnce()
	{
		IReadOnlyDictionary<string, object?>[] Options =
		[
			Offer(("Bank", "SEB"), ("Max(Amount)", 5000)),
			Offer(("max(amount)", 5000m), ("BANK", "SEB")),
			Offer(("Bank", "Nordea"), ("Max(Amount)", 5000))
		];

		IReadOnlyList<IReadOnlyDictionary<string, object?>> Result = ContractPresetRules.RemoveRepeats(Options);

		Assert.AreEqual(2, Result.Count);
		Assert.AreSame(Options[0], Result[0]);
		Assert.AreSame(Options[2], Result[1]);
	}

	/// <summary>Offers that differ only in a limit are not repeats.</summary>
	[TestMethod]
	public void Test_07_RemoveRepeats_DifferentLimitsKept()
	{
		IReadOnlyDictionary<string, object?>[] Options =
		[
			Offer(("Bank", "SEB"), ("Max(Amount)", 5000)),
			Offer(("Bank", "SEB"), ("Max(Amount)", 10000))
		];

		Assert.AreEqual(2, ContractPresetRules.RemoveRepeats(Options).Count);
	}

	/// <summary>The naming key is the first shown key with a value of its own in every offer.</summary>
	[TestMethod]
	public void Test_08_FindNamingKey_FirstShownKeyDistinctInEvery()
	{
		IReadOnlyDictionary<string, object?>[] Options =
		[
			Offer(("Currency", "SEK"), ("Bank", "SEB"), ("Account", "SE45 5000")),
			Offer(("Currency", "SEK"), ("Bank", "Nordea"), ("Account", "SE12 3000"))
		];

		Assert.AreEqual("Bank", ContractPresetRules.FindNamingKey(Options, Shown("Currency", "Bank", "Account")));
	}

	/// <summary>A key the user doesn't see, a limit, or a key some offer lacks doesn't name the offers.</summary>
	[TestMethod]
	public void Test_09_FindNamingKey_HiddenLimitOrMissing_Skipped()
	{
		IReadOnlyDictionary<string, object?>[] Options =
		[
			Offer(("ServiceId", "a"), ("Max(Amount)", 100), ("Note", "first"), ("Account", "SE45")),
			Offer(("ServiceId", "b"), ("Max(Amount)", 200), ("Account", "SE12"))
		];

		Assert.AreEqual("Account", ContractPresetRules.FindNamingKey(Options, Shown("Note", "Account", "Amount")));
		Assert.IsNull(ContractPresetRules.FindNamingKey(Options, Shown("Note", "Amount")));
	}

	/// <summary>Offers named by a key are shown by that key's value.</summary>
	[TestMethod]
	public void Test_10_GetChoiceTexts_NamingKey_ItsValues()
	{
		IReadOnlyDictionary<string, object?>[] Options =
		[
			Offer(("Bank", "SEB"), ("Account", "SE45 5000")),
			Offer(("Bank", "Nordea"), ("Account", "SE12 3000"))
		];

		string[] Texts = ContractPresetRules.GetChoiceTexts(Options, Shown("Bank", "Account"), CultureInfo.InvariantCulture, Numbered);

		CollectionAssert.AreEqual(new[] { "SEB", "Nordea" }, Texts);
	}

	/// <summary>Without a naming key, an offer is shown by the shown values that differ, numbers in the user's culture.</summary>
	[TestMethod]
	public void Test_11_GetChoiceTexts_NoNamingKey_DifferingValues()
	{
		IReadOnlyDictionary<string, object?>[] Options =
		[
			Offer(("Bank", "SEB"), ("Fee", 2.5m), ("Currency", "SEK")),
			Offer(("Bank", "SEB"), ("Fee", 0m), ("Currency", "SEK")),
			Offer(("Bank", "Nordea"), ("Fee", 0m), ("Currency", "SEK"))
		];

		string[] Texts = ContractPresetRules.GetChoiceTexts(Options, Shown("Bank", "Fee", "Currency"), new CultureInfo("sv-SE"),
			Numbered);

		CollectionAssert.AreEqual(new[] { "SEB, 2,5", "SEB, 0", "Nordea, 0" }, Texts);
	}

	/// <summary>Offers that only differ in what the user doesn't see are numbered, so each can still be told apart.</summary>
	[TestMethod]
	public void Test_12_GetChoiceTexts_SameShownValues_Numbered()
	{
		IReadOnlyDictionary<string, object?>[] Options =
		[
			Offer(("Bank", "SEB"), ("Max(Amount)", 5000)),
			Offer(("Bank", "SEB"), ("Max(Amount)", 10000))
		];

		string[] Texts = ContractPresetRules.GetChoiceTexts(Options, Shown("Bank", "Amount"), CultureInfo.InvariantCulture, Numbered);

		CollectionAssert.AreEqual(new[] { "Offer 1", "Offer 2" }, Texts);
	}

	/// <summary>When one offer has no text of its own, every offer gets its number, with its text after it.</summary>
	[TestMethod]
	public void Test_13_GetChoiceTexts_OneEmpty_AllNumbered()
	{
		IReadOnlyDictionary<string, object?>[] Options =
		[
			Offer(("Bank", "SEB")),
			Offer(("Bank", ""))
		];

		string[] Texts = ContractPresetRules.GetChoiceTexts(Options, Shown("Bank"), CultureInfo.InvariantCulture, Numbered);

		CollectionAssert.AreEqual(new[] { "Offer 1, SEB", "Offer 2" }, Texts);
	}

	/// <summary>The values of a sample iotsc link are read by name, decoded, without regard to the name's letter case.</summary>
	[TestMethod]
	public void Test_14_ReadLinkQuery_SampleLink_ValuesByName()
	{
		Dictionary<string, object> Values = ContractPresetRules.ReadLinkQuery(
			Query("iotsc:2f1c9a6e-0000-4000-8000-000000000001@legal.example.org?Amount=1250.50&Currency=SEK&Message=Rent%20for%20May&Due=2026-12-31"));

		Assert.AreEqual(4, Values.Count);
		Assert.AreEqual("1250.50", Values["amount"]);
		Assert.AreEqual("SEK", Values["Currency"]);
		Assert.AreEqual("Rent for May", Values["MESSAGE"]);
		Assert.AreEqual("2026-12-31", Values["Due"]);
	}

	/// <summary>A name given twice, also in another letter case, keeps both values instead of joining them into one.</summary>
	[TestMethod]
	public void Test_15_ReadLinkQuery_RepeatedName_AllValues()
	{
		Dictionary<string, object> Values = ContractPresetRules.ReadLinkQuery("?Amount=100&amount=900&Currency=SEK");

		Assert.IsInstanceOfType(Values["Amount"], typeof(string[]));
		CollectionAssert.AreEqual(new[] { "100", "900" }, (string[])Values["Amount"]);
		Assert.AreEqual("SEK", Values["Currency"]);
	}

	/// <summary>An empty value is kept as empty text, and a part without a name is left out.</summary>
	[TestMethod]
	public void Test_16_ReadLinkQuery_EmptyValueAndNoName()
	{
		Dictionary<string, object> Values = ContractPresetRules.ReadLinkQuery("?Note=&lonely");

		Assert.AreEqual(1, Values.Count);
		Assert.AreEqual(string.Empty, Values["Note"]);
	}

	/// <summary>A link writes numbers with a point, which reads the same in every region.</summary>
	[TestMethod]
	public void Test_17_TryParseLinkNumber_PointDecimals()
	{
		CultureInfo Before = CultureInfo.CurrentCulture;
		try
		{
			CultureInfo.CurrentCulture = new CultureInfo("sv-SE");

			Assert.IsTrue(ContractPresetRules.TryParseLinkNumber("1250.50", out decimal Number));
			Assert.AreEqual(1250.50m, Number);

			Assert.IsTrue(ContractPresetRules.TryParseLinkNumber("-3", out decimal Negative));
			Assert.AreEqual(-3m, Negative);
		}
		finally
		{
			CultureInfo.CurrentCulture = Before;
		}
	}

	/// <summary>A comma, group separators, spaces, exponents or words are refused, so the contract stops instead of guessing.</summary>
	[TestMethod]
	public void Test_18_TryParseLinkNumber_OtherWritings_Refused()
	{
		Assert.IsFalse(ContractPresetRules.TryParseLinkNumber("1250,50", out _));
		Assert.IsFalse(ContractPresetRules.TryParseLinkNumber("1,250.50", out _));
		Assert.IsFalse(ContractPresetRules.TryParseLinkNumber(" 100", out _));
		Assert.IsFalse(ContractPresetRules.TryParseLinkNumber("1e3", out _));
		Assert.IsFalse(ContractPresetRules.TryParseLinkNumber("100 SEK", out _));
		Assert.IsFalse(ContractPresetRules.TryParseLinkNumber(string.Empty, out _));
	}

	/// <summary>A plus sign in a link reads as a space, so "+100" is refused rather than read as 100.</summary>
	[TestMethod]
	public void Test_19_SampleLink_PlusSign_Refused()
	{
		Dictionary<string, object> Values = ContractPresetRules.ReadLinkQuery("?Amount=+100");

		Assert.AreEqual(" 100", Values["Amount"]);
		Assert.IsFalse(ContractPresetRules.TryParseLinkNumber((string)Values["Amount"], out _));
	}

	/// <summary>A plain key with spaces around it names the parameter without them, as Min and Max keys do.</summary>
	[TestMethod]
	public void Test_20_ParseKey_SpacesAroundName_Trimmed()
	{
		Assert.AreEqual(ContractOptionKeyKind.Value, ContractPresetRules.ParseKey(" Period ", out string Name));
		Assert.AreEqual("Period", Name);
	}

	/// <summary>Values given for the same name are kept together and in order, whether each was given once or more.</summary>
	[TestMethod]
	public void Test_21_JoinValues_AllValuesInOrder()
	{
		CollectionAssert.AreEqual(new[] { "a", "b" }, ContractPresetRules.JoinValues("a", "b"));
		CollectionAssert.AreEqual(new[] { "a", "b", "c" }, ContractPresetRules.JoinValues(new[] { "a", "b" }, "c"));
		CollectionAssert.AreEqual(new[] { "a", "b", "c" }, ContractPresetRules.JoinValues("a", new[] { "b", "c" }));
	}

	/// <summary>A point in time reads the same in every region, with or without seconds, parts of a second and a zone.</summary>
	[TestMethod]
	public void Test_22_TryParseMoment_ContractForms_Read()
	{
		CultureInfo Before = CultureInfo.CurrentCulture;
		try
		{
			CultureInfo.CurrentCulture = new CultureInfo("sv-SE");

			Assert.IsTrue(ContractPresetRules.TryParseMoment("2026-12-08T10:00:00Z", false, out DateTime Utc));
			Assert.AreEqual(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc), Utc);
			Assert.AreEqual(DateTimeKind.Utc, Utc.Kind);

			Assert.IsTrue(ContractPresetRules.TryParseMoment("2026-12-08T10:00:00.5Z", false, out DateTime Fraction));
			Assert.AreEqual(500, Fraction.Millisecond);

			Assert.IsTrue(ContractPresetRules.TryParseMoment("2026-12-08T10:30", false, out DateTime NoSeconds));
			Assert.AreEqual(new DateTime(2026, 12, 8, 10, 30, 0), NoSeconds);

			Assert.IsTrue(ContractPresetRules.TryParseMoment("2026-12-08", false, out DateTime DayStart));
			Assert.AreEqual(new DateTime(2026, 12, 8), DayStart);

			Assert.IsTrue(ContractPresetRules.TryParseMoment("2026-12-08", true, out DateTime Date));
			Assert.AreEqual(new DateTime(2026, 12, 8), Date);
		}
		finally
		{
			CultureInfo.CurrentCulture = Before;
		}
	}

	/// <summary>A point in time whose time part doesn't read is refused, never read as the start of the day.</summary>
	[TestMethod]
	public void Test_23_TryParseMoment_BadTimePart_Refused()
	{
		CultureInfo Before = CultureInfo.CurrentCulture;
		try
		{
			CultureInfo.CurrentCulture = new CultureInfo("sv-SE");

			Assert.IsFalse(ContractPresetRules.TryParseMoment("2026-12-08T10:00:00,5Z", false, out _));
			Assert.IsFalse(ContractPresetRules.TryParseMoment("2026-12-08T25:00Z", false, out _));
			Assert.IsFalse(ContractPresetRules.TryParseMoment("2026-12-08 10:00", false, out _));
			Assert.IsFalse(ContractPresetRules.TryParseMoment("08/12/2026", false, out _));
			Assert.IsFalse(ContractPresetRules.TryParseMoment("2026", false, out _));
			Assert.IsFalse(ContractPresetRules.TryParseMoment("2026-12-08T10:00:00Z", true, out _));
		}
		finally
		{
			CultureInfo.CurrentCulture = Before;
		}
	}

	/// <summary>A time of day reads the same in every region; other forms and hours past the day are refused.</summary>
	[TestMethod]
	public void Test_24_TryParseTime_SameInEveryRegion()
	{
		CultureInfo Before = CultureInfo.CurrentCulture;
		try
		{
			CultureInfo.CurrentCulture = new CultureInfo("sv-SE");

			Assert.IsTrue(ContractPresetRules.TryParseTime("09:30", out TimeSpan Short));
			Assert.AreEqual(new TimeSpan(9, 30, 0), Short);
			Assert.IsTrue(ContractPresetRules.TryParseTime("09:30:15", out TimeSpan Seconds));
			Assert.AreEqual(new TimeSpan(9, 30, 15), Seconds);
			Assert.IsTrue(ContractPresetRules.TryParseTime("09:30:15.5", out TimeSpan Fraction));
			Assert.AreEqual(new TimeSpan(0, 9, 30, 15, 500), Fraction);

			Assert.IsFalse(ContractPresetRules.TryParseTime("09:30:15,5", out _));
			Assert.IsFalse(ContractPresetRules.TryParseTime("25:00", out _));
			Assert.IsFalse(ContractPresetRules.TryParseTime("1.09:30:00", out _));
			Assert.IsFalse(ContractPresetRules.TryParseTime("9.30", out _));
		}
		finally
		{
			CultureInfo.CurrentCulture = Before;
		}
	}

	/// <summary>Values that turned out to share a name are written together, so a choice between offers shows both.</summary>
	[TestMethod]
	public void Test_25_InvariantText_SeveralTexts_Joined()
	{
		Assert.AreEqual("a, b", ContractPresetRules.InvariantText(new[] { "a", "b" }));
	}

	private static IReadOnlyDictionary<string, object?> Offer(params (string Key, object? Value)[] Pairs)
	{
		Dictionary<string, object?> Result = new(StringComparer.OrdinalIgnoreCase);
		foreach ((string Key, object? Value) in Pairs)
			Result[Key] = Value;
		return Result;
	}

	private static Func<string, bool> Shown(params string[] Names)
	{
		HashSet<string> Set = new(Names, StringComparer.OrdinalIgnoreCase);
		return Set.Contains;
	}

	private static string Numbered(int Number)
	{
		return "Offer " + Number.ToString(CultureInfo.InvariantCulture);
	}

	private static string Query(string Link)
	{
		int Start = Link.IndexOf('?');
		return Start < 0 ? string.Empty : Link[Start..];
	}
}
