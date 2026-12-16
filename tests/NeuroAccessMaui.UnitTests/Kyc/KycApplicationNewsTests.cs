using System.Globalization;
using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks Home review feedback and the wording of identity details.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycApplicationNewsTests
{
	private const char middleDot = (char)0xB7;
	private const char emDash = (char)0x2014;
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];
	private static readonly CultureInfo english = CultureInfo.GetCultureInfo("en");

	/// <summary>Shows the reason when present and falls back to the generic message.</summary>
	[TestMethod]
	public void Test_01_NeedsChanges_ReasonOrGeneric()
	{
		Assert.AreEqual("IdCardNeedsChangesReason(The photo is blurry.)", KycApplicationNews.NeedsChanges(" The photo is blurry. ", Localize));
		Assert.AreEqual("IdCardNeedsChangesBody", KycApplicationNews.NeedsChanges(null, Localize));
		Assert.AreEqual("IdCardNeedsChangesBody", KycApplicationNews.NeedsChanges(" ", Localize));
	}

	/// <summary>Takes the reason of the one detail the review names, or else the reviewer's message, and nothing made up.</summary>
	[TestMethod]
	public void Test_02_ReasonOf_ItemThenMessage()
	{
		Assert.AreEqual("Blurry.", KycApplicationNews.ReasonOf([" Blurry. "], "Please fix."));
		Assert.AreEqual("Please fix.", KycApplicationNews.ReasonOf([""], "Please fix."));
		Assert.AreEqual("Please fix.", KycApplicationNews.ReasonOf(["Blurry.", "Wrong city."], "Please fix."));
		Assert.IsNull(KycApplicationNews.ReasonOf(["Blurry.", "Wrong city."], " "));
		Assert.IsNull(KycApplicationNews.ReasonOf([], null));
	}

	/// <summary>Writes the name of a detail with a small first letter inside a sentence, but keeps abbreviations, and capitals in languages that write nouns with them.</summary>
	[TestMethod]
	public void Test_03_InSentence_SmallFirstLetter()
	{
		Assert.AreEqual("address", KycApplicationNews.InSentence("Address", english));
		Assert.AreEqual("photo of face", KycApplicationNews.InSentence(" Photo of face ", english));
		Assert.AreEqual("ID card front", KycApplicationNews.InSentence("ID card front", english));
		Assert.AreEqual("IBAN", KycApplicationNews.InSentence("IBAN", english));
		Assert.AreEqual("ORGNAME", KycApplicationNews.InSentence("ORGNAME", english));
		Assert.AreEqual("Adresse", KycApplicationNews.InSentence("Adresse", CultureInfo.GetCultureInfo("de")));
	}

	/// <summary>Joins names with commas and "and", never with a dot, and leaves empty names out.</summary>
	[TestMethod]
	public void Test_04_JoinAnd_CommasAndAnd()
	{
		Assert.AreEqual(string.Empty, KycApplicationNews.JoinAnd([], Localize));
		Assert.AreEqual("Johan Ek", KycApplicationNews.JoinAnd(["Johan Ek", " "], Localize));
		Assert.AreEqual("HomeApplicationAnd(Johan Ek|Sara Lind)", KycApplicationNews.JoinAnd(["Johan Ek", "Sara Lind"], Localize));

		string Three = KycApplicationNews.JoinAnd(["A", "B", "C"], Localize);
		Assert.AreEqual("HomeApplicationAnd(A, B|C)", Three);
		Assert.IsFalse(Three.Contains(middleDot));
	}

	/// <summary>Checks the messages with and without a reviewer explanation in each maintained language.</summary>
	[TestMethod]
	public void Test_05_LocalizedFeedback_FormatsReason()
	{
		foreach (string Code in handKeptLanguages)
		{
			AppTranslations Values = new(Code);
			string LocalizeIn(string Key, object[] Arguments) => string.Format(CultureInfo.InvariantCulture, Values[Key], Arguments);

			foreach (string? Reason in new string?[] { null, "The photo is blurry." })
			{
				string Line = KycApplicationNews.NeedsChanges(Reason, LocalizeIn);
				Assert.IsFalse(string.IsNullOrWhiteSpace(Line), Code);
				if (Reason is not null)
					Assert.IsTrue(Line.Contains(Reason, StringComparison.Ordinal), Code);
				Assert.IsFalse(Line.Contains(middleDot), Code);
				Assert.IsFalse(Line.Contains(emDash), Code);
				Assert.IsFalse(Line.Contains('{'), Code);
			}
		}
	}

	private static string Localize(string Key, object[] Arguments)
	{
		if (Arguments.Length == 0)
			return Key;

		return Key + "(" + string.Join("|", Arguments.Select(Argument => Convert.ToString(Argument, CultureInfo.InvariantCulture))) + ")";
	}
}
