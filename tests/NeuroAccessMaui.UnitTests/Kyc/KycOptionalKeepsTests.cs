using System.Xml.Linq;
using NeuroAccessMaui.Services.Kyc.Models;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>
/// Checks which details the user may leave off a Personal ID: the bundled template keeps the personal number, the birth
/// date parts, the age above, the nationality and the gender optional, and the choices are read and stored as decided.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class KycOptionalKeepsTests
{
	/// <summary>Keeps the personal number optional in the bundled template, kept unless the user leaves it out.</summary>
	[TestMethod]
	public void Test_01_BundledTemplate_PersonalNumberOptional()
	{
		KycContentPolicy Policy = BundledPolicy();

		Assert.IsTrue(KycKeepRules.IsOptional(Policy, "PNR"));
		Assert.IsFalse(KycKeepRules.IsLeftOutByDefault(Policy, "PNR"));
	}

	/// <summary>Keeps the birth date parts, the age above, the nationality and the gender optional, with the nationality off
	/// until the user turns it on.</summary>
	[TestMethod]
	public void Test_02_BundledTemplate_OptionalKeepsStayOptional()
	{
		KycContentPolicy Policy = BundledPolicy();

		foreach (string Key in new[] { "BDAY", "BMONTH", "BYEAR", "AGEABOVE", "GENDER" })
		{
			Assert.IsTrue(KycKeepRules.IsOptional(Policy, Key), Key);
			Assert.IsFalse(KycKeepRules.IsLeftOutByDefault(Policy, Key), Key);
		}

		Assert.IsTrue(KycKeepRules.IsOptional(Policy, "NATIONALITY"));
		Assert.IsTrue(KycKeepRules.IsLeftOutByDefault(Policy, "NATIONALITY"));
	}

	/// <summary>Always keeps the name, the address and the country, which the user can't leave out.</summary>
	[TestMethod]
	public void Test_03_BundledTemplate_RequiredKeepsAlwaysKept()
	{
		KycContentPolicy Policy = BundledPolicy();
		Dictionary<string, string?> Values = new(StringComparer.OrdinalIgnoreCase);

		foreach (string Key in new[] { "FIRST", "LAST", "ADDR", "CITY", "COUNTRY" })
		{
			Assert.IsFalse(KycKeepRules.IsOptional(Policy, Key), Key);
			Assert.IsTrue(KycKeepRules.IsKept(Policy, Values, Key), Key);
		}

		IReadOnlyList<string> Always = KycKeepRules.AlwaysKeptMappings(Policy);
		Assert.IsTrue(Always.Contains("FIRST"));
		Assert.IsFalse(Always.Contains("PNR"));
		Assert.IsFalse(Always.Contains("BDATE"));
	}

	/// <summary>Leaves no personal number field required in the bundled template, so an ID without one can be applied for.</summary>
	[TestMethod]
	public void Test_04_BundledTemplate_PersonalNumberNotRequired()
	{
		XElement Root = XDocument.Parse(File.ReadAllText(BundledTemplatePath())).Root!;
		XElement[] PnrFields = Root.Descendants()
			.Where(Element => Element.Name.LocalName == "Field" &&
				Element.Elements().Any(Child => Child.Name.LocalName == "Mapping" && (string?)Child.Attribute("key") == "PNR"))
			.ToArray();

		Assert.IsTrue(PnrFields.Length > 0, "The bundled template asks for a personal number.");
		foreach (XElement Field in PnrFields)
			Assert.AreNotEqual("true", ((string?)Field.Attribute("required"))?.ToLowerInvariant(), (string?)Field.Attribute("id"));
	}

	/// <summary>Offers the optional details as choices in template order, with the three birth date parts as one date.</summary>
	[TestMethod]
	public void Test_05_ChoiceGroups_BirthDateAsOne()
	{
		IReadOnlyList<KycKeepChoiceGroup> Groups = KycKeepRules.ChoiceGroups(BundledPolicy());

		CollectionAssert.AreEqual(new[] { "BDATE", "AGEABOVE", "PNR", "NATIONALITY", "GENDER" }, Groups.Select(Group => Group.Id).ToArray());
		CollectionAssert.AreEqual(new[] { "BDAY", "BMONTH", "BYEAR" }, Groups[0].PropertyKeys.ToArray());
	}

	/// <summary>Stores a choice and reads it back, and ignores a choice about a detail that is always kept.</summary>
	[TestMethod]
	public void Test_06_SetKept_RoundTrip_IgnoresRequired()
	{
		KycContentPolicy Policy = BundledPolicy();
		Dictionary<string, string?> Values = new(StringComparer.OrdinalIgnoreCase);

		KycKeepRules.SetKept(Policy, Values, ["PNR", "FIRST"], false);
		KycKeepRules.SetKept(Policy, Values, ["NATIONALITY"], true);

		Assert.IsFalse(KycKeepRules.IsKept(Policy, Values, "PNR"));
		Assert.IsTrue(KycKeepRules.IsKept(Policy, Values, "FIRST"), "A required detail can't be left out.");
		Assert.IsTrue(KycKeepRules.IsKept(Policy, Values, "NATIONALITY"));
		Assert.IsFalse(Values.ContainsKey(KycKeepRules.ValueKeyOf("FIRST")));
		Assert.IsTrue(KycKeepRules.IsChoiceValueKey(KycKeepRules.ValueKeyOf("PNR")));
		CollectionAssert.AreEquivalent(new[] { "PNR" }, KycKeepRules.ExcludedPropertyKeys(Policy, Values).ToArray());
	}

	/// <summary>Leaves out only the nationality while the user has not chosen.</summary>
	[TestMethod]
	public void Test_07_ExcludedByDefault_OnlyNationality()
	{
		CollectionAssert.AreEqual(new[] { "NATIONALITY" },
			KycKeepRules.ExcludedPropertyKeys(BundledPolicy(), new Dictionary<string, string?>()).ToArray());
	}

	/// <summary>Reads 1 and 0 as true and false, ignores a repeated key, and refuses a keep without a key or a flag that is
	/// not a boolean.</summary>
	[TestMethod]
	public void Test_08_Parser_FlagsAndErrors()
	{
		KycContentPolicy Policy = KycApplicationPolicyParser.ParseContent(XElement.Parse(
			"<Content><Keep key='PNR' optional='1' default='0' /><Keep key='pnr' /><Keep key='FIRST' optional='false' /></Content>"));

		Assert.AreEqual(2, Policy.KeepPropertyKeys.Count);
		Assert.IsTrue(KycKeepRules.IsLeftOutByDefault(Policy, "PNR"));
		Assert.IsFalse(KycKeepRules.IsOptional(Policy, "FIRST"));

		Assert.ThrowsExactly<FormatException>(() => KycApplicationPolicyParser.ParseContent(XElement.Parse("<Content><Keep /></Content>")));
		Assert.ThrowsExactly<FormatException>(() => KycApplicationPolicyParser.ParseContent(
			XElement.Parse("<Content><Keep key='PNR' optional='maybe' /></Content>")));
	}

	/// <summary>Reads the mode, and uses direct mode without one.</summary>
	[TestMethod]
	public void Test_09_Parser_Mode()
	{
		Assert.AreEqual(KycApplicationMode.Preview, BundledApplicationPolicy().Mode);
		Assert.AreEqual(KycApplicationMode.Direct, KycApplicationPolicyParser.Parse(null).Mode);
		Assert.AreEqual(KycApplicationMode.Direct, KycApplicationPolicyParser.Parse(XElement.Parse("<IdentityApplication />")).Mode);
		Assert.ThrowsExactly<FormatException>(() => KycApplicationPolicyParser.Parse(
			XElement.Parse("<IdentityApplication><Mode>Later</Mode></IdentityApplication>")));
	}

	private static KycContentPolicy BundledPolicy()
	{
		return BundledApplicationPolicy().Content;
	}

	private static KycApplicationPolicy BundledApplicationPolicy()
	{
		XElement Root = XDocument.Parse(File.ReadAllText(BundledTemplatePath())).Root!;
		XElement? IdentityApplication = Root.Elements().FirstOrDefault(Element => Element.Name.LocalName == "IdentityApplication");

		Assert.IsNotNull(IdentityApplication, "The bundled template has an application policy.");
		return KycApplicationPolicyParser.Parse(IdentityApplication);
	}

	private static string BundledTemplatePath()
	{
		return Path.Combine(AppContext.BaseDirectory, "Kyc", "Sources", "PersonalId.xml");
	}
}
