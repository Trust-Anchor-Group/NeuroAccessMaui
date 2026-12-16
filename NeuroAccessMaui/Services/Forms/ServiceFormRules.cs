using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;

namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// Decides if a review service's web answer is a form the app can show in place of the browser, and what the answer to
	/// a form sent back means.
	/// </summary>
	/// <remarks>
	/// <para>
	/// An answer is a form when its status is 2xx; its media type is <see cref="ServiceFormLimits.MediaType"/>, whatever
	/// its charset; its body is at most <see cref="ServiceFormLimits.MaxBodyBytes"/> of UTF-8 (a byte order mark is
	/// skipped); the body passes a structure check before it is read as a form: no document type, no character XML 1.0
	/// forbids, at most <see cref="ServiceFormLimits.MaxDepth"/> deep, <see cref="ServiceFormLimits.MaxElements"/>
	/// elements, <see cref="ServiceFormLimits.MaxFields"/> fields, <see cref="ServiceFormLimits.MaxOptionsPerField"/>
	/// options and <see cref="ServiceFormLimits.MaxValuesPerField"/> values in a field,
	/// <see cref="ServiceFormLimits.MaxOptions"/> options in all, elements whose whole text is at most
	/// <see cref="ServiceFormLimits.MaxTextLength"/> characters (<see cref="ServiceFormLimits.MaxImageUriLength"/> for an
	/// image) and attributes of at most <see cref="ServiceFormLimits.MaxAttributeLength"/>; and its root is an <c>x</c>
	/// element of <c>jabber:x:data</c> with the type <c>form</c>, whose fields have distinct names.
	/// </para>
	/// <para>
	/// Even then a form is left to the browser when it carries records, which the form page doesn't show; when it has a
	/// post-back field, which only works over the chat network; when it has media other than at most
	/// <see cref="ServiceFormLimits.MaxImages"/> PNG, JPEG, GIF or WebP images carried in the form as <c>data:</c>
	/// addresses, since media elsewhere is never fetched; when a field checks its values in more than one <c>validate</c>
	/// element, or with list ranges inside each other; or when it has a pattern the app can't run safely: longer than
	/// <see cref="ServiceFormLimits.MaxPatternLength"/>, one that doesn't compile, one that takes longer than
	/// <see cref="ServiceFormLimits.PatternTimeout"/> on a test string or on one of the first
	/// <see cref="ServiceFormLimits.MaxPatternSamples"/> values of its field (cut to
	/// <see cref="ServiceFormLimits.MaxPatternSampleLength"/> characters), more than
	/// <see cref="ServiceFormLimits.MaxPatterns"/> of them, or tests that don't end within
	/// <see cref="ServiceFormLimits.PatternBudget"/> together. The tests catch the usual patterns that backtrack without
	/// end; they can't prove a pattern safe. A check the caller stops gives <see cref="ServiceFormCheck.Cancelled"/>, so a
	/// form is never shown unchecked.
	/// </para>
	/// <para>
	/// Fields are read as the XMPP library reads them: the direct children of the root, and of each field, by their local
	/// names, whatever their namespace. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class ServiceFormRules
	{
		private static readonly UTF8Encoding strictUtf8 = new(false, true);

		/// <summary>
		/// The shortest time one test of a pattern is given. When less of the budget is left, the pattern counts as unsafe.
		/// </summary>
		private static readonly TimeSpan minimumProbeTimeout = TimeSpan.FromMilliseconds(1);

		/// <summary>
		/// Strings each pattern is tested on: the empty string, and strings that make patterns with nested repetition try
		/// without end.
		/// </summary>
		private static readonly string[] patternProbes =
		[
			string.Empty,
			new string('a', 64) + "!",
			new string('1', 64) + "x",
			string.Concat(Enumerable.Repeat("a ", 32)) + "!",
			string.Concat(Enumerable.Repeat("a.", 32)) + "@"
		];

		/// <summary>
		/// The field types the XMPP library knows. It shows a field of any other type that carries media as an image only.
		/// </summary>
		private static readonly HashSet<string> fieldTypes = new(StringComparer.Ordinal)
		{
			"boolean", "fixed", "hidden", "jid-multi", "jid-single", "list-multi", "list-single", "text-multi", "text-private",
			"text-single"
		};

		/// <summary>
		/// Elements that hold other elements, whose text as a whole the XMPP library never reads. Their own text has no limit
		/// of its own; the elements inside them have.
		/// </summary>
		private static readonly HashSet<string> containers = new(StringComparer.Ordinal)
		{
			"x", "field", "option", "validate", "media", "page", "section", "reported", "item"
		};

		/// <summary>
		/// Gets the address to ask for a form: an <c>https</c> address with a host and no user name or password. Any other
		/// address is opened in the browser as it is.
		/// </summary>
		/// <param name="Url">The address a review service pushed.</param>
		/// <param name="Address">The address to ask, when there is one.</param>
		/// <returns>If the address may be asked for a form.</returns>
		public static bool MayAskForForm(string? Url, [NotNullWhen(true)] out Uri? Address)
		{
			Address = null;

			if (string.IsNullOrWhiteSpace(Url) ||
				!Uri.TryCreate(Url.Trim(), UriKind.Absolute, out Uri? Parsed) ||
				Parsed.Scheme != Uri.UriSchemeHttps ||
				string.IsNullOrEmpty(Parsed.Host) ||
				!string.IsNullOrEmpty(Parsed.UserInfo))
			{
				return false;
			}

			Address = Parsed;
			return true;
		}

		/// <summary>
		/// Gets if an HTTP status says the request succeeded.
		/// </summary>
		/// <param name="StatusCode">The status code.</param>
		/// <returns>If it is 2xx.</returns>
		public static bool IsSuccess(int StatusCode)
		{
			return StatusCode >= 200 && StatusCode <= 299;
		}

		/// <summary>
		/// Gets if a media type is that of a form, <see cref="ServiceFormLimits.MediaType"/>. Its parameters, such as the
		/// charset, are not part of it.
		/// </summary>
		/// <param name="MediaType">The media type of the answer, without its parameters, if it has one.</param>
		/// <returns>If it is the media type of a form, in any case.</returns>
		public static bool IsFormMediaType(string? MediaType)
		{
			return string.Equals(MediaType?.Trim(), ServiceFormLimits.MediaType, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Checks if the length a web server gives for an answer is within <see cref="ServiceFormLimits.MaxBodyBytes"/>.
		/// </summary>
		/// <param name="ContentLength">The length, in bytes, or null when the server gives none. The reading is then
		/// stopped if the answer grows past the limit.</param>
		/// <returns>If the answer may be read.</returns>
		public static bool IsAcceptableLength(long? ContentLength)
		{
			return ContentLength is null || (ContentLength >= 0 && ContentLength <= ServiceFormLimits.MaxBodyBytes);
		}

		/// <summary>
		/// Checks the answer to a request for a form: its status, its media type and its body.
		/// </summary>
		/// <param name="StatusCode">The HTTP status code.</param>
		/// <param name="MediaType">The media type, without its parameters, if any.</param>
		/// <param name="Body">The body, or null when it was larger than <see cref="ServiceFormLimits.MaxBodyBytes"/>.</param>
		/// <param name="Document">The form, when the body is one that passed the structure check, even one the app doesn't
		/// show.</param>
		/// <returns><see cref="ServiceFormCheck.Form"/> when the app can show the form, or why not.</returns>
		public static ServiceFormCheck CheckAnswer(int StatusCode, string? MediaType, byte[]? Body, out ServiceFormDocument? Document)
		{
			Document = null;

			if (!IsSuccess(StatusCode))
				return ServiceFormCheck.NotSuccess;

			return CheckContent(MediaType, Body, out Document);
		}

		/// <summary>
		/// Checks the media type and the body of an answer, whatever its status.
		/// </summary>
		/// <param name="MediaType">The media type, without its parameters, if any.</param>
		/// <param name="Body">The body, or null when it was larger than <see cref="ServiceFormLimits.MaxBodyBytes"/>.</param>
		/// <param name="Document">The form, when the body is one that passed the structure check, even one the app doesn't
		/// show.</param>
		/// <returns><see cref="ServiceFormCheck.Form"/> when the body is a form the app can show, or why not.</returns>
		public static ServiceFormCheck CheckContent(string? MediaType, byte[]? Body, out ServiceFormDocument? Document)
		{
			Document = null;

			if (!IsFormMediaType(MediaType))
				return ServiceFormCheck.NotXmpp;

			if (Body is null || Body.Length > ServiceFormLimits.MaxBodyBytes)
				return ServiceFormCheck.TooLarge;

			return CheckBody(Body, out Document);
		}

		/// <summary>
		/// Checks a body: that it is UTF-8, passes the structure check, is a form to fill in, and has nothing the app leaves
		/// to the browser.
		/// </summary>
		/// <param name="Body">The body.</param>
		/// <param name="Document">The form, when the body is one that passed the structure check, even one the app doesn't
		/// show, so the texts it marks on fields can be read.</param>
		/// <returns><see cref="ServiceFormCheck.Form"/> when the body is a form the app can show, or why not.</returns>
		public static ServiceFormCheck CheckBody(byte[] Body, out ServiceFormDocument? Document)
		{
			return CheckBody(Body, CancellationToken.None, out Document);
		}

		/// <summary>
		/// Checks a body: that it is UTF-8, passes the structure check, is a form to fill in, and has nothing the app leaves
		/// to the browser. The check stops as soon as it is cancelled, also while it tests patterns.
		/// </summary>
		/// <param name="Body">The body.</param>
		/// <param name="Cancel">Stops the check, when the user leaves or the time for the request runs out.</param>
		/// <param name="Document">The form, when the body is one that passed the structure check, even one the app doesn't
		/// show, so the texts it marks on fields can be read.</param>
		/// <returns><see cref="ServiceFormCheck.Form"/> when the body is a form the app can show, or why not;
		/// <see cref="ServiceFormCheck.Cancelled"/> when the check was stopped.</returns>
		public static ServiceFormCheck CheckBody(byte[] Body, CancellationToken Cancel, out ServiceFormDocument? Document)
		{
			Document = null;

			string? Text = DecodeUtf8(Body);
			if (Text is null)
				return ServiceFormCheck.NotUtf8;

			ServiceFormCheck Structure = CheckStructure(Text, Cancel);
			if (Structure != ServiceFormCheck.Form)
				return Structure;

			XmlElement? Root;
			try
			{
				Root = LoadDocument(Text).DocumentElement;
			}
			catch (XmlException)
			{
				return ServiceFormCheck.Malformed;
			}

			if (!IsFormRoot(Root))
				return ServiceFormCheck.NotForm;

			List<XmlElement> Fields = ChildElements(Root, "field");
			if (HasDuplicateNames(Fields))
				return ServiceFormCheck.NotForm;

			Document = new ServiceFormDocument(Text, HiddenOf(Fields), ErrorsOf(Fields), AnswerVarsOf(Root, Fields));

			// The XMPP library reads the fields of records too, patterns and all, but the form page never shows them.
			if (ChildElements(Root, "reported").Count > 0 || ChildElements(Root, "item").Count > 0)
				return ServiceFormCheck.Records;

			return RefusalOf(Fields, Cancel);
		}

		/// <summary>
		/// Gets if a body is a form to fill in, whether or not the app can show it: its root is an <c>x</c> element of
		/// <c>jabber:x:data</c> with the type <c>form</c>. Only the root element is read, so it is quick also for a body the
		/// structure check refuses.
		/// </summary>
		/// <param name="Body">The body, if any.</param>
		/// <returns>If the body is UTF-8 that starts with the root of a form to fill in.</returns>
		public static bool HasFormRoot(byte[]? Body)
		{
			if (Body is null)
				return false;

			string? Text = DecodeUtf8(Body);
			if (Text is null)
				return false;

			try
			{
				using StringReader Input = new(Text);
				using XmlReader Reader = XmlReader.Create(Input, ReaderSettings());

				return Reader.MoveToContent() == XmlNodeType.Element &&
					Reader.LocalName == "x" &&
					Reader.NamespaceURI == ServiceFormLimits.DataFormsNamespace &&
					Reader.GetAttribute("type") == "form";
			}
			catch (XmlException)
			{
				return false;
			}
		}

		/// <summary>
		/// Gets if a media address is an image carried in the form: a <c>data:</c> address of a PNG, JPEG, GIF or WebP image
		/// in base64, of at most <see cref="ServiceFormLimits.MaxImageUriLength"/> characters, that decodes.
		/// </summary>
		/// <param name="Uri">The media address.</param>
		/// <returns>If the image may be shown.</returns>
		public static bool IsInlineImage(string? Uri)
		{
			if (string.IsNullOrWhiteSpace(Uri))
				return false;

			string Address = Uri.Trim();
			if (Address.Length > ServiceFormLimits.MaxImageUriLength || !Address.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
				return false;

			int Comma = Address.IndexOf(',');
			if (Comma < 0)
				return false;

			// The XMPP library reads the image only when the header is exactly the type followed by ";base64".
			string Header = Address[5..Comma];
			if (!Header.EndsWith(";base64", StringComparison.Ordinal) || !ServiceFormLimits.ImageTypes.Contains(Header[..^7]))
				return false;

			string Data = Address[(Comma + 1)..];
			if (Data.Length == 0)
				return false;

			foreach (char Character in Data)
			{
				if (!IsBase64Character(Character))
					return false;
			}

			byte[] Decoded = new byte[(Data.Length / 4 + 1) * 3];
			return Convert.TryFromBase64String(Data, Decoded, out int Written) && Written > 0;
		}

		/// <summary>
		/// Gets if the app can run a pattern a field's value must match, within <see cref="ServiceFormLimits.PatternBudget"/>.
		/// See <see cref="IsSafePattern(string, IEnumerable{string}, TimeSpan, CancellationToken)"/>.
		/// </summary>
		/// <param name="Pattern">The pattern.</param>
		/// <param name="Samples">Values to test it on as well, such as the first values of its field.</param>
		/// <returns>If the pattern may be run.</returns>
		public static bool IsSafePattern(string Pattern, IEnumerable<string> Samples)
		{
			return IsSafePattern(Pattern, Samples, ServiceFormLimits.PatternBudget, CancellationToken.None);
		}

		/// <summary>
		/// Gets if the app can run a pattern a field's value must match: it is at most
		/// <see cref="ServiceFormLimits.MaxPatternLength"/> long, compiles as the XMPP library compiles it, and takes at most
		/// <see cref="ServiceFormLimits.PatternTimeout"/> on each test string and each sample, and less when less of the
		/// budget is left. The tests stop when the budget runs out or the check is cancelled; the pattern then counts as
		/// unsafe.
		/// </summary>
		/// <param name="Pattern">The pattern.</param>
		/// <param name="Samples">Values to test it on as well, such as the first values of its field.</param>
		/// <param name="Budget">How long all the tests may take together.</param>
		/// <param name="Cancel">Stops the tests.</param>
		/// <returns>If the pattern may be run.</returns>
		public static bool IsSafePattern(string Pattern, IEnumerable<string> Samples, TimeSpan Budget, CancellationToken Cancel)
		{
			return TestPattern(Pattern, Samples, Stopwatch.StartNew(), Budget, Cancel) == ServiceFormCheck.Form;
		}

		/// <summary>
		/// Decides what the answer to a form sent to a review service means.
		/// </summary>
		/// <remarks>
		/// A 2xx answer with another form the app can show gives the next form, while fewer than
		/// <see cref="ServiceFormLimits.MaxSteps"/> forms were shown; a 2xx answer with any other form to fill in, also one
		/// the app doesn't show, means the service took the answers and has more questions; any other 2xx answer, also one
		/// with no body, means the service took the answers. A 4xx answer with a form that marks errors on answers the page
		/// shows keeps the page with those errors. Any other status, including a redirection, means the service refused the
		/// answers; no answer in time or no connection means they were not sent. A 2xx status counts even when its body could
		/// not be read in time, so taken answers are never sent twice.
		/// </remarks>
		/// <param name="Answer">The answer, as checked.</param>
		/// <param name="FormsShown">How many forms were shown for the address, counting the one just sent.</param>
		/// <param name="AnswerVars">The names of the fields the page shows as answers, in the form just sent. See
		/// <see cref="ServiceFormDocument.AnswerVars"/>.</param>
		/// <returns>What the form page does.</returns>
		public static ServiceFormPostOutcome ClassifyPost(ServiceFormAnswer Answer, int FormsShown, IReadOnlySet<string> AnswerVars)
		{
			if (Answer.Check == ServiceFormCheck.Cancelled)
				return ServiceFormPostOutcome.Cancelled;

			if (Answer.StatusCode is not int Status)
				return ServiceFormPostOutcome.Failed;

			if (IsSuccess(Status))
			{
				if (Answer.Check == ServiceFormCheck.Form && Answer.Document is not null && FormsShown < ServiceFormLimits.MaxSteps)
					return ServiceFormPostOutcome.NextForm;

				return Answer.IsForm || Answer.Document is not null
					? ServiceFormPostOutcome.MoreQuestions
					: ServiceFormPostOutcome.Done;
			}

			if (Status >= 400 && Status <= 499 &&
				Answer.Document is not null &&
				ErrorsOnAnswers(Answer.Document.FieldErrors, AnswerVars).Count > 0)
			{
				return ServiceFormPostOutcome.FieldErrors;
			}

			return ServiceFormPostOutcome.Refused;
		}

		/// <summary>
		/// Gets the texts a service marked as errors on the answers the form page shows. Texts on hidden fields, or on names
		/// the page doesn't show, are left out, since they point at nothing the user can fix.
		/// </summary>
		/// <param name="FieldErrors">The texts, by the names of the fields.</param>
		/// <param name="AnswerVars">The names of the fields the page shows as answers.</param>
		/// <returns>The texts on answers the page shows, by the names of the fields.</returns>
		public static IReadOnlyDictionary<string, string> ErrorsOnAnswers(IReadOnlyDictionary<string, string> FieldErrors,
			IReadOnlySet<string> AnswerVars)
		{
			Dictionary<string, string> Shown = new(StringComparer.Ordinal);

			foreach (KeyValuePair<string, string> Error in FieldErrors)
			{
				if (AnswerVars.Contains(Error.Key))
					Shown[Error.Key] = Error.Value;
			}

			return Shown;
		}

		/// <summary>
		/// Reads XML into a document with no document type, nothing loaded from outside, no character XML 1.0 forbids,
		/// comments and processing instructions left out, and white space kept, so values come out as they were sent.
		/// </summary>
		/// <param name="Xml">The XML.</param>
		/// <returns>The document.</returns>
		/// <exception cref="XmlException">The XML is not well-formed, has a document type, or has a character XML 1.0
		/// forbids.</exception>
		public static XmlDocument LoadDocument(string Xml)
		{
			XmlDocument Document = new()
			{
				PreserveWhitespace = true,
				XmlResolver = null
			};

			using StringReader Input = new(Xml);
			using XmlReader Reader = XmlReader.Create(Input, ReaderSettings());
			Document.Load(Reader);

			return Document;
		}

		/// <summary>
		/// Gets the child elements of an element, by local name and whatever their namespace, as the XMPP library reads
		/// them.
		/// </summary>
		/// <param name="Parent">The element.</param>
		/// <param name="LocalName">The local name, or null for every child element.</param>
		/// <returns>The child elements, in order.</returns>
		internal static List<XmlElement> ChildElements(XmlElement Parent, string? LocalName)
		{
			List<XmlElement> Children = new();

			foreach (XmlNode Node in Parent.ChildNodes)
			{
				if (Node is XmlElement Element && (LocalName is null || Element.LocalName == LocalName))
					Children.Add(Element);
			}

			return Children;
		}

		/// <summary>
		/// Gets the values of a field, as the XMPP library reads them: the text of each <c>value</c> child, in order.
		/// </summary>
		/// <param name="Field">The field element.</param>
		/// <returns>The values.</returns>
		internal static List<string> ValuesOf(XmlElement Field)
		{
			return ChildElements(Field, "value").Select(Value => Value.InnerText).ToList();
		}

		/// <summary>
		/// Gets the values of a field a pattern is tested on: the first <see cref="ServiceFormLimits.MaxPatternSamples"/>,
		/// each cut to <see cref="ServiceFormLimits.MaxPatternSampleLength"/> characters.
		/// </summary>
		/// <param name="Field">The field element.</param>
		/// <returns>The samples, in order.</returns>
		internal static List<string> PatternSamplesOf(XmlElement Field)
		{
			return ChildElements(Field, "value")
				.Take(ServiceFormLimits.MaxPatternSamples)
				.Select(Value => Value.InnerText)
				.Select(Text => Text.Length > ServiceFormLimits.MaxPatternSampleLength ? Text[..ServiceFormLimits.MaxPatternSampleLength] : Text)
				.ToList();
		}

		/// <summary>
		/// Decodes a body as strict UTF-8, after any byte order mark.
		/// </summary>
		/// <param name="Body">The body.</param>
		/// <returns>The text, or null when the body is not valid UTF-8.</returns>
		private static string? DecodeUtf8(byte[] Body)
		{
			int Start = Body.Length >= 3 && Body[0] == 0xEF && Body[1] == 0xBB && Body[2] == 0xBF ? 3 : 0;

			try
			{
				return strictUtf8.GetString(Body, Start, Body.Length - Start);
			}
			catch (ArgumentException)
			{
				return null;
			}
		}

		/// <summary>
		/// Reads a body as a stream and checks its structure against the limits, before it is read into a document, so a
		/// deep or large body is refused as soon as it passes a limit.
		/// </summary>
		/// <remarks>
		/// The text of an element counts as a whole, as the XMPP library reads it: all its text and character data, also
		/// when a comment splits it, and the text of the elements inside it. Only elements that hold other elements, such as
		/// fields and options, have no limit of their own.
		/// </remarks>
		/// <param name="Text">The body.</param>
		/// <param name="Cancel">Stops the check.</param>
		/// <returns><see cref="ServiceFormCheck.Form"/> when the body is well-formed XML within the limits, or why not.</returns>
		private static ServiceFormCheck CheckStructure(string Text, CancellationToken Cancel)
		{
			Stack<OpenElement> Open = new();
			int Elements = 0;
			int Fields = 0;
			int Options = 0;

			try
			{
				using StringReader Input = new(Text);
				using XmlReader Reader = XmlReader.Create(Input, ReaderSettings());

				while (Reader.Read())
				{
					switch (Reader.NodeType)
					{
						case XmlNodeType.Element:
							if (Cancel.IsCancellationRequested)
								return ServiceFormCheck.Cancelled;

							Elements++;
							if (Elements > ServiceFormLimits.MaxElements || Reader.Depth > ServiceFormLimits.MaxDepth)
								return ServiceFormCheck.TooComplex;

							string Name = Reader.LocalName;
							if (Name == "field")
								Fields++;
							else if (Name == "option")
								Options++;

							if (Fields > ServiceFormLimits.MaxFields ||
								Options > ServiceFormLimits.MaxOptions ||
								!CountInField(Open.Count > 0 ? Open.Peek() : null, Name) ||
								!AttributesWithinLimit(Reader))
							{
								return ServiceFormCheck.TooComplex;
							}

							if (!Reader.IsEmptyElement)
								Open.Push(new OpenElement(Name));
							break;

						case XmlNodeType.EndElement:
							if (Open.Count > 0)
							{
								OpenElement Closed = Open.Pop();
								if (Open.Count > 0 && !AddText(Open.Peek(), Closed.TextLength))
									return ServiceFormCheck.TooComplex;
							}
							break;

						case XmlNodeType.Text:
						case XmlNodeType.CDATA:
						case XmlNodeType.Whitespace:
						case XmlNodeType.SignificantWhitespace:
							if (Open.Count > 0 && !AddText(Open.Peek(), Reader.Value.Length))
								return ServiceFormCheck.TooComplex;
							break;
					}
				}
			}
			catch (XmlException)
			{
				return ServiceFormCheck.Malformed;
			}

			return Elements == 0 ? ServiceFormCheck.Malformed : ServiceFormCheck.Form;
		}

		/// <summary>
		/// Counts a value or an option in the field it is in, and checks the limits of a field.
		/// </summary>
		/// <param name="Parent">The element the new element is in, if any.</param>
		/// <param name="Name">The local name of the new element.</param>
		/// <returns>If the field holds at most <see cref="ServiceFormLimits.MaxValuesPerField"/> values and
		/// <see cref="ServiceFormLimits.MaxOptionsPerField"/> options.</returns>
		private static bool CountInField(OpenElement? Parent, string Name)
		{
			if (Parent is null || Parent.Name != "field")
				return true;

			if (Name == "value")
				return ++Parent.Values <= ServiceFormLimits.MaxValuesPerField;

			if (Name == "option")
				return ++Parent.Options <= ServiceFormLimits.MaxOptionsPerField;

			return true;
		}

		/// <summary>
		/// Adds text to the whole text of an element, and checks its limit: <see cref="ServiceFormLimits.MaxImageUriLength"/>
		/// for the address of an image, none for an element that holds other elements, and
		/// <see cref="ServiceFormLimits.MaxTextLength"/> for any other.
		/// </summary>
		/// <param name="Element">The element.</param>
		/// <param name="Length">The number of characters added.</param>
		/// <returns>If the element's whole text is within its limit.</returns>
		private static bool AddText(OpenElement Element, int Length)
		{
			Element.TextLength += Length;

			if (Element.Name == "uri")
				return Element.TextLength <= ServiceFormLimits.MaxImageUriLength;

			return containers.Contains(Element.Name) || Element.TextLength <= ServiceFormLimits.MaxTextLength;
		}

		/// <summary>
		/// Checks the length of each attribute of the element the reader is on, and moves the reader back to the element.
		/// </summary>
		/// <param name="Reader">The reader, on an element.</param>
		/// <returns>If every attribute is at most <see cref="ServiceFormLimits.MaxAttributeLength"/> long.</returns>
		private static bool AttributesWithinLimit(XmlReader Reader)
		{
			bool Within = true;

			if (Reader.MoveToFirstAttribute())
			{
				do
				{
					if (Reader.Value.Length > ServiceFormLimits.MaxAttributeLength)
					{
						Within = false;
						break;
					}
				}
				while (Reader.MoveToNextAttribute());

				Reader.MoveToElement();
			}

			return Within;
		}

		/// <summary>
		/// Gets if an element is the root of a form to fill in: an <c>x</c> element of <c>jabber:x:data</c> with the type
		/// <c>form</c>.
		/// </summary>
		/// <param name="Root">The root element, if any.</param>
		/// <returns>If it is the root of a form to fill in.</returns>
		private static bool IsFormRoot([NotNullWhen(true)] XmlElement? Root)
		{
			return Root is not null &&
				Root.LocalName == "x" &&
				Root.NamespaceURI == ServiceFormLimits.DataFormsNamespace &&
				Root.GetAttribute("type") == "form";
		}

		/// <summary>
		/// Gets if two fields share a name. Fields without a name, such as fixed texts, don't count.
		/// </summary>
		/// <param name="Fields">The field elements.</param>
		/// <returns>If a name is used twice.</returns>
		private static bool HasDuplicateNames(IReadOnlyList<XmlElement> Fields)
		{
			HashSet<string> Names = new(StringComparer.Ordinal);

			foreach (XmlElement Field in Fields)
			{
				string Var = Field.GetAttribute("var");
				if (Var.Length > 0 && !Names.Add(Var))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Gets the hidden fields with a name, with the values they came with. No value holds a character XML 1.0 forbids,
		/// since the reader refuses a form with one.
		/// </summary>
		/// <param name="Fields">The field elements.</param>
		/// <returns>The hidden fields, in the order of the form.</returns>
		private static List<ServiceFormHiddenField> HiddenOf(IReadOnlyList<XmlElement> Fields)
		{
			List<ServiceFormHiddenField> Hidden = new();

			foreach (XmlElement Field in Fields)
			{
				string Var = Field.GetAttribute("var");
				if (Var.Length > 0 && Field.GetAttribute("type") == "hidden")
					Hidden.Add(new ServiceFormHiddenField(Var, ValuesOf(Field)));
			}

			return Hidden;
		}

		/// <summary>
		/// Gets the texts the service marked on fields as errors: the last <c>error</c> child of each field with a name, as
		/// the XMPP library reads it.
		/// </summary>
		/// <param name="Fields">The field elements.</param>
		/// <returns>The texts, by the names of the fields.</returns>
		private static Dictionary<string, string> ErrorsOf(IReadOnlyList<XmlElement> Fields)
		{
			Dictionary<string, string> Errors = new(StringComparer.Ordinal);

			foreach (XmlElement Field in Fields)
			{
				string Var = Field.GetAttribute("var");
				XmlElement? Error = ChildElements(Field, "error").LastOrDefault();
				string Text = Error?.InnerText.Trim() ?? string.Empty;

				if (Var.Length > 0 && Text.Length > 0)
					Errors[Var] = Text;
			}

			return Errors;
		}

		/// <summary>
		/// Gets the names of the fields the form page shows as answers: fields with a name that are not hidden, fixed or only
		/// an image, and, when the form has pages, only those its pages refer to, as the page lays the form out.
		/// </summary>
		/// <param name="Root">The root element of the form.</param>
		/// <param name="Fields">The field elements.</param>
		/// <returns>The names.</returns>
		private static HashSet<string> AnswerVarsOf(XmlElement Root, IReadOnlyList<XmlElement> Fields)
		{
			HashSet<string> Vars = new(StringComparer.Ordinal);

			foreach (XmlElement Field in Fields)
			{
				string Var = Field.GetAttribute("var");
				string Type = Field.GetAttribute("type");

				if (Var.Length == 0 || Type == "hidden" || Type == "fixed")
					continue;

				if (!fieldTypes.Contains(Type) && ChildElements(Field, "media").Count > 0)
					continue;

				Vars.Add(Var);
			}

			List<XmlElement> Pages = ChildElements(Root, "page");
			if (Pages.Count > 0)
			{
				HashSet<string> Placed = new(StringComparer.Ordinal);

				foreach (XmlElement Page in Pages)
					AddFieldReferences(Page, Placed);

				Vars.IntersectWith(Placed);
			}

			return Vars;
		}

		/// <summary>
		/// Adds the names of the fields a page or a section of the form's layout refers to, also in the sections inside it.
		/// </summary>
		/// <param name="Section">The page or section.</param>
		/// <param name="Placed">Gets the names.</param>
		private static void AddFieldReferences(XmlElement Section, HashSet<string> Placed)
		{
			foreach (XmlElement Child in ChildElements(Section, null))
			{
				if (Child.LocalName == "fieldref")
				{
					string Var = Child.GetAttribute("var");
					if (Var.Length > 0)
						Placed.Add(Var);
				}
				else if (Child.LocalName == "section")
					AddFieldReferences(Child, Placed);
			}
		}

		/// <summary>
		/// Finds what makes the app leave a form to the browser: a post-back field, media other than images carried in the
		/// form, checks of values the form page can't run with its own time limit, or a pattern the app can't run safely.
		/// </summary>
		/// <param name="Fields">The field elements.</param>
		/// <param name="Cancel">Stops the tests of the patterns.</param>
		/// <returns><see cref="ServiceFormCheck.Form"/> when there is nothing, or what was found first.</returns>
		private static ServiceFormCheck RefusalOf(IReadOnlyList<XmlElement> Fields, CancellationToken Cancel)
		{
			int Images = 0;
			List<(string Pattern, IReadOnlyList<string> Samples)> Patterns = new();

			foreach (XmlElement Field in Fields)
			{
				int Validations = 0;
				int ListRanges = 0;

				foreach (XmlElement Child in ChildElements(Field, null))
				{
					switch (Child.LocalName)
					{
						case "postBack":
							return ServiceFormCheck.PostBack;

						case "media":
							foreach (XmlElement Address in ChildElements(Child, "uri"))
							{
								Images++;
								if (Images > ServiceFormLimits.MaxImages || !IsInlineImage(Address.InnerText))
									return ServiceFormCheck.Media;
							}
							break;

						case "validate":
							Validations++;

							foreach (XmlElement Method in ChildElements(Child, null))
							{
								if (Method.LocalName == "regex")
									Patterns.Add((Method.InnerText, PatternSamplesOf(Field)));
								else if (Method.LocalName == "list-range")
									ListRanges++;
							}
							break;
					}
				}

				// The XMPP library wraps each list range around the check before it, also across validate elements, and the
				// form page unwraps only one, so a pattern inside more would run without the page's time limit.
				if (Validations > 1 || ListRanges > 1)
					return ServiceFormCheck.UnsupportedValidation;
			}

			return CheckPatterns(Patterns, Cancel);
		}

		/// <summary>
		/// Checks the patterns of a form, within <see cref="ServiceFormLimits.MaxPatterns"/> and, together, within
		/// <see cref="ServiceFormLimits.PatternBudget"/>.
		/// </summary>
		/// <param name="Patterns">The patterns, each with the samples of its field.</param>
		/// <param name="Cancel">Stops the tests.</param>
		/// <returns><see cref="ServiceFormCheck.Form"/> when every pattern may be run,
		/// <see cref="ServiceFormCheck.Cancelled"/> when the tests were stopped, or else
		/// <see cref="ServiceFormCheck.UnsafePattern"/>.</returns>
		private static ServiceFormCheck CheckPatterns(IReadOnlyList<(string Pattern, IReadOnlyList<string> Samples)> Patterns,
			CancellationToken Cancel)
		{
			if (Patterns.Count > ServiceFormLimits.MaxPatterns)
				return ServiceFormCheck.UnsafePattern;

			Stopwatch Watch = Stopwatch.StartNew();

			foreach ((string Pattern, IReadOnlyList<string> Samples) in Patterns)
			{
				ServiceFormCheck Check = TestPattern(Pattern, Samples, Watch, ServiceFormLimits.PatternBudget, Cancel);
				if (Check != ServiceFormCheck.Form)
					return Check;
			}

			return ServiceFormCheck.Form;
		}

		/// <summary>
		/// Tests a pattern on the test strings and on samples, each with a time limit of
		/// <see cref="ServiceFormLimits.PatternTimeout"/>, or what is left of the budget when that is less. The budget is
		/// checked after each test, so the tests end at most one time limit after it runs out.
		/// </summary>
		/// <param name="Pattern">The pattern.</param>
		/// <param name="Samples">The samples.</param>
		/// <param name="Watch">Measures the time used of the budget, also by patterns tested before.</param>
		/// <param name="Budget">How long the tests may take, counted by <paramref name="Watch"/>.</param>
		/// <param name="Cancel">Stops the tests.</param>
		/// <returns><see cref="ServiceFormCheck.Form"/> when the pattern may be run, <see cref="ServiceFormCheck.Cancelled"/>
		/// when the tests were stopped, or else <see cref="ServiceFormCheck.UnsafePattern"/>.</returns>
		private static ServiceFormCheck TestPattern(string Pattern, IEnumerable<string> Samples, Stopwatch Watch, TimeSpan Budget,
			CancellationToken Cancel)
		{
			if (Pattern.Length > ServiceFormLimits.MaxPatternLength)
				return ServiceFormCheck.UnsafePattern;

			Regex? Expression = null;

			foreach (string Probe in patternProbes.Concat(Samples))
			{
				if (Cancel.IsCancellationRequested)
					return ServiceFormCheck.Cancelled;

				TimeSpan Left = Budget - Watch.Elapsed;
				if (Left < minimumProbeTimeout)
					return ServiceFormCheck.UnsafePattern;

				TimeSpan Limit = Left < ServiceFormLimits.PatternTimeout ? Left : ServiceFormLimits.PatternTimeout;

				// The pattern is compiled again only when less of the budget is left than its time limit.
				if (Expression is null || Limit < Expression.MatchTimeout)
				{
					try
					{
						Expression = new Regex(Pattern, RegexOptions.None, Limit);
					}
					catch (ArgumentException)
					{
						return ServiceFormCheck.UnsafePattern;
					}
				}

				try
				{
					_ = Expression.Match(Probe);
				}
				catch (RegexMatchTimeoutException)
				{
					return ServiceFormCheck.UnsafePattern;
				}

				if (Watch.Elapsed >= Budget)
					return ServiceFormCheck.UnsafePattern;
			}

			return ServiceFormCheck.Form;
		}

		/// <summary>
		/// Gets if a character may be part of base64 data.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If it is a letter or digit from ASCII, <c>+</c>, <c>/</c> or <c>=</c>.</returns>
		private static bool IsBase64Character(char Character)
		{
			return (Character >= 'A' && Character <= 'Z') ||
				(Character >= 'a' && Character <= 'z') ||
				(Character >= '0' && Character <= '9') ||
				Character == '+' || Character == '/' || Character == '=';
		}

		/// <summary>
		/// Gets the settings to read XML from a web answer with: no document type, nothing loaded from outside, no character
		/// XML 1.0 forbids, also as a character reference, and comments and processing instructions left out.
		/// </summary>
		/// <returns>The settings.</returns>
		private static XmlReaderSettings ReaderSettings()
		{
			return new XmlReaderSettings
			{
				DtdProcessing = DtdProcessing.Prohibit,
				XmlResolver = null,
				CheckCharacters = true,
				IgnoreComments = true,
				IgnoreProcessingInstructions = true,
				CloseInput = true
			};
		}

		/// <summary>
		/// An element the structure check is inside, with what it holds so far.
		/// </summary>
		private sealed class OpenElement
		{
			/// <summary>
			/// Creates an element the structure check is inside.
			/// </summary>
			/// <param name="Name">The local name of the element.</param>
			public OpenElement(string Name)
			{
				this.Name = Name;
			}

			/// <summary>
			/// The local name of the element.
			/// </summary>
			public string Name { get; }

			/// <summary>
			/// The length of its text so far, with the text of the elements inside it.
			/// </summary>
			public int TextLength { get; set; }

			/// <summary>
			/// The values it holds directly, when it is a field.
			/// </summary>
			public int Values { get; set; }

			/// <summary>
			/// The options it holds directly, when it is a field.
			/// </summary>
			public int Options { get; set; }
		}
	}
}
