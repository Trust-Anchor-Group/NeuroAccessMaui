using System.Globalization;
using System.Xml.Linq;
using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the line of news on the application card on Home: that it says only what the app knows, by state, names at most two open details, says who confirmed and who is waited for, never names the provider, and when the user has something to do.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycApplicationNewsTests
{
	private const string applicationId = "2f3a@legal.example.org";
	private const string providerName = "TAG ID";
	private const char middleDot = (char)0xB7;
	private const char emDash = (char)0x2014;
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];
	private static readonly CultureInfo english = CultureInfo.GetCultureInfo("en");

	/// <summary>Says when the application was sent and that it is checked automatically, without naming the provider.</summary>
	[TestMethod]
	public void Test_01_Checking_SentAndAutomatic()
	{
		KycApplicationNewsFacts Facts = new()
		{
			Phase = KycApplicationPhase.Checking,
			SentText = "today at 18:20",
			ProviderName = providerName
		};

		Assert.AreEqual("HomeApplicationSent(today at 18:20) HomeApplicationCheckingAutomatically", KycApplicationNews.Build(Facts, Localize));
		Assert.IsFalse(KycApplicationNews.AsksUser(Facts));
	}

	/// <summary>Says only that the application is checked automatically when it is not known when it was sent, whether the provider is known or not.</summary>
	[TestMethod]
	public void Test_02_Checking_SentNotKnown()
	{
		KycApplicationNewsFacts SentOnly = new() { Phase = KycApplicationPhase.Checking, SentText = "12 Mar 2025", ProviderName = " " };
		KycApplicationNewsFacts Nothing = new() { Phase = KycApplicationPhase.Checking };
		KycApplicationNewsFacts ProviderOnly = new() { Phase = KycApplicationPhase.Checking, SentText = " ", ProviderName = providerName };

		Assert.AreEqual("HomeApplicationSent(12 Mar 2025) HomeApplicationCheckingAutomatically", KycApplicationNews.Build(SentOnly, Localize));
		Assert.AreEqual("HomeApplicationCheckingAutomatically", KycApplicationNews.Build(Nothing, Localize));
		Assert.AreEqual("HomeApplicationCheckingAutomatically", KycApplicationNews.Build(ProviderOnly, Localize));
	}

	/// <summary>Says an operator reviews the one open detail, named inside the sentence, and the way to speed it up when the provider offers one.</summary>
	[TestMethod]
	public void Test_03_InReview_OneOpenDetail()
	{
		KycApplicationNewsFacts Facts = InReview(["Address"], providerName, true);

		Assert.AreEqual("HomeApplicationOperatorOne(address) HomeApplicationSpeedUpOne", KycApplicationNews.Build(Facts, Localize));
		Assert.IsTrue(KycApplicationNews.AsksUser(Facts));
	}

	/// <summary>Names two open details joined with "and".</summary>
	[TestMethod]
	public void Test_04_InReview_TwoOpenDetails()
	{
		KycApplicationNewsFacts Facts = InReview(["Address", "Photo of face"], providerName, true);

		Assert.AreEqual("HomeApplicationOperatorMany(HomeApplicationAnd(address|photo of face)) HomeApplicationSpeedUpMany",
			KycApplicationNews.Build(Facts, Localize));
	}

	/// <summary>Names two of three open details and counts the third, without naming it.</summary>
	[TestMethod]
	public void Test_05_InReview_ThreeOpenDetails()
	{
		KycApplicationNewsFacts Facts = InReview(["Address", "Photo of face", "City"], providerName, true);
		string? Line = KycApplicationNews.Build(Facts, Localize);

		Assert.AreEqual("HomeApplicationOperatorMany(HomeApplicationAnd(address, photo of face|HomeApplicationMore(1))) HomeApplicationSpeedUpMany", Line);
		Assert.IsFalse(Line!.Contains("city", StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>Names two of five open details and counts the other three.</summary>
	[TestMethod]
	public void Test_06_InReview_FiveOpenDetails()
	{
		KycApplicationNewsFacts Facts = InReview(["Address", "Photo of face", "City", "Zip code", "Passport"], providerName, false);

		Assert.AreEqual("HomeApplicationOperatorMany(HomeApplicationAnd(address, photo of face|HomeApplicationMore(3)))",
			KycApplicationNews.Build(Facts, Localize));
		Assert.IsFalse(KycApplicationNews.AsksUser(Facts));
	}

	/// <summary>Writes the same line for the open details whether the provider is known or not, and says nothing about speeding up when the provider offers no way.</summary>
	[TestMethod]
	public void Test_07_InReview_OpenDetailsSameWithOrWithoutProvider()
	{
		Assert.AreEqual("HomeApplicationOperatorOne(address)", KycApplicationNews.Build(InReview(["Address"], null, false), Localize));
		Assert.AreEqual(KycApplicationNews.Build(InReview(["Address"], null, false), Localize),
			KycApplicationNews.Build(InReview(["Address"], providerName, false), Localize));
		Assert.AreEqual("HomeApplicationOperatorMany(HomeApplicationAnd(address|city)) HomeApplicationSpeedUpMany",
			KycApplicationNews.Build(InReview(["Address", "City"], null, true), Localize));
	}

	/// <summary>Says who of the people asked confirmed the details and who is still waited for, with names joined by commas and "and".</summary>
	[TestMethod]
	public void Test_08_InReview_PeopleConfirmedAndPending()
	{
		KycApplicationNewsFacts One = new()
		{
			Phase = KycApplicationPhase.InReview,
			ConfirmedPeople = ["Johan Ek"],
			PendingPeople = ["Sara Lind"],
			OpenDetails = ["Address"],
			CanSpeedUp = true
		};
		KycApplicationNewsFacts Several = new()
		{
			Phase = KycApplicationPhase.InReview,
			ConfirmedPeople = ["Johan Ek", "Lena Berg", "Ola Nord"],
			PendingPeople = ["Sara Lind", "Per Ahl"]
		};
		KycApplicationNewsFacts PendingOnly = new() { Phase = KycApplicationPhase.InReview, PendingPeople = ["Sara Lind"] };

		Assert.AreEqual("HomeApplicationConfirmedOne(Johan Ek) HomeApplicationWaitingFor(Sara Lind)", KycApplicationNews.Build(One, Localize));
		Assert.AreEqual("HomeApplicationConfirmedMany(HomeApplicationAnd(Johan Ek, Lena Berg|Ola Nord)) HomeApplicationWaitingFor(HomeApplicationAnd(Sara Lind|Per Ahl))",
			KycApplicationNews.Build(Several, Localize));
		Assert.AreEqual("HomeApplicationWaitingFor(Sara Lind)", KycApplicationNews.Build(PendingOnly, Localize));

		// People work on the details, so the user has nothing more to do.
		Assert.IsFalse(KycApplicationNews.AsksUser(One));
	}

	/// <summary>Names the review service that works on the application before anything else.</summary>
	[TestMethod]
	public void Test_09_InReview_ServiceFirst()
	{
		KycApplicationNewsFacts Facts = new()
		{
			Phase = KycApplicationPhase.InReview,
			ServiceName = "ID Check",
			ConfirmedPeople = ["Johan Ek"],
			OpenDetails = ["Address"],
			CanSpeedUp = true
		};

		Assert.AreEqual("HomeApplicationCheckedBy(ID Check)", KycApplicationNews.Build(Facts, Localize));
		Assert.IsFalse(KycApplicationNews.AsksUser(Facts));
	}

	/// <summary>Says what the ID card says when nothing specific is known in review.</summary>
	[TestMethod]
	public void Test_10_InReview_NothingKnown_IdCardTexts()
	{
		Assert.AreEqual("IdCardWaitingConfirmationBody", KycApplicationNews.Build(new() { Phase = KycApplicationPhase.InReview }, Localize));
		Assert.AreEqual("IdCardWaitingBodyOne", KycApplicationNews.Build(new() { Phase = KycApplicationPhase.InReview, ConfirmedCount = 1 }, Localize));
		Assert.AreEqual("IdCardWaitingBodyMany(3)", KycApplicationNews.Build(new() { Phase = KycApplicationPhase.InReview, ConfirmedCount = 3 }, Localize));
	}

	/// <summary>Gives the reviewer's reason when changes are needed, or says that a change was asked for, and always asks the user to act.</summary>
	[TestMethod]
	public void Test_11_NeedsChanges_ReasonOrGeneric()
	{
		KycApplicationNewsFacts WithReason = new() { Phase = KycApplicationPhase.NeedsChanges, Reason = "The photo is blurry." };
		KycApplicationNewsFacts WithoutReason = new() { Phase = KycApplicationPhase.NeedsChanges };

		Assert.AreEqual("IdCardNeedsChangesReason(The photo is blurry.)", KycApplicationNews.Build(WithReason, Localize));
		Assert.AreEqual("IdCardNeedsChangesBody", KycApplicationNews.Build(WithoutReason, Localize));
		Assert.IsTrue(KycApplicationNews.AsksUser(WithoutReason));
	}

	/// <summary>Says that the ID is made while it is finishing, and nothing at all when no application runs.</summary>
	[TestMethod]
	public void Test_12_FinishingAndNone()
	{
		KycApplicationNewsFacts None = new() { Phase = KycApplicationPhase.None, SentText = "today at 18:20", ProviderName = providerName };

		Assert.AreEqual("IdCardFinishingBody", KycApplicationNews.Build(new() { Phase = KycApplicationPhase.Finishing }, Localize));
		Assert.IsNull(KycApplicationNews.Build(None, Localize));
		Assert.IsFalse(KycApplicationNews.AsksUser(None));
	}

	/// <summary>Takes the reason of the one detail the review names, or else the reviewer's message, and nothing made up.</summary>
	[TestMethod]
	public void Test_13_ReasonOf_ItemThenMessage()
	{
		Assert.AreEqual("Blurry.", KycApplicationNews.ReasonOf([" Blurry. "], "Please fix."));
		Assert.AreEqual("Please fix.", KycApplicationNews.ReasonOf([""], "Please fix."));
		Assert.AreEqual("Please fix.", KycApplicationNews.ReasonOf(["Blurry.", "Wrong city."], "Please fix."));
		Assert.IsNull(KycApplicationNews.ReasonOf(["Blurry.", "Wrong city."], " "));
		Assert.IsNull(KycApplicationNews.ReasonOf([], null));
	}

	/// <summary>Finds the people asked for the application: those who confirmed, also not yet added, and those still waited for, in the order asked, by the latest request to each, without services, refusals or other applications.</summary>
	[TestMethod]
	public void Test_14_PeopleOf_ConfirmedAndPending()
	{
		DateTime Start = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
		KycReviewRequest[] Requests =
		[
			Person("p1", "id-sara", "Sara Lind", KycReviewRequestState.Waiting, Start),
			Person("p2", "id-johan", "Johan Ek", KycReviewRequestState.Declined, Start.AddMinutes(1)),
			Person("p3", "id-johan", "Johan Ek", KycReviewRequestState.Confirmed, Start.AddMinutes(2)),
			Person("p4", "id-lena", null, KycReviewRequestState.Accepted, Start.AddMinutes(3)),
			Person("p5", "id-ola", "Ola Nord", KycReviewRequestState.Declined, Start.AddMinutes(4)),
			new KycReviewRequest
			{
				PetitionId = "s1", ApplicationId = applicationId, Kind = KycReviewRequestKind.Service, Name = "ID Check",
				ReviewerId = "id-service", State = KycReviewRequestState.Waiting, AskedUtc = Start.AddMinutes(5)
			},
			new KycReviewRequest
			{
				PetitionId = "o1", ApplicationId = "other@legal.example.org", Kind = KycReviewRequestKind.Person, Name = "Per Ahl",
				ReviewerId = "id-per", State = KycReviewRequestState.Waiting, AskedUtc = Start.AddMinutes(6)
			}
		];

		(IReadOnlyList<string> Confirmed, IReadOnlyList<string> Pending) = KycApplicationNews.PeopleOf(Requests, applicationId, "Someone you asked");

		CollectionAssert.AreEqual(new[] { "Johan Ek", "Someone you asked" }, Confirmed.ToArray());
		CollectionAssert.AreEqual(new[] { "Sara Lind" }, Pending.ToArray());
	}

	/// <summary>Writes the name of a detail with a small first letter inside a sentence, but keeps abbreviations, and capitals in languages that write nouns with them.</summary>
	[TestMethod]
	public void Test_15_InSentence_SmallFirstLetter()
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
	public void Test_16_JoinAnd_CommasAndAnd()
	{
		Assert.AreEqual(string.Empty, KycApplicationNews.JoinAnd([], Localize));
		Assert.AreEqual("Johan Ek", KycApplicationNews.JoinAnd(["Johan Ek", " "], Localize));
		Assert.AreEqual("HomeApplicationAnd(Johan Ek|Sara Lind)", KycApplicationNews.JoinAnd(["Johan Ek", "Sara Lind"], Localize));

		string Three = KycApplicationNews.JoinAnd(["A", "B", "C"], Localize);
		Assert.AreEqual("HomeApplicationAnd(A, B|C)", Three);
		Assert.IsFalse(Three.Contains(middleDot));
	}

	/// <summary>Finds every text the line uses in each language kept by hand, with its values.</summary>
	[TestMethod]
	public void Test_17_Texts_ExistInHandKeptLanguages()
	{
		Dictionary<string, int> Keys = new(StringComparer.Ordinal)
		{
			["HomeApplicationSent"] = 1,
			["HomeApplicationCheckingAutomatically"] = 0,
			["HomeApplicationCheckedBy"] = 1,
			["HomeApplicationConfirmedOne"] = 1,
			["HomeApplicationConfirmedMany"] = 1,
			["HomeApplicationWaitingFor"] = 1,
			["HomeApplicationOperatorOne"] = 1,
			["HomeApplicationOperatorMany"] = 1,
			["HomeApplicationSpeedUpOne"] = 0,
			["HomeApplicationSpeedUpMany"] = 0,
			["HomeApplicationMore"] = 1,
			["HomeApplicationAnd"] = 2,
			["IdCardWaitingConfirmationBody"] = 0,
			["IdCardWaitingBodyOne"] = 0,
			["IdCardWaitingBodyMany"] = 1,
			["IdCardNeedsChangesReason"] = 1,
			["IdCardNeedsChangesBody"] = 0,
			["IdCardFinishingBody"] = 0
		};

		foreach (string Code in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Code);

			foreach (KeyValuePair<string, int> Entry in Keys)
			{
				Assert.IsTrue(Values.TryGetValue(Entry.Key, out string? Value), $"{Code}: missing {Entry.Key}.");

				for (int i = 0; i < Entry.Value; i++)
					Assert.IsTrue(Value.Contains("{" + i + "}", StringComparison.Ordinal), $"{Code}: {Entry.Key} lacks {{{i}}}.");

				Assert.IsFalse(Value.Contains(middleDot), $"{Code}: {Entry.Key} uses a middle dot.");
			}
		}
	}

	/// <summary>Never names the provider in any line, in any phase, also when every fact is known; the review service that works on the application is still named.</summary>
	[TestMethod]
	public void Test_18_NoLine_NamesTheProvider()
	{
		foreach (KycApplicationNewsFacts Facts in EveryLine())
		{
			string? Line = KycApplicationNews.Build(Facts, Localize);

			if (Facts.Phase == KycApplicationPhase.None)
				Assert.IsNull(Line);
			else
				Assert.IsFalse(Line!.Contains(providerName, StringComparison.OrdinalIgnoreCase), $"{Facts.Phase}: {Line}");
		}

		Assert.AreEqual("HomeApplicationCheckedBy(ID Check)", KycApplicationNews.Build(new()
		{
			Phase = KycApplicationPhase.InReview,
			ProviderName = providerName,
			ServiceName = "ID Check"
		}, Localize), "The review service that works on the application is still named.");
	}

	/// <summary>Writes every line with the texts kept by hand, without the provider's name, a final check, a middle dot or an em dash.</summary>
	[TestMethod]
	public void Test_19_NoLine_NamesTheProvider_InHandKeptLanguages()
	{
		foreach (string Code in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Code);
			string LocalizeIn(string Key, object[] Arguments) => string.Format(CultureInfo.InvariantCulture, Values[Key], Arguments);

			foreach (KycApplicationNewsFacts Facts in EveryLine())
			{
				string? Line = KycApplicationNews.Build(Facts, LocalizeIn);
				if (Line is null)
					continue;

				Assert.IsFalse(Line.Contains(providerName, StringComparison.OrdinalIgnoreCase), $"{Code}, {Facts.Phase}: {Line}");
				Assert.IsFalse(Line.Contains("final check", StringComparison.OrdinalIgnoreCase), $"{Code}, {Facts.Phase}: {Line}");
				Assert.IsFalse(Line.Contains(middleDot), $"{Code}, {Facts.Phase}: {Line}");
				Assert.IsFalse(Line.Contains(emDash), $"{Code}, {Facts.Phase}: {Line}");
				Assert.IsFalse(Line.Contains('{'), $"{Code}, {Facts.Phase}: {Line}");
			}
		}
	}

	private static IEnumerable<KycApplicationNewsFacts> EveryLine()
	{
		CultureInfo Culture = english;

		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.Checking, SentText = "today at 18:20", ProviderName = providerName, Culture = Culture };
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.Checking, ProviderName = providerName, Culture = Culture };
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.InReview, ProviderName = providerName, ConfirmedPeople = ["Johan Ek"], PendingPeople = ["Sara Lind"], Culture = Culture };
		yield return InReview(["Address"], providerName, true);
		yield return InReview(["Address"], providerName, false);
		yield return InReview(["Address", "Photo of face", "City"], providerName, true);
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.InReview, ProviderName = providerName, Culture = Culture };
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.InReview, ProviderName = providerName, ConfirmedCount = 1, Culture = Culture };
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.InReview, ProviderName = providerName, ConfirmedCount = 3, Culture = Culture };
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.NeedsChanges, ProviderName = providerName, Reason = "The photo is blurry.", Culture = Culture };
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.NeedsChanges, ProviderName = providerName, Culture = Culture };
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.Finishing, SentText = "today at 18:20", ProviderName = providerName, Culture = Culture };
		yield return new KycApplicationNewsFacts { Phase = KycApplicationPhase.None, SentText = "today at 18:20", ProviderName = providerName, Culture = Culture };
	}

	private static KycApplicationNewsFacts InReview(string[] OpenDetails, string? Provider, bool CanSpeedUp)
	{
		return new KycApplicationNewsFacts
		{
			Phase = KycApplicationPhase.InReview,
			OpenDetails = OpenDetails,
			ProviderName = Provider,
			CanSpeedUp = CanSpeedUp,
			Culture = english
		};
	}

	private static KycReviewRequest Person(string PetitionId, string ReviewerId, string? Name, KycReviewRequestState State, DateTime AskedUtc)
	{
		return new KycReviewRequest
		{
			PetitionId = PetitionId,
			ApplicationId = applicationId,
			Kind = KycReviewRequestKind.Person,
			Name = Name,
			ReviewerId = ReviewerId,
			State = State,
			AskedUtc = AskedUtc
		};
	}

	private static string Localize(string Key, object[] Arguments)
	{
		if (Arguments.Length == 0)
			return Key;

		return Key + "(" + string.Join("|", Arguments.Select(Argument => Convert.ToString(Argument, CultureInfo.InvariantCulture))) + ")";
	}

	private static Dictionary<string, string> ReadResources(string Code)
	{
		string Name = Code == "en" ? "AppResources.resx" : $"AppResources.{Code}.resx";
		XDocument Document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "LocalizationSources", Name));
		Dictionary<string, string> Values = new(StringComparer.Ordinal);

		foreach (XElement Entry in Document.Root!.Elements("data"))
		{
			string? Key = (string?)Entry.Attribute("name");
			string? Value = Entry.Element("value")?.Value;

			if (Key is not null && Value is not null)
				Values[Key] = Value;
		}

		return Values;
	}
}
