using System.Globalization;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UnitTests.Xml
{
	/// <summary>Checks how XML is read into its details: labels, merged parts, parts that open straight into their main part,
	/// numbered lists, previews, how values are written, references to a contract, and XML that can't be read.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class XmlModelBuilderTests
	{
		/// <summary>A FHIR bundle with a service request and a patient, cut down from the CT scan example's ServiceRequest.xml.</summary>
		private const string ServiceRequest = """
			<?xml version="1.0" encoding="UTF-8"?>
			<!-- FHIR R5 Bundle. All persons are FICTITIOUS. -->
			<Bundle xmlns="http://hl7.org/fhir">
			  <identifier>
			    <system value="urn:oid:2.16.840.1.113883.19.4.1"/>
			    <value value="CTR-2025-000123"/>
			  </identifier>
			  <type value="collection"/>
			  <timestamp value="2025-12-18T09:30:00-05:00"/>
			  <entry>
			    <fullUrl value="urn:uuid:7b1e2c3d-0001-4a5b-9c8d-000000000001"/>
			    <resource>
			      <ServiceRequest>
			        <identifier>
			          <system value="urn:oid:2.16.840.1.113883.19.8.1"/>
			          <value value="ORD-2025-55501"/>
			        </identifier>
			        <status value="active"/>
			        <intent value="order"/>
			        <category>
			          <coding>
			            <system value="http://snomed.info/sct"/>
			            <code value="363679005"/>
			            <display value="Imaging"/>
			          </coding>
			        </category>
			        <priority value="urgent"/>
			        <code>
			          <concept>
			            <coding>
			              <system value="http://loinc.org"/>
			              <code value="46305-9"/>
			              <display value="CT Whole body"/>
			            </coding>
			            <text value="CT Whole body (without contrast)"/>
			          </concept>
			        </code>
			        <orderDetail>
			          <parameter>
			            <code>
			              <text value="Contrast agent administration"/>
			            </code>
			            <valueBoolean value="false"/>
			          </parameter>
			        </orderDetail>
			        <subject>
			          <reference value="urn:uuid:7b1e2c3d-0002-4a5b-9c8d-000000000002"/>
			          <display value="Alex Testpatient"/>
			        </subject>
			        <occurrenceDateTime value="2025-12-22T09:00:00-05:00"/>
			        <reason>
			          <concept>
			            <coding>
			              <system value="http://hl7.org/fhir/sid/icd-10-cm"/>
			              <code value="R50.9"/>
			              <display value="Fever, unspecified"/>
			            </coding>
			          </concept>
			        </reason>
			        <reason>
			          <concept>
			            <coding>
			              <system value="http://hl7.org/fhir/sid/icd-10-cm"/>
			              <code value="R63.4"/>
			              <display value="Abnormal weight loss"/>
			            </coding>
			          </concept>
			        </reason>
			        <note>
			          <text value="Diagnostic work-up of unexplained systemic symptoms: persistent fever and weight loss."/>
			        </note>
			      </ServiceRequest>
			    </resource>
			  </entry>
			  <entry>
			    <fullUrl value="urn:uuid:7b1e2c3d-0002-4a5b-9c8d-000000000002"/>
			    <resource>
			      <Patient>
			        <identifier>
			          <system value="urn:oid:2.16.840.1.113883.19.5.1"/>
			          <value value="PAT-0000042"/>
			        </identifier>
			        <name>
			          <use value="official"/>
			          <family value="Testpatient"/>
			          <given value="Alex"/>
			        </name>
			        <birthDate value="1970-01-01"/>
			      </Patient>
			    </resource>
			  </entry>
			</Bundle>
			""";

		/// <summary>The start of a CDA referral note, cut down from the CT scan example's ReferralNote.xml.</summary>
		private const string ReferralNote = """
			<?xml version="1.0" encoding="UTF-8"?>
			<ClinicalDocument xmlns="urn:hl7-org:v3" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:schemaLocation="urn:hl7-org:v3 CDA.xsd">
			  <realmCode code="US"/>
			  <id root="2.16.840.1.113883.19.4.1" extension="CTR-2025-000123"/>
			  <code code="57133-1" codeSystem="2.16.840.1.113883.6.1" codeSystemName="LOINC" displayName="Referral Note"/>
			  <title>Referral for Urgent Whole-Body CT (without contrast)</title>
			  <effectiveTime value="20251218093000-0500"/>
			</ClinicalDocument>
			""";

		/// <summary>The machine-readable Create part of the Membership example contract.</summary>
		private const string MembershipCreate = """
			<Create xmlns="https://paiwise.tagroot.io/Schema/NeuroFeatures.xsd">
				<TokenID>
					<Random />
				</TokenID>
				<Creator>
					<RoleReference role="Owner"/>
				</Creator>
				<Owner>
					<RoleReference role="Member"/>
				</Owner>
				<TrustProvider>
					<RoleReference role="TrustProvider"/>
				</TrustProvider>
				<Value>
					<ParameterReference parameter="Value"/>
				</Value>
				<Currency>
					<ParameterReference parameter="Currency"/>
				</Currency>
				<CreatorCanDestroy>
					<Boolean>true</Boolean>
				</CreatorCanDestroy>
				<Definition>
					<Membership xmlns="https://lab.tagroot.io/Downloads/SimpleOrganization.xsd">
						<Layout2D xmlns="http://waher.se/Schema/Layout2D.xsd" width="1684px" height="1190px">
							<SolidPen id="BlackPen" color="Black" width="1px"/>
							<SolidPen id="WhitePen" color="White" width="1px"/>
							<Rectangle x="0%" y="0%" x2="100%" y2="100%" pen="BlackPen"/>
						</Layout2D>
					</Membership>
				</Definition>
			</Create>
			""";

		/// <summary>Makes labels in sentence case, split where the case changes and before digits, keeping runs of capitals.</summary>
		[TestMethod]
		public void Test_01_FromName_SentenceCaseKeepsCapitals()
		{
			Assert.AreEqual("Occurrence date time", XmlLabels.FromName("occurrenceDateTime"));
			Assert.AreEqual("Full url", XmlLabels.FromName("fullUrl"));
			Assert.AreEqual("ID", XmlLabels.FromName("ID"));
			Assert.AreEqual("Token ID", XmlLabels.FromName("TokenID"));
			Assert.AreEqual("Layout 2D", XmlLabels.FromName("Layout2D"));
			Assert.AreEqual("Service request", XmlLabels.FromName("ServiceRequest"));
			Assert.AreEqual("XML http request", XmlLabels.FromName("XMLHttpRequest"));
			Assert.AreEqual("Patient name", XmlLabels.FromName("patient_name"));
			Assert.AreEqual("Postal code", XmlLabels.FromName("postal-code"));
			Assert.AreEqual("Trust provider", XmlLabels.FromName("TrustProvider"));
		}

		/// <summary>Shows a namespace without its scheme, and finds the host of a web address namespace.</summary>
		[TestMethod]
		public void Test_02_Namespace_WithoutScheme()
		{
			Assert.AreEqual("hl7.org/fhir", XmlLabels.NamespaceText("http://hl7.org/fhir"));
			Assert.AreEqual("hl7-org:v3", XmlLabels.NamespaceText("urn:hl7-org:v3"));
			Assert.AreEqual("paiwise.tagroot.io/Schema/NeuroFeatures.xsd",
				XmlLabels.NamespaceText("https://paiwise.tagroot.io/Schema/NeuroFeatures.xsd"));
			Assert.AreEqual("paiwise.tagroot.io", XmlLabels.NamespaceHost("https://paiwise.tagroot.io/Schema/NeuroFeatures.xsd"));
			Assert.AreEqual(string.Empty, XmlLabels.NamespaceHost("urn:nf:iot:leg:sc:1.0"));
			Assert.AreEqual(string.Empty, XmlLabels.NamespaceText(null));
		}

		/// <summary>Shows the root with its namespace, its values, a part row and the numbered list of entries.</summary>
		[TestMethod]
		public void Test_03_Root_ValuesPartsAndList()
		{
			XmlLevel Root = Build(ServiceRequest).Root!;

			Assert.AreEqual("Bundle", Root.Heading);
			Assert.AreEqual("hl7.org/fhir", Root.Caption);
			CollectionAssert.AreEqual(new[] { "Type", "Timestamp" }, Root.Values.Select(Value => Value.Label).ToArray());
			Assert.AreEqual("collection", Root.Values[0].Text);
			Assert.AreEqual("18 Dec 2025, 15:30", Root.Values[1].Text);

			Assert.AreEqual(1, Root.Parts.Count);
			Assert.AreEqual("Identifier", Root.Parts[0].Name);
			Assert.AreEqual("CTR-2025-000123", Root.Parts[0].Preview);

			Assert.AreEqual(1, Root.Groups.Count);
			Assert.AreEqual("Entry", Root.Groups[0].Label);
			CollectionAssert.AreEqual(new[] { 1, 2 }, Root.Groups[0].Parts.Select(Part => Part.Number).ToArray());
			CollectionAssert.AreEqual(new[] { "Service request", "Patient" }, Root.Groups[0].Parts.Select(Part => Part.Title).ToArray());
			StringAssert.StartsWith(Root.Groups[0].Parts[0].Preview, "ORD-2025-55501, active, order");
		}

		/// <summary>Opens an entry, which has a few values and one bigger part, straight into that part, with its own values
		/// first.</summary>
		[TestMethod]
		public void Test_04_Entry_OpensStraightIntoMainPart()
		{
			XmlLevel Entry = Build(ServiceRequest).Root!.Groups[0].Parts[0].Target;

			Assert.AreEqual("Service request", Entry.Heading);
			Assert.AreEqual("Entry 1 of 2", Entry.Caption);
			Assert.AreEqual("Entry 1", Entry.Crumb);
			Assert.AreEqual("Entry 1 › Service request", Entry.Path);
			Assert.AreEqual("Full url", Entry.Values[0].Label);
			Assert.AreEqual("urn:uuid:7b1e2c3d-0001-4a5b-9c8d-000000000001", Entry.Values[0].Text);
			CollectionAssert.AreEqual(new[] { "Full url", "Status", "Intent", "Priority", "Occurrence date time", "Note" },
				Entry.Values.Select(Value => Value.Label).ToArray());
			CollectionAssert.AreEqual(new[] { "Identifier", "Category", "Code", "Order detail", "Subject" },
				Entry.Parts.Select(Part => Part.Name).ToArray());
			Assert.AreEqual(13, Entry.Line);
		}

		/// <summary>Merges a part with one element in it: into a value when it ends in one, else into a row with the outer
		/// label.</summary>
		[TestMethod]
		public void Test_05_Merging_ValuesAndRows()
		{
			XmlLevel Entry = Build(ServiceRequest).Root!.Groups[0].Parts[0].Target;

			XmlValue Note = Entry.Values.Single(Value => Value.Label == "Note");
			StringAssert.StartsWith(Note.Text, "Diagnostic work-up");

			XmlPart Code = Entry.Parts.Single(Part => Part.Name == "Code");
			Assert.AreEqual("46305-9, CT Whole body, CT Whole body (without contrast)", Code.Preview);
			Assert.AreEqual("Code", Code.Target.Heading);

			XmlPart OrderDetail = Entry.Parts.Single(Part => Part.Name == "Order detail");
			Assert.AreEqual("Contrast agent administration, No", OrderDetail.Preview);
			CollectionAssert.AreEqual(new[] { "Code", "Value boolean" }, OrderDetail.Target.Values.Select(Value => Value.Label).ToArray());
			Assert.AreEqual("No", OrderDetail.Target.Values[1].Text);
		}

		/// <summary>Numbers parts of the same name in one list. An item with no main part shows its preview as its name.</summary>
		[TestMethod]
		public void Test_06_Repeats_NumberedWithPreviewNames()
		{
			XmlLevel Entry = Build(ServiceRequest).Root!.Groups[0].Parts[0].Target;
			XmlGroup Reasons = Entry.Groups.Single();

			Assert.AreEqual("Reason", Reasons.Label);
			Assert.AreEqual(2, Reasons.Parts.Count);
			Assert.IsTrue(Reasons.Parts.All(Part => Part.ShowsPreviewAsName));
			Assert.AreEqual("R50.9, Fever, unspecified", Reasons.Parts[0].Title);
			Assert.AreEqual(2, Reasons.Parts[1].Number);

			XmlLevel Reason = Reasons.Parts[0].Target;
			Assert.AreEqual("Reason", Reason.Heading);
			Assert.AreEqual("Reason 1 of 2", Reason.Caption);
			Assert.AreEqual("Entry 1 › Service request › Reason 1", Reason.Path);
			CollectionAssert.AreEqual(new[] { "System", "Code", "Display" }, Reason.Values.Select(Value => Value.Label).ToArray());
			Assert.AreEqual(XmlValueKind.Link, Reason.Values[0].Kind);
		}

		/// <summary>Leaves addresses such as urn: and http: values out of previews.</summary>
		[TestMethod]
		public void Test_07_Preview_SkipsAddresses()
		{
			XmlLevel Entry = Build(ServiceRequest).Root!.Groups[0].Parts[0].Target;

			Assert.AreEqual("ORD-2025-55501", Entry.Parts.Single(Part => Part.Name == "Identifier").Preview);
			Assert.AreEqual("Alex Testpatient", Entry.Parts.Single(Part => Part.Name == "Subject").Preview);
			Assert.AreEqual("363679005, Imaging", Entry.Parts.Single(Part => Part.Name == "Category").Preview);
			Assert.IsTrue(XmlValueFormat.IsUriLike("urn:oid:2.16.840.1.113883.19.4.1"));
			Assert.IsTrue(XmlValueFormat.IsUriLike("tel:+00-000-000-0000"));
			Assert.IsFalse(XmlValueFormat.IsUriLike("Note: this has spaces"));
			Assert.IsFalse(XmlValueFormat.IsUriLike("09:30"));
		}

		/// <summary>Writes dates and times in the app's format and local time, months, durations and yes and no.</summary>
		[TestMethod]
		public void Test_08_Format_DatesDurationsBooleans()
		{
			XmlViewWording Wording = English();
			CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");
			TimeZoneInfo Zone = PlusOne();

			Assert.AreEqual("18 Dec 2025, 15:30", XmlValueFormat.FormatText("2025-12-18T09:30:00-05:00", Wording, Culture, Zone));
			Assert.AreEqual("18 Dec 2025, 15:30", XmlValueFormat.FormatText("2025-12-18T14:30:00Z", Wording, Culture, Zone));
			Assert.AreEqual("22 Dec 2025, 09:00", XmlValueFormat.FormatText("2025-12-22T09:00:00", Wording, Culture, Zone));
			Assert.AreEqual("1 Jan 1970", XmlValueFormat.FormatText("1970-01-01", Wording, Culture, Zone));
			Assert.AreEqual("November 2026", XmlValueFormat.FormatText("2026-11", Wording, Culture, Zone));
			Assert.AreEqual("1 year", XmlValueFormat.FormatText("P1Y", Wording, Culture, Zone));
			Assert.AreEqual("2 days, 3 hours", XmlValueFormat.FormatText("P2DT3H", Wording, Culture, Zone));
			Assert.AreEqual("Negative 30 minutes", XmlValueFormat.FormatText("-PT30M", Wording, Culture, Zone));
			Assert.AreEqual("Yes", XmlValueFormat.FormatText("true", Wording, Culture, Zone));
			Assert.AreEqual("No", XmlValueFormat.FormatText("false", Wording, Culture, Zone));
			Assert.AreEqual("P", XmlValueFormat.FormatText("P", Wording, Culture, Zone));
			Assert.AreEqual("PT", XmlValueFormat.FormatText("PT", Wording, Culture, Zone));
		}

		/// <summary>Keeps numbers and codes exactly as they are written.</summary>
		[TestMethod]
		public void Test_09_Format_NumbersKeptAsWritten()
		{
			XmlViewWording Wording = English();
			CultureInfo Culture = CultureInfo.GetCultureInfo("sv-SE");
			TimeZoneInfo Zone = PlusOne();

			foreach (string Raw in new[] { "0.50", "007", "1E3", "1532.4", "20251222", "20251218093000-0500", "R50.9", "TRUE", "2026" })
				Assert.AreEqual(Raw, XmlValueFormat.FormatText(Raw, Wording, Culture, Zone));

			XmlLevel Root = Build(ReferralNote).Root!;
			Assert.AreEqual("20251218093000-0500", Root.Values.Single(Value => Value.Label == "Effective time").Text);
		}

		/// <summary>Shows long base64 as binary data with its size, and keeps hexadecimal and short base64 as text.</summary>
		[TestMethod]
		public void Test_10_Format_Base64AsBinaryData()
		{
			XmlViewWording Wording = English();
			CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");
			string Base64 = Convert.ToBase64String(Enumerable.Range(0, 64).Select(i => (byte)(i * 7)).ToArray());
			string Hex = string.Concat(Enumerable.Repeat("a3f1", 16));

			(string Text, XmlValueKind Kind, _) = XmlValueFormat.Format(Base64, Wording, Culture, PlusOne());
			Assert.AreEqual(XmlValueKind.Binary, Kind);
			Assert.AreEqual("Binary data, 64 B", Text);

			Assert.IsTrue(XmlValueFormat.IsBase64(Base64, out long Size));
			Assert.AreEqual(64, Size);
			Assert.IsFalse(XmlValueFormat.IsBase64(Hex, out _));
			Assert.IsFalse(XmlValueFormat.IsBase64("SGVsbG8gd29ybGQ=", out _));
			Assert.IsFalse(XmlValueFormat.IsBase64(Base64[..^4] + "a b=", out _));
			Assert.AreEqual(XmlValueKind.Text, XmlValueFormat.Format(Hex, Wording, Culture, PlusOne()).Kind);
		}

		/// <summary>Shows a web address as a link without https, and opens the address itself.</summary>
		[TestMethod]
		public void Test_11_Format_WebAddressAsLink()
		{
			(string Text, XmlValueKind Kind, string? Url) = XmlValueFormat.Format("https://solarpark.example.org/reports/2026-11", English(),
				CultureInfo.GetCultureInfo("en-GB"), PlusOne());

			Assert.AreEqual(XmlValueKind.Link, Kind);
			Assert.AreEqual("solarpark.example.org/reports/2026-11", Text);
			Assert.AreEqual("https://solarpark.example.org/reports/2026-11", Url);
			Assert.AreEqual(XmlValueKind.Text, XmlValueFormat.Format("urn:oid:1.2.3", English(), CultureInfo.InvariantCulture, PlusOne()).Kind);
		}

		/// <summary>Shows the label of a lone empty element as the value, and merges a part ending in a path of parts into a
		/// row that previews the path.</summary>
		[TestMethod]
		public void Test_12_Create_EmptyChildAndPathPreview()
		{
			XmlLevel Root = Build(MembershipCreate).Root!;

			Assert.AreEqual("Create", Root.Heading);
			Assert.AreEqual("paiwise.tagroot.io/Schema/NeuroFeatures.xsd", Root.Caption);
			Assert.AreEqual("Random", Root.Values.Single(Value => Value.Label == "Token ID").Text);
			Assert.AreEqual("Yes", Root.Values.Single(Value => Value.Label == "Creator can destroy").Text);

			XmlPart Definition = Root.Parts.Single();
			Assert.AreEqual("Definition", Definition.Name);
			Assert.AreEqual("Membership › Layout 2D", Definition.Preview);
			Assert.AreEqual("Definition", Definition.Target.Heading);
			Assert.AreEqual("waher.se/Schema/Layout2D.xsd", Definition.Target.Caption);
			CollectionAssert.AreEqual(new[] { "Width", "Height" }, Definition.Target.Values.Select(Value => Value.Label).ToArray());
			Assert.AreEqual("Solid pen", Definition.Target.Groups.Single().Label);
		}

		/// <summary>Resolves references to the contract's parameters and roles: values marked as taken from the contract, the
		/// person who signed with the role under them, and the "when they sign" wording before anyone has.</summary>
		[TestMethod]
		public void Test_13_References_WithContext()
		{
			XmlViewContext Context = new(
				new Dictionary<string, string>() { ["value"] = "300", ["Currency"] = "SEK" },
				new Dictionary<string, IReadOnlyList<XmlViewSigner>>()
				{
					["Owner"] = [new XmlViewSigner("Lund Climbing Club", "owner-id@legal.example")],
					["Member"] = [new XmlViewSigner("Elin Berg", "member-id@legal.example")]
				});

			XmlLevel Root = Build(MembershipCreate, Context).Root!;

			XmlValue Creator = Root.Values.Single(Value => Value.Label == "Creator");
			Assert.AreEqual("Lund Climbing Club", Creator.Text);
			Assert.AreEqual(XmlValueKind.Role, Creator.Kind);
			CollectionAssert.AreEqual(new[] { "The Owner" }, Creator.Captions.ToArray());
			Assert.AreEqual("owner-id@legal.example", Creator.LegalId);

			XmlValue Trust = Root.Values.Single(Value => Value.Label == "Trust provider");
			Assert.AreEqual(XmlValueKind.RoleWaiting, Trust.Kind);
			Assert.AreEqual("When Trust provider signs", Trust.Text);

			XmlValue Amount = Root.Values.Single(Value => Value.Label == "Value");
			Assert.AreEqual("300", Amount.Text);
			Assert.AreEqual(XmlValueKind.Parameter, Amount.Kind);
			Assert.AreEqual("SEK", Root.Values.Single(Value => Value.Label == "Currency").Text);
		}

		/// <summary>Without a contract, shows what a reference names, as plain text.</summary>
		[TestMethod]
		public void Test_14_References_WithoutContext()
		{
			XmlLevel Root = Build(MembershipCreate).Root!;

			XmlValue Creator = Root.Values.Single(Value => Value.Label == "Creator");
			Assert.AreEqual("Owner", Creator.Text);
			Assert.AreEqual(XmlValueKind.Text, Creator.Kind);
			Assert.AreEqual("Value", Root.Values.Single(Value => Value.Label == "Value").Text);
		}

		/// <summary>Shows text with attributes as the value with the attributes under it, an element with several attributes as
		/// a part, and hides namespace declarations and xsi: attributes.</summary>
		[TestMethod]
		public void Test_15_Attributes_CaptionsPartsAndHidden()
		{
			XmlLevel Payout = Build("<Payout xmlns='https://solarpark.example.org/Schema/Payout.xsd'><Amount currency='TST'>12.40</Amount>" +
				"<Unit a='1' b='2'/></Payout>").Root!;

			XmlValue Amount = Payout.Values.Single();
			Assert.AreEqual("12.40", Amount.Text);
			CollectionAssert.AreEqual(new[] { "Currency: TST" }, Amount.Captions.ToArray());
			Assert.AreEqual("1, 2", Payout.Parts.Single(Part => Part.Name == "Unit").Preview);

			XmlLevel Cda = Build(ReferralNote).Root!;
			Assert.AreEqual("hl7-org:v3", Cda.Caption);
			Assert.IsFalse(Cda.Values.Any(Value => Value.Label.Contains("Schema", StringComparison.Ordinal) || Value.Label == "Xsi"));
			Assert.AreEqual("US", Cda.Values.Single(Value => Value.Label == "Realm code").Text);
			Assert.AreEqual("Referral for Urgent Whole-Body CT (without contrast)", Cda.Values.Single(Value => Value.Label == "Title").Text);
			Assert.AreEqual("57133-1, 2.16.840.1.113883.6.1, LOINC, Referral Note", Cda.Parts.Single(Part => Part.Name == "Code").Preview);
		}

		/// <summary>Shows XML that isn't well-formed as its lines of plain text, without details.</summary>
		[TestMethod]
		public void Test_16_Malformed_TextOnly()
		{
			XmlDocumentModel Model = Build("<Observation>\n  <status value=\"final\"/>\n  <unit value=\"10*9/L\"\n</Observation>");

			Assert.IsFalse(Model.IsWellFormed);
			Assert.IsNull(Model.Root);
			Assert.AreEqual(4, Model.Lines.Count);
			Assert.AreEqual(XmlTokenKind.Text, Model.Tokens[1].Single().Kind);
			Assert.IsFalse(Build(string.Empty).IsWellFormed);
		}

		/// <summary>Refuses a DTD, so an external entity is never read and the text is shown as it is.</summary>
		[TestMethod]
		public void Test_17_Dtd_Refused()
		{
			string Xml = "<?xml version=\"1.0\"?>\n<!DOCTYPE note [<!ENTITY secret SYSTEM \"file:///c:/windows/win.ini\">]>\n" +
				"<note>&secret;</note>";

			XmlDocumentModel Model = Build(Xml);

			Assert.IsFalse(Model.IsWellFormed);
			Assert.AreEqual(Xml, Model.Text);
			Assert.IsNull(XmlModelBuilder.TryLoad(Xml));
			Assert.IsNull(XmlModelBuilder.TryLoad("<!DOCTYPE a [<!ENTITY b \"c\">]><a>&b;</a>"));
		}

		/// <summary>Indents XML that isn't indented by two spaces, keeps indented XML as it is, and knows each element's
		/// line.</summary>
		[TestMethod]
		public void Test_18_Indentation_AndLines()
		{
			XmlDocumentModel Flat = Build("<?xml version=\"1.0\" encoding=\"UTF-8\"?><a><b x=\"1\" y=\"2\"/><c>t</c></a>");

			CollectionAssert.AreEqual(new[] { "<?xml version=\"1.0\" encoding=\"UTF-8\"?>", "<a>", "  <b x=\"1\" y=\"2\" />", "  <c>t</c>", "</a>" },
				Flat.Lines.ToArray());
			Assert.AreEqual(2, Flat.Root!.Line);
			Assert.AreEqual(3, Flat.Root.Parts.Single().Target.Line);
			Assert.AreEqual(4, Flat.Root.Values.Single().Line);

			string Tabbed = "<a>\r\n\t<b>t</b>\r\n</a>\r\n";
			XmlDocumentModel Indented = Build(Tabbed);
			Assert.AreEqual("<a>\n\t<b>t</b>\n</a>\n", Indented.Text);
			Assert.AreEqual(3, Indented.Lines.Count);
			Assert.AreEqual("  <b>t</b>", Indented.ShownLines[1]);
		}

		/// <summary>Colours element names and brackets, attribute names, attribute values and comments.</summary>
		[TestMethod]
		public void Test_19_Syntax_Colours()
		{
			IReadOnlyList<XmlTextToken>[] Lines = XmlSyntax.Colour(["<code value=\"46305-9\"/>", "<!-- a", "comment -->", "<t>x</t>"]);

			CollectionAssert.AreEqual(new[] { XmlTokenKind.Element, XmlTokenKind.Text, XmlTokenKind.AttributeName, XmlTokenKind.Text,
				XmlTokenKind.AttributeValue, XmlTokenKind.Element }, Lines[0].Select(Token => Token.Kind).ToArray());
			Assert.AreEqual("\"46305-9\"", Lines[0][4].Text);
			Assert.AreEqual(XmlTokenKind.Comment, Lines[1].Single().Kind);
			Assert.AreEqual(XmlTokenKind.Comment, Lines[2].Single().Kind);
			CollectionAssert.AreEqual(new[] { "<t>", "x", "</t>" }, Lines[3].Select(Token => Token.Text).ToArray());
		}

		/// <summary>Wraps a long line into rows with a hanging indent beside its number, and marks the parts a search finds.</summary>
		[TestMethod]
		public void Test_20_LineLayout_HangingIndentAndMarks()
		{
			string Line = "    alpha beta gamma delta epsilon zeta eta theta";
			List<XmlTextToken> Row = XmlLineLayout.RowTokens(Line, [new XmlTextToken(XmlTokenKind.Text, Line)],
				[XmlLinePart.Text(0, Line.Length)], false, false, [new XmlTextRange(10, 4, XmlMarkKind.Current)], Fold => string.Empty);
			IReadOnlyList<XmlTextToken> Laid = XmlLineLayout.Layout(Row, 36);

			string Shown = string.Concat(Laid.Select(Token => Token.Text));
			string[] Rows = Shown.Split('\n');

			Assert.AreEqual(" 7  ", XmlLineLayout.Gutter(7, 2, true));
			Assert.AreEqual("    ", XmlLineLayout.Gutter(7, 2, false));
			Assert.AreEqual("    alpha beta gamma delta epsilon ", Rows[0]);
			Assert.AreEqual(new string(' ', 4 + 4) + "zeta eta theta", Rows[1]);
			Assert.IsTrue(Rows.All(Text => Text.Length <= 36));
			Assert.AreEqual("beta", Laid.Single(Token => Token.Mark == XmlMarkKind.Current).Text);
		}

		/// <summary>Finds values by label or text with their path, and each place a term is written in the lines.</summary>
		[TestMethod]
		public void Test_21_Search_DetailsAndLines()
		{
			XmlDocumentModel Model = Build(ServiceRequest);

			IReadOnlyList<XmlSearchMatch> Matches = XmlSearch.FindDetails(Model.Root!, "fever");
			Assert.AreEqual(2, Matches.Count);
			Assert.AreEqual("Entry 1 › Service request › Reason 1", Matches[1].Path);
			Assert.AreEqual("Display", Matches[1].Label);
			Assert.AreEqual("Entry 1 › Service request", Matches[0].Path);
			Assert.AreEqual("Note", Matches[0].Label);

			IReadOnlyList<XmlLineMatch> Lines = XmlSearch.FindLines(Model.ShownLines, "FEVER");
			Assert.AreEqual(2, Lines.Count);
			Assert.AreEqual("fever", Model.ShownLines[Lines[0].Line - 1].Substring(Lines[0].Start, Lines[0].Length).ToLowerInvariant());
			Assert.AreEqual(0, XmlSearch.FindLines(Model.ShownLines, "  ").Count);
		}

		/// <summary>Reads XML nested 128 deep into details on a small stack, and shows deeper XML as text, so crafted XML can't
		/// end the app.</summary>
		[TestMethod]
		public void Test_22_Depth_TooDeepShowsAsText()
		{
			XmlDocumentModel? Deepest = null;
			Thread Reader = new(() => Deepest = Build(Nested(128)), 128 * 1024);
			Reader.Start();
			Reader.Join();

			Assert.IsTrue(Deepest!.IsWellFormed);

			string TooDeep = Nested(129);
			XmlDocumentModel Model = Build(TooDeep);
			Assert.IsFalse(Model.IsWellFormed);
			Assert.AreEqual(TooDeep, Model.Text);
			Assert.IsFalse(Build(Nested(20000)).IsWellFormed);
		}

		/// <summary>Names an item of a list after the list when it has nothing to preview, rather than leaving it without a
		/// title.</summary>
		[TestMethod]
		public void Test_23_Repeats_NothingToPreviewNamedAfterList()
		{
			XmlGroup Entries = Build("<r><e x='urn:a' y='urn:b'/><e x='urn:c' y='urn:d'/></r>").Root!.Groups.Single();

			Assert.IsTrue(Entries.Parts.All(Part => !Part.ShowsPreviewAsName));
			CollectionAssert.AreEqual(new[] { "E", "E" }, Entries.Parts.Select(Part => Part.Title).ToArray());
			CollectionAssert.AreEqual(new[] { 1, 2 }, Entries.Parts.Select(Part => Part.Number).ToArray());
		}

		/// <summary>Keeps a row longer than the wrapping limit as one row of few pieces, without a hanging indent, with the
		/// search marks still split out.</summary>
		[TestMethod]
		public void Test_24_LineLayout_HugeRowNotWrapped()
		{
			string Long = "  " + new string('A', XmlLineRows.MaxRowLength + 1);
			List<XmlTextToken> Row = XmlLineLayout.RowTokens(Long, [new XmlTextToken(XmlTokenKind.Text, Long)],
				[XmlLinePart.Text(0, Long.Length)], true, false, [new XmlTextRange(10, 3, XmlMarkKind.Current)], Fold => string.Empty);
			IReadOnlyList<XmlTextToken> Laid = XmlLineLayout.Layout(Row, 40);

			Assert.IsFalse(Laid.Any(Token => Token.Text.Contains('\n')));
			Assert.AreEqual(4, Laid.Count);
			Assert.AreEqual("AAA", Laid.Single(Token => Token.Mark == XmlMarkKind.Current).Text);
			Assert.AreEqual(Long, string.Concat(Laid.Select(Token => Token.Text)));
		}

		/// <summary>Makes elements nested a number of levels deep, each with two attributes so none are merged.</summary>
		private static string Nested(int Depth)
		{
			return string.Concat(Enumerable.Repeat("<a x='1' y='2'>", Depth)) + string.Concat(Enumerable.Repeat("</a>", Depth));
		}

		/// <summary>Builds a model in English, in the time zone one hour ahead of UTC.</summary>
		private static XmlDocumentModel Build(string Xml, XmlViewContext? Context = null)
		{
			return XmlModelBuilder.Build(Xml, Context, English(), CultureInfo.GetCultureInfo("en-GB"), PlusOne());
		}

		/// <summary>Gets a time zone one hour ahead of UTC, without summer time.</summary>
		private static TimeZoneInfo PlusOne()
		{
			return TimeZoneInfo.CreateCustomTimeZone("Test+1", TimeSpan.FromHours(1), "Test+1", "Test+1");
		}

		/// <summary>Gets the English words.</summary>
		private static XmlViewWording English()
		{
			return new XmlViewWording()
			{
				Yes = "Yes",
				No = "No",
				BinaryData = "Binary data, {0}",
				Picture = "Image, {0}",
				LongText = "Text, {0} characters",
				ItemOf = "{0} {1} of {2}",
				RoleCaption = "The {0}",
				WhenRoleSigns = "When {0} signs",
				Negative = "Negative",
				Year = "year",
				Years = "years",
				Month = "month",
				Months = "months",
				Day = "day",
				Days = "days",
				Hour = "hour",
				Hours = "hours",
				Minute = "minute",
				Minutes = "minutes",
				Second = "second",
				Seconds = "seconds"
			};
		}
	}
}
