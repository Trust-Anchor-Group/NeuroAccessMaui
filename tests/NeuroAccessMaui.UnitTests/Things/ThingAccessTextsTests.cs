using System.Xml.Linq;
using NeuroAccessMaui.UI.Pages.Things;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;
using NeuroAccessMaui.UI.Pages.Things.ViewThing;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks the mapping from an access request, and a thing's state, to what the user is shown, and that every text exists in each language kept by hand.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingAccessTextsTests
{
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];

	/// <summary>Asks the question that fits each kind of request.</summary>
	[TestMethod]
	public void Test_01_EachKind_ItsQuestion()
	{
		Assert.AreEqual("ThingAccessConnectTitle", ThingAccessTexts.TitleKey(ThingAccessKind.Connect));
		Assert.AreEqual("ThingAccessReadTitle", ThingAccessTexts.TitleKey(ThingAccessKind.Read));
		Assert.AreEqual("ThingAccessControlTitle", ThingAccessTexts.TitleKey(ThingAccessKind.Control));

		Assert.AreEqual("ThingAccessConnectTitle", ThingAccessTexts.HeadingKey(ThingAccessKind.Connect));
		Assert.AreEqual("ThingAccessReadHeading", ThingAccessTexts.HeadingKey(ThingAccessKind.Read));
		Assert.AreEqual("ThingAccessControlTitle", ThingAccessTexts.HeadingKey(ThingAccessKind.Control));

		Assert.AreEqual("ThingAccessConnectBody", ThingAccessTexts.BodyKey(ThingAccessKind.Connect));
		Assert.AreEqual("ThingAccessReadBody", ThingAccessTexts.BodyKey(ThingAccessKind.Read));
		Assert.AreEqual("ThingAccessControlBody", ThingAccessTexts.BodyKey(ThingAccessKind.Control));

		Assert.AreEqual("ThingAccessConnectDetails", ThingAccessTexts.AllowDetailsKey(ThingAccessKind.Connect));
		Assert.AreEqual("ThingAccessReadDetails", ThingAccessTexts.AllowDetailsKey(ThingAccessKind.Read));
		Assert.AreEqual("ThingAccessControlDetails", ThingAccessTexts.AllowDetailsKey(ThingAccessKind.Control));
	}

	/// <summary>Names the one who asks by name, and others by words that fit inside a sentence.</summary>
	[TestMethod]
	public void Test_02_Scopes_ChoiceAndSubject()
	{
		Assert.AreEqual("ThingAccessScopeCaller", ThingAccessTexts.ScopeKey(ThingAccessScope.Caller));
		Assert.AreEqual("ThingAccessScopeDomain", ThingAccessTexts.ScopeKey(ThingAccessScope.Domain));
		Assert.AreEqual("ThingAccessScopeAnyone", ThingAccessTexts.ScopeKey(ThingAccessScope.Anyone));

		Assert.IsNull(ThingAccessTexts.SubjectKey(ThingAccessScope.Caller));
		Assert.AreEqual("ThingAccessSubjectDomain", ThingAccessTexts.SubjectKey(ThingAccessScope.Domain));
		Assert.AreEqual("ThingAccessSubjectAnyone", ThingAccessTexts.SubjectKey(ThingAccessScope.Anyone));

		Assert.AreEqual("ThingAccessScopeUser", ThingAccessTexts.ScopeKey(ThingAccessScope.User));
		Assert.AreEqual("ThingAccessScopeService", ThingAccessTexts.ScopeKey(ThingAccessScope.Service));
		Assert.AreEqual("ThingAccessScopeDevice", ThingAccessTexts.ScopeKey(ThingAccessScope.Device));
		Assert.AreEqual("ThingAccessSubjectUser", ThingAccessTexts.SubjectKey(ThingAccessScope.User));
		Assert.AreEqual("ThingAccessSubjectService", ThingAccessTexts.SubjectKey(ThingAccessScope.Service));
		Assert.AreEqual("ThingAccessSubjectDevice", ThingAccessTexts.SubjectKey(ThingAccessScope.Device));
	}

	/// <summary>Names a token by its first characters and an ellipsis when its certificate's name is not known, and a short token whole.</summary>
	[TestMethod]
	public void Test_02a_ShortTokenName_FirstCharacters()
	{
		Assert.AreEqual("abcdefgh\u2026", ThingAccessTexts.ShortTokenName(" abcdefghijklmnop "));
		Assert.AreEqual("abc", ThingAccessTexts.ShortTokenName("abc"));
		Assert.AreEqual("user_1", ThingAccessTexts.TokenScopeId(ThingAccessScope.User, 1));
	}

	/// <summary>Shortens a token from after its last colon, since tokens begin with the address of the server that gave them; a token without a colon, or with nothing after it, is shortened whole.</summary>
	[TestMethod]
	public void Test_02b_ShortTokenName_AfterLastColon()
	{
		Assert.AreEqual("QUJDREVG\u2026", ThingAccessTexts.ShortTokenName("provisioning.example.org:QUJDREVGR0hJ"));
		Assert.AreEqual("WFla", ThingAccessTexts.ShortTokenName("provisioning.example.org:WFla"));
		Assert.AreEqual("cdefghij\u2026", ThingAccessTexts.ShortTokenName("a:b:cdefghijklm"));
		Assert.AreEqual("provisio\u2026", ThingAccessTexts.ShortTokenName("provisioning.example.org:"), "Nothing after the colon.");
		Assert.AreNotEqual(ThingAccessTexts.ShortTokenName("provisioning.example.org:AAAAAAAAAA"),
			ThingAccessTexts.ShortTokenName("provisioning.example.org:BBBBBBBBBB"));
	}

	/// <summary>Names the row that lists the remaining tokens with one token or many, and none when all are listed.</summary>
	[TestMethod]
	public void Test_02c_MoreTokensKey_OneOrMany()
	{
		Assert.IsNull(ThingAccessTexts.MoreTokensKey(0));
		Assert.AreEqual("ThingAccessMoreTokensOne", ThingAccessTexts.MoreTokensKey(1));
		Assert.AreEqual("ThingAccessMoreTokensMany", ThingAccessTexts.MoreTokensKey(4));
	}

	/// <summary>Gives every kind of value, and every choice of who, a stable automation key of its own.</summary>
	[TestMethod]
	public void Test_03_AutomationKeys_Distinct()
	{
		HashSet<string> TypeIds = [];
		foreach (ThingReadingTypes Type in SingleTypes())
			Assert.IsTrue(TypeIds.Add(ThingAccessTexts.ReadingTypeId(Type)), Type.ToString());

		HashSet<string> ScopeIds = [];
		foreach (ThingAccessScope Scope in Enum.GetValues<ThingAccessScope>())
			Assert.IsTrue(ScopeIds.Add(ThingAccessTexts.ScopeId(Scope)), Scope.ToString());
	}

	/// <summary>Has every text the mapping names, with the same placeholders, in English, Swedish, Spanish and Portuguese.</summary>
	[TestMethod]
	public void Test_04_EveryText_InEachHandKeptLanguage()
	{
		Dictionary<string, int> Keys = new(StringComparer.Ordinal);

		foreach (ThingAccessKind Kind in Enum.GetValues<ThingAccessKind>())
		{
			Keys[ThingAccessTexts.TitleKey(Kind)] = 2;
			Keys[ThingAccessTexts.HeadingKey(Kind)] = 2;
			Keys[ThingAccessTexts.BodyKey(Kind)] = 0;
			Keys[ThingAccessTexts.AllowDetailsKey(Kind)] = 2;
			Keys[ThingAccessTexts.KindKey(Kind)] = 0;
		}

		Keys[ThingAccessTexts.ScopeKey(ThingAccessScope.Caller)] = 1;
		Keys[ThingAccessTexts.ScopeKey(ThingAccessScope.Domain)] = 1;
		Keys[ThingAccessTexts.ScopeKey(ThingAccessScope.Anyone)] = 0;
		Keys[ThingAccessTexts.SubjectKey(ThingAccessScope.Domain)!] = 1;
		Keys[ThingAccessTexts.SubjectKey(ThingAccessScope.Anyone)!] = 0;

		foreach (ThingAccessScope Scope in new[] { ThingAccessScope.User, ThingAccessScope.Service, ThingAccessScope.Device })
		{
			Keys[ThingAccessTexts.ScopeKey(Scope)] = 1;
			Keys[ThingAccessTexts.SubjectKey(Scope)!] = 1;
		}

		Keys[ThingRowRules.CountKey(1)!] = 0;
		Keys[ThingRowRules.CountKey(2)!] = 1;
		Keys[ThingRowRules.UnreadKey(1)!] = 0;
		Keys[ThingRowRules.UnreadKey(2)!] = 1;
		Keys[ThingRowRules.WaitingKey(1)!] = 0;
		Keys[ThingRowRules.WaitingKey(2)!] = 1;
		Keys[ThingAccessTexts.MoreTokensKey(1)!] = 0;
		Keys[ThingAccessTexts.MoreTokensKey(2)!] = 1;
		Keys[ThingAccessTexts.AskedKey(ThingAskedDay.Today)] = 1;
		Keys[ThingAccessTexts.AskedKey(ThingAskedDay.Yesterday)] = 0;
		Keys[ThingAccessTexts.AskedKey(ThingAskedDay.ThisWeek)] = 1;

		foreach (ThingReadingTypes Type in SingleTypes())
			Keys[ThingAccessTexts.ReadingTypeKey(Type)] = 0;

		foreach (string? Condition in new[] { "not-allowed", "item-not-found", "service-unavailable", null })
			Keys[ThingReleaseXml.FailureKey(Condition)] = 1;

		foreach (ThingStatus Status in Enum.GetValues<ThingStatus>())
			Keys[ThingStatusRules.TextKey(Status)] = 0;

		foreach (ThingReadingQuality Quality in Enum.GetValues<ThingReadingQuality>())
		{
			string? Key = ThingReadingQualities.TextKey(Quality);
			if (Key is not null)
				Keys[Key] = 0;
		}

		foreach (string Code in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Code);

			foreach (KeyValuePair<string, int> Entry in Keys)
			{
				Assert.IsTrue(Values.TryGetValue(Entry.Key, out string? Value), $"{Code}: missing {Entry.Key}.");

				for (int i = 0; i < Entry.Value; i++)
					Assert.IsTrue(Value.Contains("{" + i + "}", StringComparison.Ordinal), $"{Code}: {Entry.Key} lacks {{{i}}}.");
			}
		}
	}

	private static IEnumerable<ThingReadingTypes> SingleTypes()
	{
		return ThingAccessRules.TypesToOffer(ThingReadingTypes.All);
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
