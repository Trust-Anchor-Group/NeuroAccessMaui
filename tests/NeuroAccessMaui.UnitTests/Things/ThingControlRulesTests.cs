using System.Xml;
using System.Xml.Linq;
using NeuroAccessMaui.UI.Pages.Forms;
using NeuroAccessMaui.UI.Pages.Things.ControlForm;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks what the user is told after sending the changes made in a thing's control form, and how the thing's answer is read.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingControlRulesTests
{
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];

	/// <summary>Reads the form back when the thing applied every change, names no texts so the page uses its own, and offers no retry.</summary>
	[TestMethod]
	public void Test_01_AllApplied_ReadBack()
	{
		ThingControlOutcome Outcome = ThingControlRules.Decide(new ThingControlReply { Ok = true }, ["Power", "Brightness"]);

		Assert.AreEqual(ThingControlOutcomeKind.Applied, Outcome.Kind);
		Assert.AreEqual(FormResultKind.DoneAndReload, ThingControlRules.PageActionOf(Outcome.Kind));
		Assert.IsNull(Outcome.TitleKey);
		Assert.IsNull(Outcome.TextKey);
		Assert.AreEqual(2, Outcome.SentCount);
		Assert.AreEqual(2, Outcome.AppliedCount);
		Assert.AreEqual(0, Outcome.RefusedVars.Count);
		Assert.AreEqual(0, Outcome.FieldErrorVars.Count);
		Assert.IsFalse(Outcome.OffersRetry);
	}

	/// <summary>Counts what was applied and names what the owner did not allow, when the answer lists the allowed parameters.</summary>
	[TestMethod]
	public void Test_02_OwnerAllowedSome_Partial()
	{
		ThingControlReply Reply = new() { Ok = true, AllowedParameters = ["Power", "Colour"] };
		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Power", "Mode"]);

		Assert.AreEqual(ThingControlOutcomeKind.Partial, Outcome.Kind);
		Assert.AreEqual("ThingControlSomeApplied", Outcome.TitleKey);
		Assert.AreEqual("ThingControlNotAllowed", Outcome.TextKey);
		Assert.AreEqual(1, Outcome.AppliedCount);
		Assert.AreEqual(2, Outcome.SentCount);
		CollectionAssert.AreEqual(new[] { "Mode" }, Outcome.RefusedVars.ToArray());
		Assert.IsFalse(Outcome.OffersRetry);
	}

	/// <summary>Says no change was applied when the owner allowed none of those sent.</summary>
	[TestMethod]
	public void Test_03_OwnerAllowedNone_NoneApplied()
	{
		ThingControlReply Reply = new() { Ok = true, AllowedParameters = ["Colour"] };
		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Power", "Mode"]);

		Assert.AreEqual(ThingControlOutcomeKind.Partial, Outcome.Kind);
		Assert.AreEqual("ThingControlNoneApplied", Outcome.TitleKey);
		Assert.AreEqual("ThingControlNotAllowed", Outcome.TextKey);
		Assert.AreEqual(0, Outcome.AppliedCount);
		CollectionAssert.AreEqual(new[] { "Power", "Mode" }, Outcome.RefusedVars.ToArray());
	}

	/// <summary>Says no change was applied when the owner did not allow the node the form is about.</summary>
	[TestMethod]
	public void Test_04_NodeRefused_NoneApplied()
	{
		ThingControlReply Reply = new() { Ok = true, NodeRefused = true };
		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Power"]);

		Assert.AreEqual(ThingControlOutcomeKind.Partial, Outcome.Kind);
		Assert.AreEqual("ThingControlNoneApplied", Outcome.TitleKey);
		CollectionAssert.AreEqual(new[] { "Power" }, Outcome.RefusedVars.ToArray());
	}

	/// <summary>Counts every change as applied when the allowed parameters cover all those sent, and compares names exactly.</summary>
	[TestMethod]
	public void Test_05_AllowedCoversAll_Applied()
	{
		ThingControlReply Reply = new() { Ok = true, AllowedParameters = ["Mode", "Power", "Colour"] };
		Assert.AreEqual(ThingControlOutcomeKind.Applied, ThingControlRules.Decide(Reply, ["Power", "Mode"]).Kind);

		ThingControlReply OtherCase = new() { Ok = true, AllowedParameters = ["power"] };
		Assert.AreEqual(ThingControlOutcomeKind.Partial, ThingControlRules.Decide(OtherCase, ["Power"]).Kind);
	}

	/// <summary>Marks the field the thing refused, warns that earlier changes may be applied, and keeps the thing's reason out of what is shown.</summary>
	[TestMethod]
	public void Test_06_ParamError_FieldErrorOnSentField()
	{
		ThingControlReply Reply = new()
		{
			ErrorCondition = "bad-request",
			ParamErrors = [new ThingParamError("Brightness", "Syntax error.")]
		};
		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Power", "Brightness"]);

		Assert.AreEqual(ThingControlOutcomeKind.NotAccepted, Outcome.Kind);
		Assert.IsNull(Outcome.TitleKey);
		Assert.AreEqual("ThingControlMayBeApplied", Outcome.TextKey);
		Assert.AreEqual("ThingControlValueRefused", Outcome.FieldErrorKey);
		CollectionAssert.AreEqual(new[] { "Brightness" }, Outcome.FieldErrorVars.ToArray());
		Assert.IsFalse(Outcome.OffersRetry);
	}

	/// <summary>Marks no field for a refused parameter that was not sent, and marks a field once when the thing names it twice.</summary>
	[TestMethod]
	public void Test_07_ParamError_OnlySentFieldsOnce()
	{
		ThingControlReply Reply = new()
		{
			ErrorCondition = "bad-request",
			ParamErrors =
			[
				new ThingParamError("Other", "Invalid parameter type."),
				new ThingParamError("Mode", "Value not valid."),
				new ThingParamError("Mode", "Value not valid.")
			]
		};
		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Mode"]);

		Assert.AreEqual(ThingControlOutcomeKind.NotAccepted, Outcome.Kind);
		CollectionAssert.AreEqual(new[] { "Mode" }, Outcome.FieldErrorVars.ToArray());
	}

	/// <summary>Says the user may not change the thing when access is denied, with no retry.</summary>
	[TestMethod]
	public void Test_08_Forbidden_NoRetry()
	{
		foreach (string Condition in new[] { "forbidden", "not-authorized" })
		{
			ThingControlOutcome Outcome = ThingControlRules.Decide(new ThingControlReply { ErrorCondition = Condition }, ["Power"]);

			Assert.AreEqual(ThingControlOutcomeKind.Forbidden, Outcome.Kind, Condition);
			Assert.AreEqual("ThingControlForbidden", Outcome.TitleKey, Condition);
			Assert.IsNull(Outcome.TextKey, Condition);
			Assert.IsFalse(Outcome.OffersRetry, Condition);
		}
	}

	/// <summary>Says the controls have changed and must be opened again, with no retry, when the node or a parameter is gone, even with a parameter named.</summary>
	[TestMethod]
	public void Test_09_ItemNotFound_OutOfDate()
	{
		ThingControlReply Reply = new()
		{
			ErrorCondition = "item-not-found",
			ParamErrors = [new ThingParamError("Mode", "Parameter not found.")]
		};
		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Mode"]);

		Assert.AreEqual(ThingControlOutcomeKind.OutOfDate, Outcome.Kind);
		Assert.IsNull(Outcome.TitleKey);
		Assert.AreEqual("ThingControlOutOfDate", Outcome.TextKey);
		Assert.AreEqual(0, Outcome.FieldErrorVars.Count);
		Assert.IsFalse(Outcome.OffersRetry);

		Assert.AreEqual(ThingControlOutcomeKind.OutOfDate,
			ThingControlRules.Decide(new ThingControlReply { ErrorCondition = "item-not-found" }, ["Mode"]).Kind);
	}

	/// <summary>Says the thing could not be reached when no answer came, the thing is offline, or the error names no condition.</summary>
	[TestMethod]
	public void Test_10_NoAnswerOrOffline_Unreachable()
	{
		Assert.AreEqual(ThingControlOutcomeKind.Unreachable, ThingControlRules.Decide(ThingControlReply.Unanswered, ["Power"]).Kind);

		foreach (string? Condition in new[] { "recipient-unavailable", "service-unavailable", "remote-server-not-found",
			"remote-server-timeout", "gone", null })
		{
			ThingControlOutcome Outcome = ThingControlRules.Decide(new ThingControlReply { ErrorCondition = Condition }, ["Power"]);

			Assert.AreEqual(ThingControlOutcomeKind.Unreachable, Outcome.Kind, Condition ?? "null");
			Assert.IsTrue(Outcome.OffersRetry, Condition ?? "null");
		}
	}

	/// <summary>Says the thing could not apply the changes, that some may be applied, and offers a retry, for another error.</summary>
	[TestMethod]
	public void Test_11_OtherError_Failed()
	{
		foreach (string Condition in new[] { "internal-server-error", "bad-request", "undefined-condition" })
		{
			ThingControlOutcome Outcome = ThingControlRules.Decide(new ThingControlReply { ErrorCondition = Condition }, ["Power"]);

			Assert.AreEqual(ThingControlOutcomeKind.Failed, Outcome.Kind, Condition);
			Assert.AreEqual("ThingControlFailed", Outcome.TitleKey, Condition);
			Assert.AreEqual("ThingControlMayBeApplied", Outcome.TextKey, Condition);
			Assert.IsTrue(Outcome.OffersRetry, Condition);
		}
	}

	/// <summary>Reads the condition of an error, skipping its text and the control protocol's parameter error.</summary>
	[TestMethod]
	public void Test_12_ReadCondition_SkipsTextAndParamError()
	{
		XmlElement Error = Load("<error xmlns='jabber:client' type='modify'>" +
			"<text xmlns='urn:ietf:params:xml:ns:xmpp-stanzas'>Wrong.</text>" +
			"<paramError xmlns='urn:nf:iot:ctr:1.0' n='Brightness'>Syntax error.</paramError>" +
			"<bad-request xmlns='urn:ietf:params:xml:ns:xmpp-stanzas'/></error>");

		Assert.AreEqual("bad-request", ThingControlRules.ReadCondition(Error));
		Assert.IsNull(ThingControlRules.ReadCondition(null));
		Assert.IsNull(ThingControlRules.ReadCondition(Load("<error xmlns='jabber:client' type='cancel'/>")));
	}

	/// <summary>Reads the refused parameters in both namespaces of the control protocol, and leaves out others and those without a name.</summary>
	[TestMethod]
	public void Test_13_ReadParamErrors_BothNamespaces()
	{
		XmlElement Error = Load("<error xmlns='jabber:client' type='modify'>" +
			"<bad-request xmlns='urn:ietf:params:xml:ns:xmpp-stanzas'/>" +
			"<paramError xmlns='urn:nf:iot:ctr:1.0' n='Brightness'> Syntax error. </paramError>" +
			"<paramError xmlns='urn:ieee:iot:ctr:1.0' n='Mode'>Value not valid.</paramError>" +
			"<paramError xmlns='urn:example:other' n='Power'>Ignored.</paramError>" +
			"<paramError xmlns='urn:nf:iot:ctr:1.0'>No name.</paramError></error>");

		IReadOnlyList<ThingParamError> Errors = ThingControlRules.ReadParamErrors(Error);

		Assert.AreEqual(2, Errors.Count);
		Assert.AreEqual("Brightness", Errors[0].Var);
		Assert.AreEqual("Syntax error.", Errors[0].Text);
		Assert.AreEqual("Mode", Errors[1].Var);
		Assert.AreEqual("Value not valid.", Errors[1].Text);
		Assert.AreEqual(0, ThingControlRules.ReadParamErrors(null).Count);
	}

	/// <summary>Reads a refusal from a server's answer end to end: the parameter's field shows the error.</summary>
	[TestMethod]
	public void Test_14_ServerSyntaxError_EndToEnd()
	{
		XmlElement Error = Load("<error xmlns='jabber:client' type='modify'>" +
			"<bad-request xmlns=\"urn:ietf:params:xml:ns:xmpp-stanzas\"/>" +
			"<paramError xmlns=\"urn:nf:iot:ctr:1.0\" n=\"Brightness\">Syntax error.</paramError></error>");
		ThingControlReply Reply = new()
		{
			ErrorCondition = ThingControlRules.ReadCondition(Error),
			ParamErrors = ThingControlRules.ReadParamErrors(Error)
		};

		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Brightness"]);

		Assert.AreEqual(ThingControlOutcomeKind.NotAccepted, Outcome.Kind);
		CollectionAssert.AreEqual(new[] { "Brightness" }, Outcome.FieldErrorVars.ToArray());
	}

	/// <summary>Has every text the outcomes name in each language kept by hand, with the placeholders its arguments fill.</summary>
	[TestMethod]
	public void Test_15_Texts_InEveryHandKeptLanguage()
	{
		Dictionary<string, int> Keys = new(StringComparer.Ordinal)
		{
			["ThingControlSubtitle"] = 0
		};

		foreach (ThingControlOutcome Outcome in AllOutcomes())
		{
			AddKey(Keys, Outcome.TitleKey);
			AddKey(Keys, Outcome.TextKey);
			AddKey(Keys, Outcome.FieldErrorKey);
		}

		Assert.AreEqual(11, Keys.Count);

		foreach (string Code in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Code);

			foreach (KeyValuePair<string, int> Entry in Keys)
			{
				Assert.IsTrue(Values.TryGetValue(Entry.Key, out string? Value), $"{Code}: missing {Entry.Key}.");

				for (int i = 0; i < Entry.Value; i++)
					Assert.IsTrue(Value.Contains("{" + i + "}", StringComparison.Ordinal), $"{Code}: {Entry.Key} lacks {{{i}}}.");

				Assert.IsFalse(Value.Contains("{" + Entry.Value + "}", StringComparison.Ordinal), $"{Code}: {Entry.Key} has too many placeholders.");
				Assert.IsFalse(Value.Contains('·'), $"{Code}: {Entry.Key} uses a middle dot.");
			}
		}
	}

	/// <summary>Reads an accepted answer that lists nothing as everything allowed, as the library does: no element, an empty resp, or another element.</summary>
	[TestMethod]
	public void Test_16_ReadAccepted_NothingListed_AllAllowed()
	{
		XmlElement?[] Responses =
		[
			null,
			Load("<resp xmlns='urn:nf:iot:ctr:1.0'/>"),
			Load("<other xmlns='urn:nf:iot:ctr:1.0'><nd id='Hall'/><p n='Mode'/></other>")
		];

		foreach (XmlElement? Response in Responses)
		{
			ThingControlReply Reply = ThingControlRules.ReadAccepted(Response, [("Lamp", "MeteringTopology", null)]);

			Assert.IsTrue(Reply.Ok);
			Assert.IsNull(Reply.AllowedParameters);
			Assert.IsFalse(Reply.NodeRefused);
			Assert.AreEqual(ThingControlOutcomeKind.Applied, ThingControlRules.Decide(Reply, ["Power"]).Kind);
		}
	}

	/// <summary>Reads the nodes and parameters a server lists when the owner allowed only some, and names the changes left out.</summary>
	[TestMethod]
	public void Test_17_ReadAccepted_ServerListsSome_Partial()
	{
		XmlElement Response = Load("<resp xmlns=\"urn:nf:iot:ctr:1.0\"><nd id='Lamp' src='MeteringTopology'/>" +
			"<p n='Power'/><p n='Colour'/></resp>");

		ThingControlReply Reply = ThingControlRules.ReadAccepted(Response, [("Lamp", "MeteringTopology", null)]);

		Assert.IsTrue(Reply.Ok);
		Assert.IsFalse(Reply.NodeRefused);
		CollectionAssert.AreEqual(new[] { "Power", "Colour" }, Reply.AllowedParameters!.ToArray());

		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Power", "Mode"]);

		Assert.AreEqual(ThingControlOutcomeKind.Partial, Outcome.Kind);
		Assert.AreEqual("ThingControlSomeApplied", Outcome.TitleKey);
		CollectionAssert.AreEqual(new[] { "Mode" }, Outcome.RefusedVars.ToArray());
	}

	/// <summary>Says no change was applied when the answer lists other nodes than the form's, and counts the node allowed when it is listed.</summary>
	[TestMethod]
	public void Test_18_ReadAccepted_NodeNotListed_NoneApplied()
	{
		XmlElement Other = Load("<resp xmlns='urn:ieee:iot:ctr:1.0'><nd id='Hall' src='MeteringTopology'/><p n='Power'/></resp>");
		ThingControlReply Reply = ThingControlRules.ReadAccepted(Other, [("Lamp", "MeteringTopology", null)]);

		Assert.IsTrue(Reply.NodeRefused);

		ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["Power"]);

		Assert.AreEqual(ThingControlOutcomeKind.Partial, Outcome.Kind);
		Assert.AreEqual("ThingControlNoneApplied", Outcome.TitleKey);
		CollectionAssert.AreEqual(new[] { "Power" }, Outcome.RefusedVars.ToArray());

		XmlElement Same = Load("<resp xmlns='urn:nf:iot:ctr:1.0'><nd id='Lamp' src='MeteringTopology'/></resp>");
		ThingControlReply Listed = ThingControlRules.ReadAccepted(Same, [("Lamp", "MeteringTopology", null)]);

		Assert.IsFalse(Listed.NodeRefused);
		Assert.IsNull(Listed.AllowedParameters);
	}

	/// <summary>Counts a form about the thing itself as about a node with no name, and refuses nothing when the answer lists no nodes.</summary>
	[TestMethod]
	public void Test_19_IsNodeRefused_ThingItself()
	{
		Assert.IsFalse(ThingControlRules.IsNodeRefused(null, []));
		Assert.IsFalse(ThingControlRules.IsNodeRefused(null, [("Lamp", null, null)]));
		Assert.IsFalse(ThingControlRules.IsNodeRefused([(string.Empty, string.Empty, string.Empty)], []));
		Assert.IsFalse(ThingControlRules.IsNodeRefused([(null, null, null)], []));
		Assert.IsTrue(ThingControlRules.IsNodeRefused([("Lamp", null, null)], []));
	}

	/// <summary>Compares the parts of nodes exactly, with a missing part as empty, and finds the form's node anywhere in the list.</summary>
	[TestMethod]
	public void Test_20_IsNodeRefused_ExactParts()
	{
		(string? NodeId, string? SourceId, string? Partition)[] FormNodes = [("Lamp", "MeteringTopology", string.Empty)];

		Assert.IsFalse(ThingControlRules.IsNodeRefused([("Lamp", "MeteringTopology", null)], FormNodes));
		Assert.IsFalse(ThingControlRules.IsNodeRefused([("Hall", null, null), ("Lamp", "MeteringTopology", null)], FormNodes));
		Assert.IsTrue(ThingControlRules.IsNodeRefused([("lamp", "MeteringTopology", null)], FormNodes));
		Assert.IsTrue(ThingControlRules.IsNodeRefused([("Lamp", "Other", null)], FormNodes));
		Assert.IsTrue(ThingControlRules.IsNodeRefused([("Lamp", "MeteringTopology", "P1")], FormNodes));
	}

	/// <summary>Maps every outcome to what the page does, the banner's tone and whether it offers a retry: only a thing out of reach or another failure can be tried again.</summary>
	[TestMethod]
	public void Test_21_PageActionToneAndRetry_EveryKind()
	{
		(ThingControlReply Reply, ThingControlOutcomeKind Kind, FormResultKind PageAction, FormBannerTone Tone, bool Retry)[] Cases =
		[
			(new ThingControlReply { Ok = true }, ThingControlOutcomeKind.Applied, FormResultKind.DoneAndReload, FormBannerTone.Success, false),
			(new ThingControlReply { Ok = true, AllowedParameters = ["B"] }, ThingControlOutcomeKind.Partial, FormResultKind.Stay, FormBannerTone.Warning, false),
			(new ThingControlReply { ErrorCondition = "bad-request", ParamErrors = [new ThingParamError("A", "Syntax error.")] },
				ThingControlOutcomeKind.NotAccepted, FormResultKind.Stay, FormBannerTone.Warning, false),
			(new ThingControlReply { ErrorCondition = "forbidden" }, ThingControlOutcomeKind.Forbidden, FormResultKind.Stay, FormBannerTone.Error, false),
			(new ThingControlReply { ErrorCondition = "item-not-found" }, ThingControlOutcomeKind.OutOfDate, FormResultKind.Stay, FormBannerTone.Error, false),
			(ThingControlReply.Unanswered, ThingControlOutcomeKind.Unreachable, FormResultKind.Stay, FormBannerTone.Error, true),
			(new ThingControlReply { ErrorCondition = "internal-server-error" }, ThingControlOutcomeKind.Failed, FormResultKind.Stay, FormBannerTone.Error, true)
		];

		HashSet<ThingControlOutcomeKind> Seen = [];

		foreach ((ThingControlReply Reply, ThingControlOutcomeKind Kind, FormResultKind PageAction, FormBannerTone Tone, bool Retry) in Cases)
		{
			ThingControlOutcome Outcome = ThingControlRules.Decide(Reply, ["A"]);

			Assert.AreEqual(Kind, Outcome.Kind);
			Assert.AreEqual(PageAction, ThingControlRules.PageActionOf(Outcome.Kind), Kind.ToString());
			Assert.AreEqual(Tone, ThingControlRules.ToneOf(Outcome.Kind), Kind.ToString());
			Assert.AreEqual(Retry, Outcome.OffersRetry, Kind.ToString());
			Seen.Add(Kind);
		}

		Assert.AreEqual(Enum.GetValues<ThingControlOutcomeKind>().Length, Seen.Count);
	}

	private static IEnumerable<ThingControlOutcome> AllOutcomes()
	{
		yield return ThingControlRules.Decide(new ThingControlReply { Ok = true }, ["A"]);
		yield return ThingControlRules.Decide(new ThingControlReply { Ok = true, AllowedParameters = ["A"] }, ["A", "B"]);
		yield return ThingControlRules.Decide(new ThingControlReply { Ok = true, NodeRefused = true }, ["A"]);
		yield return ThingControlRules.Decide(new ThingControlReply { ErrorCondition = "bad-request", ParamErrors = [new ThingParamError("A", "x")] }, ["A"]);
		yield return ThingControlRules.Decide(new ThingControlReply { ErrorCondition = "forbidden" }, ["A"]);
		yield return ThingControlRules.Decide(new ThingControlReply { ErrorCondition = "item-not-found" }, ["A"]);
		yield return ThingControlRules.Decide(ThingControlReply.Unanswered, ["A"]);
		yield return ThingControlRules.Decide(new ThingControlReply { ErrorCondition = "internal-server-error" }, ["A"]);
	}

	/// <summary>Adds a text with the number of arguments it takes: two counts, the refused fields' names, or the thing's name.</summary>
	private static void AddKey(Dictionary<string, int> Keys, string? Key)
	{
		if (Key is null)
			return;

		Keys[Key] = Key switch
		{
			"ThingControlSomeApplied" => 2,
			"ThingControlNoneApplied" or "ThingControlMayBeApplied" or "ThingControlChangesKept" or "ThingControlOutOfDate" => 0,
			_ => 1
		};
	}

	private static XmlElement Load(string Xml)
	{
		XmlDocument Document = new();
		Document.LoadXml(Xml);
		return Document.DocumentElement!;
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
