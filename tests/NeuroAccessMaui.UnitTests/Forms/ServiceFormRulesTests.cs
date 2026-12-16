using System.Diagnostics;
using System.Text;
using System.Xml;
using NeuroAccessMaui.Services.Forms;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>Checks when a review service's web answer is a form the app shows in place of the browser, what goes to the
/// browser and why, and what the answer to a form sent back means.</summary>
/// <remarks>The forms are checked as XML only. There is no round trip through the XMPP library's DataForm, since the unit
/// test project has no reference to the Waher libraries.</remarks>
[TestClass, TestCategory("Unit")]
public sealed class ServiceFormRulesTests
{
	private const string formMediaType = "application/xmpp+xml";
	private const string validateNamespace = "http://jabber.org/protocol/xdata-validate";
	private const string pixel = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

	/// <summary>Shows a plain form, and keeps its hidden fields with the values they came with.</summary>
	[TestMethod]
	public void Test_01_PlainForm_IsShown()
	{
		ServiceFormCheck Check = ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(
			"<field var='token' type='hidden'><value>eyJ0eXAi.J9 &amp; more</value></field>" +
			"<field var='phone' type='text-single' label='Phone number for the call'><required/></field>")),
			out ServiceFormDocument? Document);

		Assert.AreEqual(ServiceFormCheck.Form, Check);
		Assert.IsNotNull(Document);
		Assert.AreEqual(1, Document.Hidden.Count);
		Assert.AreEqual("token", Document.Hidden[0].Var);
		CollectionAssert.AreEqual(new[] { "eyJ0eXAi.J9 & more" }, Document.Hidden[0].Values.ToArray());
		Assert.AreEqual(0, Document.FieldErrors.Count);
		Assert.AreEqual("x", Document.LoadRoot().LocalName);
	}

	/// <summary>Takes only a 2xx answer: a redirection, 406 Not Acceptable and errors go to the browser.</summary>
	[TestMethod]
	public void Test_02_Status_Only2xx()
	{
		byte[] Body = Utf8(Form(string.Empty));

		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType, Body, out _));
		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(203, formMediaType, Body, out _));
		Assert.AreEqual(ServiceFormCheck.NotSuccess, ServiceFormRules.CheckAnswer(302, formMediaType, Body, out _));
		Assert.AreEqual(ServiceFormCheck.NotSuccess, ServiceFormRules.CheckAnswer(406, formMediaType, Body, out _));
		Assert.AreEqual(ServiceFormCheck.NotSuccess, ServiceFormRules.CheckAnswer(500, formMediaType, Body, out _));
	}

	/// <summary>Takes only the media type of a form, in any case and whatever its charset; a web page goes to the
	/// browser.</summary>
	[TestMethod]
	public void Test_03_MediaType_OnlyXmppXml()
	{
		Assert.IsTrue(ServiceFormRules.IsFormMediaType("application/xmpp+xml"));
		Assert.IsTrue(ServiceFormRules.IsFormMediaType("Application/XMPP+XML"));
		Assert.IsFalse(ServiceFormRules.IsFormMediaType("text/html"));
		Assert.IsFalse(ServiceFormRules.IsFormMediaType("application/xml"));
		Assert.IsFalse(ServiceFormRules.IsFormMediaType(null));
		Assert.AreEqual(ServiceFormCheck.NotXmpp, ServiceFormRules.CheckAnswer(200, "text/html", Utf8(Form(string.Empty)), out _));
	}

	/// <summary>Reads at most 256 KiB, by the length the server gives and by what was read.</summary>
	[TestMethod]
	public void Test_04_Size_AtMost256KiB()
	{
		Assert.IsTrue(ServiceFormRules.IsAcceptableLength(null));
		Assert.IsTrue(ServiceFormRules.IsAcceptableLength(256 * 1024));
		Assert.IsFalse(ServiceFormRules.IsAcceptableLength(256 * 1024 + 1));
		Assert.IsFalse(ServiceFormRules.IsAcceptableLength(-1));
		Assert.AreEqual(ServiceFormCheck.TooLarge, ServiceFormRules.CheckAnswer(200, formMediaType, null, out _));
		Assert.AreEqual(ServiceFormCheck.TooLarge, ServiceFormRules.CheckAnswer(200, formMediaType, new byte[256 * 1024 + 1], out _));
	}

	/// <summary>Takes only UTF-8, with or without a byte order mark.</summary>
	[TestMethod]
	public void Test_05_Encoding_OnlyUtf8()
	{
		byte[] Body = Utf8(Form(string.Empty));
		byte[] WithMark = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Body).ToArray();
		byte[] Broken = Utf8(Form("<field var='a' type='text-single'><value>X</value></field>"));
		Broken[Array.IndexOf(Broken, (byte)'X')] = 0xC3;

		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType, WithMark, out _));
		Assert.AreEqual(ServiceFormCheck.NotUtf8, ServiceFormRules.CheckAnswer(200, formMediaType, Broken, out _));
		Assert.AreEqual(ServiceFormCheck.Malformed, ServiceFormRules.CheckAnswer(200, formMediaType, Array.Empty<byte>(), out _));
		Assert.AreEqual(ServiceFormCheck.Malformed, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8("<x xmlns='jabber:x:data'"), out _));
	}

	/// <summary>Refuses a document type, so no entity is ever expanded or loaded from outside.</summary>
	[TestMethod]
	public void Test_06_DocumentType_Refused()
	{
		string Laughs = "<?xml version='1.0'?><!DOCTYPE x [<!ENTITY a 'aaaaaaaaaa'><!ENTITY b '&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;'>]>" +
			"<x xmlns='jabber:x:data' type='form'><title>&b;</title></x>";
		string Outside = "<?xml version='1.0'?><!DOCTYPE x SYSTEM 'https://evil.example.org/x.dtd'><x xmlns='jabber:x:data' type='form'/>";

		Assert.AreEqual(ServiceFormCheck.Malformed, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Laughs), out _));
		Assert.AreEqual(ServiceFormCheck.Malformed, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Outside), out _));
	}

	/// <summary>Refuses a form past the limits of depth, elements, fields, options and lengths.</summary>
	[TestMethod]
	public void Test_07_Structure_WithinLimits()
	{
		string Deep = string.Concat(Enumerable.Repeat("<a>", 17)) + string.Concat(Enumerable.Repeat("</a>", 17));
		string Fields = string.Concat(Enumerable.Range(0, 201).Select(i => "<field var='f" + i + "' type='text-single'/>"));
		string Options = "<field var='o' type='list-single'>" + string.Concat(Enumerable.Repeat("<option label='a'><value>a</value></option>", 501)) + "</field>";
		string LongText = "<field var='t' type='text-single'><value>" + new string('a', 16 * 1024 + 1) + "</value></field>";
		string LongLabel = "<field var='t' type='text-single' label='" + new string('a', 4097) + "'/>";
		string Elements = string.Concat(Enumerable.Repeat("<instructions/>", 4000));

		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(string.Concat(Enumerable.Repeat("<a>", 15)) + string.Concat(Enumerable.Repeat("</a>", 15)))), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Deep)), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Fields)), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Options)), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(LongText)), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(LongLabel)), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Elements)), out _));
	}

	/// <summary>Shows only a form to fill in: the root is an x element of jabber:x:data with the type form, and no two fields
	/// share a name.</summary>
	[TestMethod]
	public void Test_08_Root_FormToFillIn()
	{
		Assert.AreEqual(ServiceFormCheck.NotForm, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8("<x xmlns='jabber:x:data' type='result'/>"), out _));
		Assert.AreEqual(ServiceFormCheck.NotForm, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8("<x xmlns='urn:example:other' type='form'/>"), out _));
		Assert.AreEqual(ServiceFormCheck.NotForm, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8("<form xmlns='jabber:x:data' type='form'/>"), out _));
		Assert.AreEqual(ServiceFormCheck.NotForm, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<field var='a' type='text-single'/><field var='a' type='hidden'/>")), out _));
		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<field type='fixed'><value>One</value></field><field type='fixed'><value>Two</value></field>")), out _));
	}

	/// <summary>Leaves a form with a post-back field to the browser, since it only works over the chat network.</summary>
	[TestMethod]
	public void Test_09_PostBack_ToBrowser()
	{
		string Field = "<field var='country' type='list-single'><xdd:postBack xmlns:xdd='urn:xmpp:xdata:dynamic'/></field>";

		Assert.AreEqual(ServiceFormCheck.PostBack, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Field)), out _));
	}

	/// <summary>Shows only images carried in the form; any other media goes to the browser and is never fetched.</summary>
	[TestMethod]
	public void Test_10_Media_OnlyInlineImages()
	{
		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(Media("data:image/png;base64," + pixel))), out _));
		Assert.AreEqual(ServiceFormCheck.Media, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(Media("https://review.example.org/face.png"))), out _));
		Assert.AreEqual(ServiceFormCheck.Media, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(Media("cid:sha1+8f35fef110ffc5df08d579a50083ff9308fb6242@bob.xmpp.org"))), out _));
		Assert.AreEqual(ServiceFormCheck.Media, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(Media("data:image/svg+xml;base64,PHN2Zy8+"))), out _));
		Assert.AreEqual(ServiceFormCheck.Media, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(string.Concat(Enumerable.Range(0, 9).Select(i => Media("data:image/png;base64," + pixel, "m" + i))))), out _));

		Assert.IsTrue(ServiceFormRules.IsInlineImage("data:image/jpeg;base64," + pixel));
		Assert.IsFalse(ServiceFormRules.IsInlineImage("data:image/png;base64,not base64!"));
		Assert.IsFalse(ServiceFormRules.IsInlineImage("data:image/png;base64,abc"));
		Assert.IsFalse(ServiceFormRules.IsInlineImage("data:image/png;BASE64," + pixel));
		Assert.IsFalse(ServiceFormRules.IsInlineImage("data:image/png," + pixel));
		Assert.IsFalse(ServiceFormRules.IsInlineImage("data:image/png;base64," + new string('A', 60_000)));
		Assert.IsFalse(ServiceFormRules.IsInlineImage(null));
	}

	/// <summary>Leaves a form with a pattern the app can't run safely to the browser: one that doesn't compile, is too long,
	/// backtracks without end on a test string or a value of its field, or one too many.</summary>
	[TestMethod]
	public void Test_11_Patterns_OnlySafe()
	{
		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Pattern("p", @"^\+?[0-9 ]{6,20}$"))), out _));
		Assert.AreEqual(ServiceFormCheck.UnsafePattern, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Pattern("p", "(a+)+$"))), out _));
		Assert.AreEqual(ServiceFormCheck.UnsafePattern, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Pattern("p", "[a-"))), out _));
		Assert.AreEqual(ServiceFormCheck.UnsafePattern, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(string.Concat(Enumerable.Range(0, 21).Select(i => Pattern("p" + i, "^a$"))))), out _));

		Assert.IsFalse(ServiceFormRules.IsSafePattern(new string('a', 1025), Array.Empty<string>()));
		Assert.IsFalse(ServiceFormRules.IsSafePattern(@"^(\w+\s?)*$", Array.Empty<string>()));
		Assert.IsFalse(ServiceFormRules.IsSafePattern("^(x+x+)+y$", new[] { new string('x', 40) }));
		Assert.IsTrue(ServiceFormRules.IsSafePattern("^[A-Z]{2}[0-9]{6}$", new[] { "SE123456" }));
	}

	/// <summary>Reads the texts a service marks on fields as errors, by the names of the fields.</summary>
	[TestMethod]
	public void Test_12_FieldErrors_ByName()
	{
		string Fields = "<field var='phone' type='text-single'><value>12</value><xdd:error xmlns:xdd='urn:xmpp:xdata:dynamic'> Too short. </xdd:error></field>" +
			"<field var='slot' type='list-single'><value>a</value></field>";

		ServiceFormRules.CheckContent(formMediaType, Utf8(Form(Fields)), out ServiceFormDocument? Document);

		Assert.IsNotNull(Document);
		Assert.AreEqual(1, Document.FieldErrors.Count);
		Assert.AreEqual("Too short.", Document.FieldErrors["phone"]);
	}

	/// <summary>Asks only an https address with a host and no user name or password for a form; any other address opens in
	/// the browser.</summary>
	[TestMethod]
	public void Test_13_MayAskForForm_OnlyHttps()
	{
		Assert.IsTrue(ServiceFormRules.MayAskForForm(" https://review.example.org/start?jwt=abc ", out Uri? Address));
		Assert.AreEqual("review.example.org", Address!.Host);
		Assert.IsFalse(ServiceFormRules.MayAskForForm("http://review.example.org/start", out _));
		Assert.IsFalse(ServiceFormRules.MayAskForForm("https://user:secret@review.example.org/start", out _));
		Assert.IsFalse(ServiceFormRules.MayAskForForm("ftp://review.example.org/start", out _));
		Assert.IsFalse(ServiceFormRules.MayAskForForm(null, out _));
	}

	/// <summary>Maps the answer to a form sent: the next form up to five in all, more questions for the browser on a 2xx
	/// form the app doesn't show or after the fifth, done on any other 2xx, the errors on a 4xx form, refused on any other
	/// status, and failed with no answer.</summary>
	[TestMethod]
	public void Test_14_ClassifyPost_Results()
	{
		ServiceFormRules.CheckContent(formMediaType, Utf8(Form("<field var='a' type='text-single'/>")), out ServiceFormDocument? Next);
		ServiceFormRules.CheckContent(formMediaType, Utf8(Form("<field var='a' type='text-single'><error>Wrong.</error></field>")),
			out ServiceFormDocument? Errors);
		HashSet<string> Shown = new(StringComparer.Ordinal) { "a" };

		Assert.AreEqual(ServiceFormPostOutcome.NextForm, ServiceFormRules.ClassifyPost(Answer(200, ServiceFormCheck.Form, Next), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.NextForm, ServiceFormRules.ClassifyPost(Answer(200, ServiceFormCheck.Form, Next), 4, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.MoreQuestions, ServiceFormRules.ClassifyPost(Answer(200, ServiceFormCheck.Form, Next), 5, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.MoreQuestions, ServiceFormRules.ClassifyPost(Answer(200, ServiceFormCheck.PostBack, Next), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.MoreQuestions,
			ServiceFormRules.ClassifyPost(Answer(200, ServiceFormCheck.TooComplex, null, true), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Done, ServiceFormRules.ClassifyPost(Answer(204, ServiceFormCheck.NotXmpp, null), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Done, ServiceFormRules.ClassifyPost(Answer(200, ServiceFormCheck.NotForm, null), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Done, ServiceFormRules.ClassifyPost(Answer(200, ServiceFormCheck.Timeout, null), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.FieldErrors, ServiceFormRules.ClassifyPost(Answer(400, ServiceFormCheck.Form, Errors), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.FieldErrors,
			ServiceFormRules.ClassifyPost(Answer(422, ServiceFormCheck.UnsafePattern, Errors), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Refused, ServiceFormRules.ClassifyPost(Answer(400, ServiceFormCheck.Form, Next), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Refused, ServiceFormRules.ClassifyPost(Answer(500, ServiceFormCheck.Form, Errors), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Refused, ServiceFormRules.ClassifyPost(Answer(303, ServiceFormCheck.NotXmpp, null), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Refused, ServiceFormRules.ClassifyPost(Answer(502, ServiceFormCheck.Timeout, null), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Failed, ServiceFormRules.ClassifyPost(Answer(null, ServiceFormCheck.Timeout, null), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Failed, ServiceFormRules.ClassifyPost(Answer(null, ServiceFormCheck.NetworkError, null), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Cancelled, ServiceFormRules.ClassifyPost(Answer(null, ServiceFormCheck.Cancelled, null), 1, Shown));
	}

	/// <summary>Keeps values as they were sent, white space and all, when the form is read again.</summary>
	[TestMethod]
	public void Test_15_LoadDocument_KeepsValues()
	{
		XmlDocument Document = ServiceFormRules.LoadDocument(Form("<field var='h' type='hidden'><value>  a\tb  </value></field>"));
		XmlElement Value = (XmlElement)Document.GetElementsByTagName("value")[0]!;

		Assert.AreEqual("  a\tb  ", Value.InnerText);
		Assert.ThrowsExactly<XmlException>(() => ServiceFormRules.LoadDocument("<!DOCTYPE x []><x/>"));
	}

	/// <summary>Refuses a field with more than 50 values; values inside options don't count.</summary>
	[TestMethod]
	public void Test_16_ValuesPerField_AtMost50()
	{
		string Fifty = "<field var='m' type='list-multi'>" + Values(50) + "</field>";
		string FiftyOne = "<field var='m' type='list-multi'>" + Values(51) + "</field>";
		string Options = "<field var='o' type='list-single'>" + string.Concat(Enumerable.Repeat("<option label='a'><value>a</value></option>", 60)) +
			"</field>";

		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Fifty)), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(FiftyOne)), out _));
		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Options)), out _));
	}

	/// <summary>Tests a pattern on the first three values of its field only, each cut to 1 KiB.</summary>
	[TestMethod]
	public void Test_17_PatternSamples_FirstThreeCut()
	{
		XmlElement Field = ServiceFormRules.LoadDocument("<field><value>a</value><value>" + new string('b', 2000) +
			"</value><value>c</value><value>d</value></field>").DocumentElement!;
		string Slow = new('x', 40);

		List<string> Samples = ServiceFormRules.PatternSamplesOf(Field);

		Assert.AreEqual(3, Samples.Count);
		Assert.AreEqual("a", Samples[0]);
		Assert.AreEqual(new string('b', 1024), Samples[1]);
		Assert.AreEqual("c", Samples[2]);
		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(Pattern("p", "^(x+x+)+y$", "y", "y", "y", Slow))), out _));
		Assert.AreEqual(ServiceFormCheck.UnsafePattern, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form(Pattern("p", "^(x+x+)+y$", Slow))), out _));
	}

	/// <summary>Refuses a pattern when no budget is left, and refuses a form full of slow patterns and values well within
	/// the budget of two seconds.</summary>
	[TestMethod]
	public void Test_18_PatternBudget_RefusedWithinDeadline()
	{
		string Slow = new('x', 40);
		string Fields = string.Concat(Enumerable.Range(0, 20).Select(i => Pattern("p" + i, "^(x+x+)+y$", Enumerable.Repeat(Slow, 50).ToArray())));
		Stopwatch Watch = Stopwatch.StartNew();

		ServiceFormCheck Check = ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Fields)), out _);
		Watch.Stop();

		Assert.AreEqual(ServiceFormCheck.UnsafePattern, Check);
		Assert.IsTrue(Watch.Elapsed < TimeSpan.FromSeconds(2.5), "The check took " + Watch.Elapsed.ToString());
		Assert.IsFalse(ServiceFormRules.IsSafePattern("^a$", [], TimeSpan.Zero, CancellationToken.None));
		Assert.IsFalse(ServiceFormRules.IsSafePattern("^a$", [], TimeSpan.FromMilliseconds(-1), CancellationToken.None));
		Assert.IsTrue(ServiceFormRules.IsSafePattern("^a$", [], TimeSpan.FromSeconds(2), CancellationToken.None));
	}

	/// <summary>Stops the check when it is cancelled, and never takes the form as one to show.</summary>
	[TestMethod]
	public void Test_19_Cancelled_CheckStops()
	{
		using CancellationTokenSource Stopped = new();
		Stopped.Cancel();
		byte[] Body = Utf8(Form(Pattern("p", "^[0-9]{6}$", "123456")));

		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckBody(Body, CancellationToken.None, out _));
		Assert.AreEqual(ServiceFormCheck.Cancelled, ServiceFormRules.CheckBody(Body, Stopped.Token, out _));
		Assert.IsFalse(ServiceFormRules.IsSafePattern("^[0-9]{6}$", ["123456"], TimeSpan.FromSeconds(2), Stopped.Token));
	}

	/// <summary>Leaves a field to the browser when it checks its values in more than one validate element, or with list
	/// ranges inside each other, which the form page can't run with its own time limit.</summary>
	[TestMethod]
	public void Test_20_Validation_OneListRangeOnly()
	{
		string One = "<field var='p' type='text-multi'><validate xmlns='" + validateNamespace + "' datatype='xs:string'><regex>^a$</regex>" +
			"<list-range min='1' max='3'/></validate></field>";
		string Two = "<field var='p' type='text-multi'><validate xmlns='" + validateNamespace + "' datatype='xs:string'><regex>^a$</regex>" +
			"<list-range min='1' max='3'/><list-range min='1' max='3'/></validate></field>";
		string Split = "<field var='p' type='text-multi'><validate xmlns='" + validateNamespace + "' datatype='xs:string'><regex>^a$</regex>" +
			"<list-range/></validate><validate xmlns='" + validateNamespace + "'><list-range/></validate></field>";

		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(One)), out _));
		Assert.AreEqual(ServiceFormCheck.UnsupportedValidation, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Two)), out _));
		Assert.AreEqual(ServiceFormCheck.UnsupportedValidation, ServiceFormRules.CheckAnswer(200, formMediaType, Utf8(Form(Split)), out _));
	}

	/// <summary>Leaves a form with records to the browser, since the form page doesn't show them.</summary>
	[TestMethod]
	public void Test_21_Records_ToBrowser()
	{
		Assert.AreEqual(ServiceFormCheck.Records, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<reported><field var='a' type='text-single'/></reported>")), out _));
		Assert.AreEqual(ServiceFormCheck.Records, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<item><field var='a'><value>1</value></field></item>")), out _));
	}

	/// <summary>Counts the whole text of an element: text and character data together, text a comment splits, and the text
	/// of elements inside it. Fields and other elements that hold elements have no limit of their own.</summary>
	[TestMethod]
	public void Test_22_TextLength_WholeElement()
	{
		string Half = new('a', 9 * 1024);

		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<field var='t' type='text-single'><value>" + Half + "<![CDATA[" + Half + "]]></value></field>")), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<field var='t' type='text-single'><value>" + Half + "<!-- split -->" + Half + "</value></field>")), out _));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<instructions><a>" + Half + "</a><b>" + Half + "</b></instructions>")), out _));
		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<field var='t' type='text-multi'><value>" + Half + "</value><value>" + Half + "</value></field>")), out _));
	}

	/// <summary>Refuses a form with a character XML 1.0 forbids, also in a hidden value, so hidden values sent back never
	/// hold one; a tab is fine.</summary>
	[TestMethod]
	public void Test_23_ForbiddenCharacters_Refused()
	{
		Assert.AreEqual(ServiceFormCheck.Malformed, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<field var='t' type='hidden'><value>a&#1;b</value></field>")), out _));
		Assert.AreEqual(ServiceFormCheck.Malformed, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<field var='t' type='hidden'><value>a\u0001b</value></field>")), out _));
		Assert.AreEqual(ServiceFormCheck.Form, ServiceFormRules.CheckAnswer(200, formMediaType,
			Utf8(Form("<field var='t' type='hidden'><value>a&#x9;b</value></field>")), out _));
	}

	/// <summary>Tells a form to fill in by its root alone, also one the structure check refuses.</summary>
	[TestMethod]
	public void Test_24_HasFormRoot_ByRootOnly()
	{
		Assert.IsTrue(ServiceFormRules.HasFormRoot(Utf8(Form(string.Empty))));
		Assert.IsTrue(ServiceFormRules.HasFormRoot(Utf8("<?xml version='1.0'?><x xmlns='jabber:x:data' type='form'>" +
			string.Concat(Enumerable.Repeat("<a>", 40)) + "</x>")));
		Assert.IsFalse(ServiceFormRules.HasFormRoot(Utf8("<x xmlns='jabber:x:data' type='result'/>")));
		Assert.IsFalse(ServiceFormRules.HasFormRoot(Utf8("<x xmlns='urn:example:other' type='form'/>")));
		Assert.IsFalse(ServiceFormRules.HasFormRoot(Utf8("<html/>")));
		Assert.IsFalse(ServiceFormRules.HasFormRoot(Utf8("Not a form")));
		Assert.IsFalse(ServiceFormRules.HasFormRoot(null));
	}

	/// <summary>Knows which fields the form page shows as answers: not hidden or fixed ones, and with pages only those the
	/// pages refer to.</summary>
	[TestMethod]
	public void Test_25_AnswerVars_ShownFieldsOnly()
	{
		string Fields = "<field var='token' type='hidden'><value>t</value></field>" +
			"<field var='note' type='fixed'><value>Read this</value></field>" +
			"<field var='phone' type='text-single'/>" +
			"<field var='name'/>";
		string Pages = "<page xmlns='http://jabber.org/protocol/xdata-layout' label='One'><fieldref var='phone'/>" +
			"<section label='More'><fieldref var='token'/></section></page>";

		ServiceFormRules.CheckContent(formMediaType, Utf8(Form(Fields)), out ServiceFormDocument? Plain);
		ServiceFormRules.CheckContent(formMediaType, Utf8(Form(Fields + Pages)), out ServiceFormDocument? Laid);

		Assert.IsNotNull(Plain);
		Assert.IsNotNull(Laid);
		CollectionAssert.AreEquivalent(new[] { "phone", "name" }, Plain.AnswerVars.ToArray());
		CollectionAssert.AreEquivalent(new[] { "phone" }, Laid.AnswerVars.ToArray());
	}

	/// <summary>Takes a 4xx form whose errors name only hidden fields or names the page doesn't show as refused, so the user
	/// can continue in the browser, and shows only the errors on answers the page shows.</summary>
	[TestMethod]
	public void Test_26_FieldErrors_OnlyOnShownAnswers()
	{
		ServiceFormRules.CheckContent(formMediaType, Utf8(Form("<field var='token' type='hidden'><value>t</value><error>Expired.</error></field>")),
			out ServiceFormDocument? OnHidden);
		ServiceFormRules.CheckContent(formMediaType, Utf8(Form("<field var='other' type='text-single'><error>Wrong.</error></field>")),
			out ServiceFormDocument? OnUnknown);
		ServiceFormRules.CheckContent(formMediaType, Utf8(Form("<field var='phone' type='text-single'><error>Too short.</error></field>" +
			"<field var='token' type='hidden'><error>Expired.</error></field>")), out ServiceFormDocument? Mixed);
		HashSet<string> Shown = new(StringComparer.Ordinal) { "phone" };

		Assert.AreEqual(ServiceFormPostOutcome.Refused, ServiceFormRules.ClassifyPost(Answer(400, ServiceFormCheck.Form, OnHidden), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.Refused, ServiceFormRules.ClassifyPost(Answer(400, ServiceFormCheck.Form, OnUnknown), 1, Shown));
		Assert.AreEqual(ServiceFormPostOutcome.FieldErrors, ServiceFormRules.ClassifyPost(Answer(400, ServiceFormCheck.Form, Mixed), 1, Shown));

		IReadOnlyDictionary<string, string> Errors = ServiceFormRules.ErrorsOnAnswers(Mixed!.FieldErrors, Shown);
		Assert.AreEqual(1, Errors.Count);
		Assert.AreEqual("Too short.", Errors["phone"]);
	}

	private static string Form(string Fields)
	{
		return "<x xmlns='jabber:x:data' type='form'><title>Video check</title>" + Fields + "</x>";
	}

	private static string Values(int Count)
	{
		return string.Concat(Enumerable.Range(0, Count).Select(i => "<value>v" + i + "</value>"));
	}

	private static string Media(string Address, string Var = "m")
	{
		return "<field var='" + Var + "' type='fixed'><media xmlns='urn:xmpp:media-element'><uri type='image/png'>" + Address + "</uri></media></field>";
	}

	private static string Pattern(string Var, string Expression, params string[] FieldValues)
	{
		return "<field var='" + Var + "' type='text-single'><validate xmlns='" + validateNamespace + "' datatype='xs:string'><regex>" +
			System.Security.SecurityElement.Escape(Expression) + "</regex></validate>" +
			string.Concat(FieldValues.Select(Value => "<value>" + Value + "</value>")) + "</field>";
	}

	private static ServiceFormAnswer Answer(int? Status, ServiceFormCheck Check, ServiceFormDocument? Document, bool IsForm = false)
	{
		return new ServiceFormAnswer { StatusCode = Status, Check = Check, Document = Document, IsForm = IsForm };
	}

	private static byte[] Utf8(string Text)
	{
		return Encoding.UTF8.GetBytes(Text);
	}
}
