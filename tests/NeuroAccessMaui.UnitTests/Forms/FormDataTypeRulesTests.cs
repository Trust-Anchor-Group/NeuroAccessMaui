using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks which input a single-value field gets, from its data type name, its pattern and its value, including colours and
/// durations, which the form parser turns into plain strings.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormDataTypeRulesTests
{
	/// <summary>Maps the XML Schema data types, whatever their case.</summary>
	[TestMethod]
	public void Test_01_SchemaTypes()
	{
		Assert.AreEqual(FormValueKind.Boolean, FormDataTypeRules.KindOf("xs:boolean", null, null));
		Assert.AreEqual(FormValueKind.Byte, FormDataTypeRules.KindOf("xs:byte", null, null));
		Assert.AreEqual(FormValueKind.Short, FormDataTypeRules.KindOf("xs:short", null, null));
		Assert.AreEqual(FormValueKind.Int, FormDataTypeRules.KindOf("xs:int", null, null));
		Assert.AreEqual(FormValueKind.Long, FormDataTypeRules.KindOf("xs:long", null, null));
		Assert.AreEqual(FormValueKind.Integer, FormDataTypeRules.KindOf("xs:integer", null, null));
		Assert.AreEqual(FormValueKind.Decimal, FormDataTypeRules.KindOf("xs:decimal", null, null));
		Assert.AreEqual(FormValueKind.Double, FormDataTypeRules.KindOf("xs:double", null, null));
		Assert.AreEqual(FormValueKind.Date, FormDataTypeRules.KindOf("xs:date", null, null));
		Assert.AreEqual(FormValueKind.Time, FormDataTypeRules.KindOf("xs:time", null, null));
		Assert.AreEqual(FormValueKind.DateTime, FormDataTypeRules.KindOf("xs:dateTime", null, null));
		Assert.AreEqual(FormValueKind.Duration, FormDataTypeRules.KindOf("xs:duration", null, null));
		Assert.AreEqual(FormValueKind.Uri, FormDataTypeRules.KindOf("xs:anyURI", null, null));
		Assert.AreEqual(FormValueKind.Color, FormDataTypeRules.KindOf("xdc:color", null, null));
		Assert.AreEqual(FormValueKind.ColorAlpha, FormDataTypeRules.KindOf("xdc:colorAlpha", null, null));
		Assert.AreEqual(FormValueKind.Text, FormDataTypeRules.KindOf("xs:string", null, ["Living room"]));
		Assert.AreEqual(FormValueKind.Text, FormDataTypeRules.KindOf(null, null, null));
	}

	/// <summary>Recognizes a colour sent as a string by the pattern things send with it.</summary>
	[TestMethod]
	public void Test_02_ColourPatterns()
	{
		Assert.AreEqual(FormValueKind.Color, FormDataTypeRules.KindOf("xs:string", "^[0-9a-fA-F]{6}$", ["FFB347"]));
		Assert.AreEqual(FormValueKind.ColorAlpha, FormDataTypeRules.KindOf("xs:string", "^[0-9a-fA-F]{8}$", ["FFB347FF"]));
		Assert.AreEqual(FormValueKind.Color, FormDataTypeRules.KindOf("xs:string", "[A-Fa-f0-9]{6}", null));
		Assert.AreEqual(FormValueKind.Text, FormDataTypeRules.KindOf("xs:string", "^[0-9]{6}$", ["123456"]));
		Assert.AreEqual(6, FormDataTypeRules.ColorDigitsOf("^[0-9a-fA-F]{6}$"));
		Assert.AreEqual(0, FormDataTypeRules.ColorDigitsOf(null));
	}

	/// <summary>Recognizes a duration sent as a string by its value, and leaves an empty one to plain text.</summary>
	[TestMethod]
	public void Test_03_DurationValues()
	{
		Assert.AreEqual(FormValueKind.Duration, FormDataTypeRules.KindOf("xs:string", null, ["PT1H30M"]));
		Assert.AreEqual(FormValueKind.Duration, FormDataTypeRules.KindOf("xs:string", null, ["P1Y"]));
		Assert.AreEqual(FormValueKind.Text, FormDataTypeRules.KindOf("xs:string", null, [string.Empty]));
		Assert.AreEqual(FormValueKind.Text, FormDataTypeRules.KindOf("xs:string", null, ["Party"]));
		Assert.AreEqual(FormValueKind.Text, FormDataTypeRules.KindOf("xs:string", "^P.*$", ["PT1H"]));
	}
}
