using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Reads XML into its details for people, one level at a time, built from the XML alone:
	/// <list type="bullet">
	/// <item>An element without elements in it is a value: its text, or a lone <c>value</c> attribute, with its other
	/// attributes as lines under it. Without text and with several attributes, it is a part whose attributes are its
	/// values.</item>
	/// <item>An element with elements in it is a part, a row that opens it as the next level. A part with one element in it
	/// and nothing else is merged with that element, and becomes a value when it ends in one.</item>
	/// <item>A part with a few values and one bigger part opens straight into that bigger part, with its own values
	/// first.</item>
	/// <item>Parts of the same name side by side are a numbered list under one heading.</item>
	/// </list>
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. DTDs are refused and nothing outside the XML is ever read, so
	/// XML with a DTD counts as not well-formed and shows as text. So does XML that nests deeper than
	/// <see cref="maxDepth"/>, because its details are read level by level in calls within calls.
	/// </remarks>
	public static partial class XmlModelBuilder
	{
		/// <summary>
		/// The namespace of the attributes that say how XML is checked against its schema, such as <c>xsi:type</c>.
		/// </summary>
		private const string xsiNamespace = "http://www.w3.org/2001/XMLSchema-instance";

		/// <summary>
		/// The namespace of the <c>xml:</c> attributes.
		/// </summary>
		private const string xmlNamespace = "http://www.w3.org/XML/1998/namespace";

		/// <summary>
		/// The most values a preview shows.
		/// </summary>
		private const int previewValues = 6;

		/// <summary>
		/// The length from which a preview takes no more values.
		/// </summary>
		private const int previewLength = 120;

		/// <summary>
		/// The most values a part may have besides its one bigger part to open straight into it.
		/// </summary>
		private const int fewValues = 3;

		/// <summary>
		/// The deepest elements may nest, so reading the details of crafted XML can't run out of stack and end the app.
		/// </summary>
		private const int maxDepth = 128;

		/// <summary>
		/// Reads XML into its details and its lines.
		/// </summary>
		/// <param name="Xml">The XML.</param>
		/// <param name="Context">What the XML of a contract refers to, or null for other XML.</param>
		/// <param name="Wording">The words to use.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <param name="Zone">The phone's time zone.</param>
		/// <returns>The XML made ready to show. XML that isn't well-formed has its text and lines, without details.</returns>
		public static XmlDocumentModel Build(string? Xml, XmlViewContext? Context, XmlViewWording Wording, CultureInfo Culture,
			TimeZoneInfo Zone)
		{
			string Source = NormalizeLineBreaks((Xml ?? string.Empty).TrimStart('\uFEFF'));
			XmlDocument? Document = TryLoad(Source);

			if (Document?.DocumentElement is null)
				return TextOnly(Source);

			string Text = Source;

			if (!IsIndented(Source) && Indent(Document, Source) is string Indented && TryLoad(Indented) is XmlDocument Reloaded &&
				Reloaded.DocumentElement is not null)
			{
				Text = Indented;
				Document = Reloaded;
			}

			string[] Lines = SplitLines(Text);
			string[] ShownLines = [.. Lines.Select(Line => Line.Replace("\t", "  ", StringComparison.Ordinal))];
			LevelReader Builder = new(Context, Wording, Culture, Zone, ElementLines(Document, Text));

			return new XmlDocumentModel(Text, Lines, ShownLines, XmlSyntax.Colour(ShownLines),
				Builder.Root(Document.DocumentElement!));
		}

		/// <summary>
		/// Makes the model of text that isn't well-formed XML: its lines, without colours or details.
		/// </summary>
		/// <param name="Source">The text.</param>
		/// <returns>The model.</returns>
		public static XmlDocumentModel TextOnly(string? Source)
		{
			Source = NormalizeLineBreaks((Source ?? string.Empty).TrimStart('\uFEFF'));
			string[] Lines = Source.Length == 0 ? [] : SplitLines(Source);
			string[] ShownLines = [.. Lines.Select(Line => Line.Replace("\t", "  ", StringComparison.Ordinal))];

			return new XmlDocumentModel(Source, Lines, ShownLines, XmlSyntax.Plain(ShownLines), null);
		}

		/// <summary>
		/// Reads XML into a document, refusing DTDs and never reading anything outside the XML.
		/// </summary>
		/// <param name="Text">The XML.</param>
		/// <returns>The document, or null when the XML isn't well-formed, has a DTD or nests deeper than
		/// <see cref="maxDepth"/>.</returns>
		public static XmlDocument? TryLoad(string Text)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return null;

			try
			{
				XmlDocument Document = new()
				{
					XmlResolver = null,
					PreserveWhitespace = false
				};

				using StringReader Input = new(Text);
				using XmlReader Reader = XmlReader.Create(Input, SafeSettings());
				Document.Load(Reader);

				return NestsTooDeep(Document) ? null : Document;
			}
			catch (XmlException)
			{
				return null;
			}
		}

		/// <summary>
		/// Checks if the elements of a document nest deeper than <see cref="maxDepth"/>, going through them without calls
		/// within calls.
		/// </summary>
		/// <param name="Document">The document.</param>
		/// <returns>If they nest too deep.</returns>
		private static bool NestsTooDeep(XmlDocument Document)
		{
			Stack<(XmlElement Element, int Depth)> Pending = new();

			if (Document.DocumentElement is XmlElement Root)
				Pending.Push((Root, 1));

			while (Pending.Count > 0)
			{
				(XmlElement Element, int Depth) = Pending.Pop();

				if (Depth > maxDepth)
					return true;

				foreach (XmlNode Child in Element.ChildNodes)
				{
					if (Child is XmlElement ChildElement)
						Pending.Push((ChildElement, Depth + 1));
				}
			}

			return false;
		}

		/// <summary>
		/// Gets the settings that read XML safely: DTDs are refused and nothing outside the XML is read.
		/// </summary>
		/// <returns>The settings.</returns>
		private static XmlReaderSettings SafeSettings()
		{
			return new XmlReaderSettings()
			{
				DtdProcessing = DtdProcessing.Prohibit,
				XmlResolver = null,
				IgnoreComments = false,
				IgnoreProcessingInstructions = false
			};
		}

		/// <summary>
		/// Finds the line each element of a document starts on, in document order.
		/// </summary>
		/// <param name="Document">The document, read from <paramref name="Text"/>.</param>
		/// <param name="Text">The XML.</param>
		/// <returns>The line of each element, counted from 1.</returns>
		private static Dictionary<XmlElement, int> ElementLines(XmlDocument Document, string Text)
		{
			List<int> Starts = [];

			using (StringReader Input = new(Text))
			using (XmlReader Reader = XmlReader.Create(Input, SafeSettings()))
			{
				IXmlLineInfo? Info = Reader as IXmlLineInfo;

				while (Reader.Read())
				{
					if (Reader.NodeType == XmlNodeType.Element)
						Starts.Add(Info?.LineNumber ?? 0);
				}
			}

			Dictionary<XmlElement, int> Lines = [];
			int Index = 0;

			void Visit(XmlElement Element)
			{
				Lines[Element] = Index < Starts.Count ? Starts[Index] : 0;
				Index++;

				foreach (XmlNode Child in Element.ChildNodes)
				{
					if (Child is XmlElement ChildElement)
						Visit(ChildElement);
				}
			}

			if (Document.DocumentElement is not null)
				Visit(Document.DocumentElement);

			return Lines;
		}

		/// <summary>
		/// Checks if XML is already indented: a line starts with spaces or tabs before an element.
		/// </summary>
		/// <param name="Text">The XML.</param>
		/// <returns>If it is indented.</returns>
		private static bool IsIndented(string Text)
		{
			return IndentedLine().IsMatch(Text);
		}

		/// <summary>
		/// Indents XML by two spaces. A declaration at the start is kept as it was written.
		/// </summary>
		/// <param name="Document">The document.</param>
		/// <param name="Source">The XML the document was read from.</param>
		/// <returns>The indented XML, or null when it can't be written.</returns>
		private static string? Indent(XmlDocument Document, string Source)
		{
			try
			{
				StringBuilder Output = new();
				XmlWriterSettings Settings = new()
				{
					Indent = true,
					IndentChars = "  ",
					NewLineChars = "\n",
					NewLineHandling = NewLineHandling.Replace,
					OmitXmlDeclaration = true
				};

				using (XmlWriter Writer = XmlWriter.Create(Output, Settings))
				{
					foreach (XmlNode Node in Document.ChildNodes)
					{
						if (Node is not XmlDeclaration)
							Node.WriteTo(Writer);
					}
				}

				if (Document.FirstChild is XmlDeclaration && Source.StartsWith("<?xml", StringComparison.Ordinal))
				{
					int End = Source.IndexOf("?>", StringComparison.Ordinal);
					if (End > 0)
						Output.Insert(0, Source[..(End + 2)] + "\n");
				}

				return Output.ToString();
			}
			catch (Exception Ex) when (Ex is XmlException or InvalidOperationException or ArgumentException)
			{
				return null;
			}
		}

		/// <summary>
		/// Turns every line break into a single <c>\n</c>.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The text with <c>\n</c> line breaks.</returns>
		private static string NormalizeLineBreaks(string Text)
		{
			return Text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
		}

		/// <summary>
		/// Splits a text into its lines, without an empty line after a line break at the end.
		/// </summary>
		/// <param name="Text">The text, with <c>\n</c> line breaks.</param>
		/// <returns>The lines.</returns>
		private static string[] SplitLines(string Text)
		{
			string[] Lines = Text.Split('\n');
			return Lines.Length > 1 && Lines[^1].Length == 0 ? Lines[..^1] : Lines;
		}

		/// <summary>
		/// A line that starts with spaces or tabs before an element.
		/// </summary>
		[GeneratedRegex(@"\n[ \t]+<", RegexOptions.CultureInvariant)]
		private static partial Regex IndentedLine();

		/// <summary>
		/// What an element in a level is: a value, or a part that opens as the next level.
		/// </summary>
		/// <param name="Outer">The element in the level.</param>
		/// <param name="End">The element shown when the part opens: the element itself, or the last of the elements merged
		/// with it.</param>
		/// <param name="Path">The elements merged, from <paramref name="Outer"/> to <paramref name="End"/>.</param>
		/// <param name="Value">The value, or null for a part.</param>
		private sealed record Entry(XmlElement Outer, XmlElement End, IReadOnlyList<XmlElement> Path, XmlValue? Value);

		/// <summary>
		/// What an element holds: its values, and the elements in it that are parts, in the order of the XML.
		/// </summary>
		/// <param name="Values">The values: the element's own text, its attributes and the elements that are values.</param>
		/// <param name="Parts">The elements that are parts.</param>
		private sealed record Content(List<XmlValue> Values, List<Entry> Parts);

		/// <summary>
		/// Reads the elements of one document into levels.
		/// </summary>
		/// <param name="Context">What the XML of a contract refers to, or null.</param>
		/// <param name="Wording">The words to use.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <param name="Zone">The phone's time zone.</param>
		/// <param name="Lines">The line each element starts on.</param>
		private sealed class LevelReader(XmlViewContext? Context, XmlViewWording Wording, CultureInfo Culture, TimeZoneInfo Zone,
			Dictionary<XmlElement, int> Lines)
		{
			/// <summary>
			/// Reads the root element into the first level, with its namespace as the caption.
			/// </summary>
			/// <param name="Element">The root element.</param>
			/// <returns>The level.</returns>
			public XmlLevel Root(XmlElement Element)
			{
				string Label = XmlLabels.FromName(Element.LocalName);
				XmlLevel Level = new(Label, XmlLabels.NamespaceText(Element.NamespaceURI), Label, string.Empty,
					this.LineOf(Element), null);

				this.Fill(Level, this.Read(Element), Element);
				return Level;
			}

			/// <summary>
			/// Gets the line an element starts on.
			/// </summary>
			/// <param name="Element">The element.</param>
			/// <returns>The line, counted from 1, or 0 when it isn't known.</returns>
			private int LineOf(XmlElement Element)
			{
				return Lines.TryGetValue(Element, out int Line) ? Line : 0;
			}

			/// <summary>
			/// Fills a level with what an element holds: its values, its parts, and lists of its parts of the same name.
			/// </summary>
			/// <param name="Level">The level.</param>
			/// <param name="Held">What the element holds.</param>
			/// <param name="Shown">The element the level shows.</param>
			private void Fill(XmlLevel Level, Content Held, XmlElement Shown)
			{
				foreach (XmlValue Value in Held.Values)
					Level.Add(Value);

				Dictionary<string, List<Entry>> ByName = new(StringComparer.Ordinal);
				List<string> Order = [];

				foreach (Entry Part in Held.Parts)
				{
					string Name = Part.Outer.NamespaceURI + " " + Part.Outer.LocalName;

					if (!ByName.TryGetValue(Name, out List<Entry>? Same))
					{
						Same = [];
						ByName[Name] = Same;
						Order.Add(Name);
					}

					Same.Add(Part);
				}

				foreach (Entry Part in Held.Parts)
				{
					if (ByName[Part.Outer.NamespaceURI + " " + Part.Outer.LocalName].Count == 1)
						Level.Add(this.PartRow(Part, Level, Shown));
				}

				foreach (string Name in Order)
				{
					List<Entry> Same = ByName[Name];
					if (Same.Count < 2)
						continue;

					string Label = XmlLabels.FromName(Same[0].Outer.LocalName);
					List<XmlPart> Items = [];

					for (int i = 0; i < Same.Count; i++)
						Items.Add(this.ItemRow(Same[i], Label, i + 1, Same.Count, Level));

					Level.Add(new XmlGroup(Label, Items));
				}
			}

			/// <summary>
			/// Makes the row of a part that isn't in a list, and the level it opens.
			/// </summary>
			/// <param name="Part">The part.</param>
			/// <param name="Parent">The level the row is in.</param>
			/// <param name="ParentElement">The element the parent level shows.</param>
			/// <returns>The row.</returns>
			private XmlPart PartRow(Entry Part, XmlLevel Parent, XmlElement ParentElement)
			{
				string Label = XmlLabels.FromName(Part.Outer.LocalName);
				Content Held = this.Read(Part.End);
				Entry? Main = this.MainPart(Held);
				XmlElement Shown = Main?.End ?? Part.End;
				string Caption = Shown.NamespaceURI == ParentElement.NamespaceURI
					? string.Empty
					: XmlLabels.NamespaceText(Shown.NamespaceURI);

				XmlLevel Target;

				if (Main is null)
				{
					Target = new XmlLevel(Label, Caption, Label, Label, this.LineOf(Shown), Parent);
					this.Fill(Target, Held, Shown);
				}
				else
				{
					string MainLabel = XmlLabels.FromName(Main.End.LocalName);
					Target = new XmlLevel(MainLabel, Caption, Label, Label + XmlLabels.PathSeparator + MainLabel,
						this.LineOf(Shown), Parent);
					this.FillMain(Target, Held, Main);
				}

				string Preview = Part.Path.Count >= 3
					? string.Join(XmlLabels.PathSeparator, Part.Path.Skip(1).Select(Element => XmlLabels.FromName(Element.LocalName)))
					: this.Preview(Part.End);

				return new XmlPart()
				{
					Name = Label,
					Preview = Preview,
					Target = Target,
					Line = this.LineOf(Part.Outer)
				};
			}

			/// <summary>
			/// Makes the row of an item of a list, and the level it opens. The row is named after the main part in the item,
			/// or shows its preview as its name when there is none. An item with nothing to preview is named after the list.
			/// </summary>
			/// <param name="Part">The item.</param>
			/// <param name="Label">The list's label, such as "Entry".</param>
			/// <param name="Number">The item's number, from 1.</param>
			/// <param name="Count">How many items the list has.</param>
			/// <param name="Parent">The level the list is in.</param>
			/// <returns>The row.</returns>
			private XmlPart ItemRow(Entry Part, string Label, int Number, int Count, XmlLevel Parent)
			{
				Content Held = this.Read(Part.End);
				Entry? Main = this.MainPart(Held);
				string Preview = this.Preview(Part.End);
				string Crumb = Label + " " + Number.ToString(Culture);
				string Caption = string.Format(Culture, Wording.ItemOf, Label, Number.ToString(Culture), Count.ToString(Culture));
				XmlLevel Target;
				string Name;

				if (Main is null)
				{
					Name = Label;
					Target = new XmlLevel(Label, Caption, Crumb, Crumb, this.LineOf(Part.End), Parent);
					this.Fill(Target, Held, Part.End);
				}
				else
				{
					Name = XmlLabels.FromName(Main.End.LocalName);
					Target = new XmlLevel(Name, Caption, Crumb, Crumb + XmlLabels.PathSeparator + Name, this.LineOf(Main.End),
						Parent);
					this.FillMain(Target, Held, Main);
				}

				return new XmlPart()
				{
					Name = Name,
					Preview = Preview,
					Number = Number,
					ShowsPreviewAsName = Main is null && Preview.Length > 0,
					Target = Target,
					Line = this.LineOf(Part.Outer)
				};
			}

			/// <summary>
			/// Fills a level that opens straight into the main part of what it holds: its own values first, then what the
			/// main part holds.
			/// </summary>
			/// <param name="Level">The level.</param>
			/// <param name="Held">What the part holds.</param>
			/// <param name="Main">The main part in it.</param>
			private void FillMain(XmlLevel Level, Content Held, Entry Main)
			{
				this.Fill(Level, this.Read(Main.End), Main.End);
				Level.InsertFirst(Held.Values);
			}

			/// <summary>
			/// Finds the part a part opens straight into: its one part, when it also has a few values and that part has
			/// parts of its own.
			/// </summary>
			/// <param name="Held">What the part holds.</param>
			/// <returns>The main part, or null when the part opens as it is.</returns>
			private Entry? MainPart(Content Held)
			{
				if (Held.Parts.Count != 1 || Held.Values.Count == 0 || Held.Values.Count > fewValues)
					return null;

				Entry Main = Held.Parts[0];
				return this.HasParts(Main.End) ? Main : null;
			}

			/// <summary>
			/// Checks if an element has an element in it that is a part.
			/// </summary>
			/// <param name="Element">The element.</param>
			/// <returns>If it has a part.</returns>
			private bool HasParts(XmlElement Element)
			{
				foreach (XmlElement Child in ChildElements(Element))
				{
					if (this.Classify(Child).Value is null)
						return true;
				}

				return false;
			}

			/// <summary>
			/// Reads what an element holds: its own text, its attributes, and each element in it as a value or a part.
			/// </summary>
			/// <param name="Element">The element.</param>
			/// <returns>What it holds.</returns>
			private Content Read(XmlElement Element)
			{
				List<XmlValue> Values = [];
				List<Entry> Parts = [];
				int Line = this.LineOf(Element);
				string Text = OwnText(Element);

				if (Text.Length > 0)
					Values.Add(this.Value(XmlLabels.FromName(Element.LocalName), Text, [], Line, Element, null));

				foreach (XmlAttribute Attribute in VisibleAttributes(Element))
					Values.Add(this.Value(XmlLabels.FromName(Attribute.LocalName), Collapse(Attribute.Value), [], Line, Element,
						Attribute.LocalName));

				foreach (XmlElement Child in ChildElements(Element))
				{
					Entry Classified = this.Classify(Child);

					if (Classified.Value is not null)
						Values.Add(Classified.Value);
					else
						Parts.Add(Classified);
				}

				return new Content(Values, Parts);
			}

			/// <summary>
			/// Decides if an element in a level is a value or a part. A part with one element in it and nothing else is
			/// merged with that element first; when the merged elements end in a value, the value takes the outer label.
			/// </summary>
			/// <param name="Element">The element.</param>
			/// <returns>The value or the part.</returns>
			private Entry Classify(XmlElement Element)
			{
				List<XmlElement> Path = [Element];
				XmlElement End = Element;

				while (OnlyChild(End) is XmlElement Child)
				{
					End = Child;
					Path.Add(Child);
				}

				string Label = XmlLabels.FromName(Element.LocalName);
				int Line = this.LineOf(Element);

				if (ChildElements(End).Any())
					return new Entry(Element, End, Path, null);

				if (Context is not null && this.Reference(End, Label, Line) is XmlValue Resolved)
					return new Entry(Element, End, Path, Resolved);

				string Text = OwnText(End);
				List<XmlAttribute> Attributes = VisibleAttributes(End);

				if (Text.Length > 0)
				{
					List<string> Captions = [.. Attributes.Select(Attribute =>
						XmlLabels.FromName(Attribute.LocalName) + ": " + Collapse(Attribute.Value))];

					return new Entry(Element, End, Path, this.Value(Label, Text, Captions, Line, End, null));
				}

				return Attributes.Count switch
				{
					0 => new Entry(Element, End, Path, this.Value(Label,
						Path.Count > 1 ? XmlLabels.FromName(End.LocalName) : string.Empty, [], Line, End, null)),
					1 => new Entry(Element, End, Path, this.Value(Label, Collapse(Attributes[0].Value), [], Line, End,
						Attributes[0].LocalName)),
					_ => new Entry(Element, End, Path, null)
				};
			}

			/// <summary>
			/// Gets the element a part is merged with: its only element, when it has no attributes and no text.
			/// </summary>
			/// <param name="Element">The part.</param>
			/// <returns>The element in it, or null when it isn't merged.</returns>
			private static XmlElement? OnlyChild(XmlElement Element)
			{
				XmlElement? Only = null;

				foreach (XmlElement Child in ChildElements(Element))
				{
					if (Only is not null)
						return null;

					Only = Child;
				}

				if (Only is null || VisibleAttributes(Element).Count > 0 || OwnText(Element).Length > 0)
					return null;

				return Only;
			}

			/// <summary>
			/// Resolves a reference to a contract's parameter or role: the parameter's value, marked as taken from the
			/// contract, or the people who signed in the role, with the role under them.
			/// </summary>
			/// <param name="Element">The element, which may be a reference.</param>
			/// <param name="Label">The label of the value.</param>
			/// <param name="Line">The line of the value.</param>
			/// <returns>The value, or null when the element isn't a reference.</returns>
			private XmlValue? Reference(XmlElement Element, string Label, int Line)
			{
				if (Context is null)
					return null;

				if (Element.LocalName == "ParameterReference" && Element.GetAttribute("parameter") is string Parameter &&
					Parameter.Length > 0)
				{
					string? Shown = Context.ParameterValue(Parameter);
					if (Shown is null)
						return this.Value(Label, Parameter, [], Line, Element, null);

					return new XmlValue()
					{
						Label = Label,
						Text = Shown,
						CopyText = Shown,
						Kind = XmlValueKind.Parameter,
						Line = Line
					};
				}

				if (Element.LocalName == "RoleReference" && Element.GetAttribute("role") is string Role && Role.Length > 0)
				{
					string RoleLabel = XmlLabels.FromName(Role);
					IReadOnlyList<XmlViewSigner> Signers = Context.Signers(Role);

					if (Signers.Count == 0)
					{
						string Waiting = string.Format(Culture, Wording.WhenRoleSigns, RoleLabel);
						return new XmlValue()
						{
							Label = Label,
							Text = Waiting,
							CopyText = Waiting,
							Kind = XmlValueKind.RoleWaiting,
							Line = Line
						};
					}

					string Names = string.Join(", ", Signers.Select(Signer => Signer.Name));
					return new XmlValue()
					{
						Label = Label,
						Text = Names,
						CopyText = Names,
						Kind = XmlValueKind.Role,
						Captions = [string.Format(Culture, Wording.RoleCaption, RoleLabel)],
						LegalId = Signers[0].LegalId,
						Line = Line
					};
				}

				return null;
			}

			/// <summary>
			/// Makes a value, written for people.
			/// </summary>
			/// <param name="Label">The label.</param>
			/// <param name="Raw">The value as the XML writes it, with its white space collapsed.</param>
			/// <param name="Captions">The lines under the value.</param>
			/// <param name="Line">The line the value is on.</param>
			/// <param name="Element">The element the value is in.</param>
			/// <param name="Attribute">The name of the attribute the value is, or null for the element's text.</param>
			/// <returns>The value.</returns>
			private XmlValue Value(string Label, string Raw, IReadOnlyList<string> Captions, int Line, XmlElement Element,
				string? Attribute)
			{
				(string Text, XmlValueKind Kind, string? Url) = XmlValueFormat.Format(Raw, Wording, Culture, Zone);
				bool IsPicture = Kind == XmlValueKind.Picture;

				return new XmlValue()
				{
					Label = Label,
					Text = Text,
					CopyText = Kind == XmlValueKind.Text ? Text : Raw,
					Kind = Kind,
					Captions = Captions,
					Url = Url,
					Line = Line,
					PictureFormat = IsPicture ? XmlValueFormat.PictureFormat(Raw) : LogoFormat.Unknown,
					PictureKey = IsPicture ? KeyOf(Element, Attribute) : null
				};
			}

			/// <summary>
			/// Gets where a value is in the XML: the names of the elements from the root to its element, joined with
			/// <c>/</c>, and <c>@</c> and the attribute's name for an attribute.
			/// </summary>
			/// <param name="Element">The value's element.</param>
			/// <param name="Attribute">The attribute's name, or null for the element's text.</param>
			/// <returns>The path.</returns>
			private static string KeyOf(XmlElement Element, string? Attribute)
			{
				List<string> Names = [];

				for (XmlNode? Node = Element; Node is XmlElement Current; Node = Current.ParentNode)
					Names.Add(Current.LocalName);

				Names.Reverse();
				string Path = string.Join("/", Names);

				return Attribute is null ? Path : Path + "@" + Attribute;
			}

			/// <summary>
			/// Makes the preview of a part: its first values, in the order of the XML and written for people, without values
			/// that look like addresses, such as <c>urn:</c> or <c>http:</c> ones, and without binary data.
			/// </summary>
			/// <param name="Element">The part.</param>
			/// <returns>The preview, or an empty string.</returns>
			private string Preview(XmlElement Element)
			{
				List<string> Values = [];
				int Length = 0;

				bool Add(string Raw)
				{
					if (Raw.Length == 0 || XmlValueFormat.IsUriLike(Raw) || XmlValueFormat.IsBinary(Raw, out _, out _))
						return true;

					string Shown = XmlValueFormat.FormatText(Raw, Wording, Culture, Zone);
					Values.Add(Shown);
					Length += Shown.Length + 2;

					return Values.Count < previewValues && Length < previewLength;
				}

				bool Visit(XmlElement Current)
				{
					if (Context is not null && this.Reference(Current, string.Empty, 0) is XmlValue Resolved)
						return Add(Resolved.Text);

					foreach (XmlAttribute Attribute in VisibleAttributes(Current))
					{
						if (!Add(Collapse(Attribute.Value)))
							return false;
					}

					if (!Add(OwnText(Current)))
						return false;

					foreach (XmlElement Child in ChildElements(Current))
					{
						if (!Visit(Child))
							return false;
					}

					return true;
				}

				Visit(Element);
				return string.Join(", ", Values);
			}

			/// <summary>
			/// Gets the elements in an element.
			/// </summary>
			/// <param name="Element">The element.</param>
			/// <returns>The elements, in the order of the XML.</returns>
			private static IEnumerable<XmlElement> ChildElements(XmlElement Element)
			{
				foreach (XmlNode Child in Element.ChildNodes)
				{
					if (Child is XmlElement ChildElement)
						yield return ChildElement;
				}
			}

			/// <summary>
			/// Gets an element's own text, from its text and CDATA, with the white space collapsed. Comments and processing
			/// instructions are left out.
			/// </summary>
			/// <param name="Element">The element.</param>
			/// <returns>The text, or an empty string.</returns>
			private static string OwnText(XmlElement Element)
			{
				StringBuilder Text = new();

				foreach (XmlNode Child in Element.ChildNodes)
				{
					if (Child is XmlText or XmlCDataSection)
						Text.Append(Child.Value);
				}

				return Collapse(Text.ToString());
			}

			/// <summary>
			/// Gets the attributes of an element that are shown: all but namespace declarations, the <c>xsi:</c> attributes
			/// about schemas, and <c>xml:space</c>, which only says how the text is spaced.
			/// </summary>
			/// <param name="Element">The element.</param>
			/// <returns>The attributes, in the order of the XML.</returns>
			private static List<XmlAttribute> VisibleAttributes(XmlElement Element)
			{
				List<XmlAttribute> Result = [];

				foreach (XmlAttribute Attribute in Element.Attributes)
				{
					if (Attribute.Name == "xmlns" || Attribute.Prefix == "xmlns" || Attribute.NamespaceURI == xsiNamespace ||
						(Attribute.NamespaceURI == xmlNamespace && Attribute.LocalName == "space"))
					{
						continue;
					}

					Result.Add(Attribute);
				}

				return Result;
			}

			/// <summary>
			/// Collapses the white space of a text.
			/// </summary>
			/// <param name="Text">The text.</param>
			/// <returns>The collapsed text.</returns>
			private static string Collapse(string Text)
			{
				return XmlValueFormat.Collapse(Text);
			}
		}
	}
}
