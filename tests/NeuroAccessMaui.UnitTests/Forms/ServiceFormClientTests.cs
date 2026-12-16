using System.Net;
using System.Text;
using NeuroAccessMaui.Services.Forms;
using NeuroAccessMaui.UnitTests.Forms.Mocks;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>Checks how the app asks a review service's web address for a form and sends the answers back: the headers,
/// the limits, the time limits, and what each answer becomes.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ServiceFormClientTests
{
	private const string formMediaType = "application/xmpp+xml";
	private static readonly Uri address = new("https://review.example.org/check?jwt=abc");
	private static readonly HashSet<string> answers = new(StringComparer.Ordinal) { "name", "phone", "slot" };

	/// <summary>Asks with a GET that accepts only a form, in the app's language, and reads the form.</summary>
	[TestMethod]
	public async Task Test_01_Fetch_AsksForFormInLanguage()
	{
		MockFormHandler Server = new(HttpStatusCode.OK, formMediaType + "; charset=utf-8",
			Utf8("<x xmlns='jabber:x:data' type='form'><field var='t' type='hidden'><value>j.w.t</value></field></x>"));

		ServiceFormAnswer Answer = await Client(Server).FetchAsync(address, "sv", CancellationToken.None);

		Assert.AreEqual(ServiceFormCheck.Form, Answer.Check);
		Assert.AreEqual(200, Answer.StatusCode);
		Assert.IsNotNull(Answer.Document);
		Assert.AreEqual("t", Answer.Document.Hidden[0].Var);
		Assert.AreEqual(HttpMethod.Get, Server.Method);
		Assert.AreEqual(address, Server.Address);
		Assert.AreEqual(formMediaType, Server.Accept);
		Assert.AreEqual("sv", Server.AcceptLanguage);
		Assert.IsNull(Server.Sent);
	}

	/// <summary>Takes 406 Not Acceptable, a redirection and a web page as no form, so the browser opens as before. That the
	/// redirection is not followed is up to the app's own handler, see Test_03.</summary>
	[TestMethod]
	public async Task Test_02_Fetch_NoForm_ToBrowser()
	{
		MockFormHandler NotAcceptable = new(HttpStatusCode.NotAcceptable, "text/plain", Utf8("Not acceptable"));
		MockFormHandler Redirect = new(HttpStatusCode.Found, null, null) { Location = "https://review.example.org/login" };
		MockFormHandler Page = new(HttpStatusCode.OK, "text/html", Utf8("<html><body>Hello</body></html>"));

		Assert.AreEqual(ServiceFormCheck.NotSuccess, (await Client(NotAcceptable).FetchAsync(address, null, CancellationToken.None)).Check);
		Assert.AreEqual(ServiceFormCheck.NotSuccess, (await Client(Redirect).FetchAsync(address, null, CancellationToken.None)).Check);
		Assert.AreEqual(ServiceFormCheck.NotXmpp, (await Client(Page).FetchAsync(address, null, CancellationToken.None)).Check);
		Assert.AreEqual(string.Empty, Page.AcceptLanguage);
	}

	/// <summary>The app's own handler follows no redirection and sends and keeps no cookies.</summary>
	[TestMethod]
	public void Test_03_Handler_NoRedirectsNoCookies()
	{
		using HttpClientHandler Handler = ServiceFormClient.CreateHandler();

		Assert.IsFalse(Handler.AllowAutoRedirect);
		Assert.IsFalse(Handler.UseCookies);
	}

	/// <summary>Refuses an answer larger than 256 KiB by the length it gives, and stops reading one that grows past it.</summary>
	[TestMethod]
	public async Task Test_04_Fetch_AtMost256KiB()
	{
		MockFormHandler Claimed = new(HttpStatusCode.OK, formMediaType, Utf8("<x/>")) { GivenLength = 256 * 1024 + 1 };
		MockFormHandler Growing = new(HttpStatusCode.OK, formMediaType, new byte[300 * 1024]) { GivesLength = false };

		Assert.AreEqual(ServiceFormCheck.TooLarge, (await Client(Claimed).FetchAsync(address, null, CancellationToken.None)).Check);
		Assert.AreEqual(ServiceFormCheck.TooLarge, (await Client(Growing).FetchAsync(address, null, CancellationToken.None)).Check);
	}

	/// <summary>Gives up when the server is slow, when the user leaves, and when the connection fails.</summary>
	[TestMethod]
	public async Task Test_05_Fetch_TimeoutCancelAndNetwork()
	{
		MockFormHandler Slow = new(HttpStatusCode.OK, formMediaType, Utf8("<x/>")) { Delay = TimeSpan.FromSeconds(5) };
		MockFormHandler Broken = new(HttpStatusCode.OK, formMediaType, Utf8("<x/>")) { Failure = new HttpRequestException("No route") };
		using CancellationTokenSource Left = new();
		Left.Cancel();

		ServiceFormClient Quick = new(new HttpClient(Slow), TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));

		Assert.AreEqual(ServiceFormCheck.Timeout, (await Quick.FetchAsync(address, null, CancellationToken.None)).Check);
		Assert.AreEqual(ServiceFormCheck.Cancelled, (await Client(Slow).FetchAsync(address, null, Left.Token)).Check);
		Assert.AreEqual(ServiceFormCheck.NetworkError, (await Client(Broken).FetchAsync(address, null, CancellationToken.None)).Check);
	}

	/// <summary>Sends the answers with a POST to the same address, as a form in UTF-8, with the same headers.</summary>
	[TestMethod]
	public async Task Test_06_Send_PostsForm()
	{
		MockFormHandler Server = new(HttpStatusCode.NoContent, null, null);
		string Body = "<x xmlns='jabber:x:data' type='submit'><field var='name'><value>Åsa &amp; Örjan</value></field></x>";

		ServiceFormAnswer Answer = await Client(Server).SendAsync(address, Body, "es", CancellationToken.None);

		Assert.AreEqual(HttpMethod.Post, Server.Method);
		Assert.AreEqual(address, Server.Address);
		Assert.AreEqual("application/xmpp+xml; charset=utf-8", Server.ContentType);
		Assert.AreEqual(formMediaType, Server.Accept);
		Assert.AreEqual("es", Server.AcceptLanguage);
		Assert.AreEqual(Body, Server.Sent);
		Assert.AreEqual(ServiceFormPostOutcome.Done, ServiceFormRules.ClassifyPost(Answer, 1, answers));
	}

	/// <summary>Maps the answer to the answers sent: another form, more questions after the fifth form, errors on fields, a
	/// server error, and no answer.</summary>
	[TestMethod]
	public async Task Test_07_Send_Outcomes()
	{
		MockFormHandler Next = new(HttpStatusCode.OK, formMediaType, Utf8("<x xmlns='jabber:x:data' type='form'><field var='slot' type='list-single'/></x>"));
		MockFormHandler Errors = new(HttpStatusCode.BadRequest, formMediaType,
			Utf8("<x xmlns='jabber:x:data' type='form'><field var='phone' type='text-single'><error>Too short.</error></field></x>"));
		MockFormHandler Failing = new(HttpStatusCode.InternalServerError, "text/html", Utf8("<html/>"));
		MockFormHandler Slow = new(HttpStatusCode.OK, formMediaType, Utf8("<x/>")) { Delay = TimeSpan.FromSeconds(5) };
		ServiceFormClient Quick = new(new HttpClient(Slow), TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));

		ServiceFormAnswer NextAnswer = await Client(Next).SendAsync(address, "<x/>", null, CancellationToken.None);
		ServiceFormAnswer ErrorsAnswer = await Client(Errors).SendAsync(address, "<x/>", null, CancellationToken.None);

		Assert.AreEqual(ServiceFormPostOutcome.NextForm, ServiceFormRules.ClassifyPost(NextAnswer, 1, answers));
		Assert.AreEqual(ServiceFormPostOutcome.MoreQuestions, ServiceFormRules.ClassifyPost(NextAnswer, 5, answers));
		Assert.AreEqual(ServiceFormPostOutcome.FieldErrors, ServiceFormRules.ClassifyPost(ErrorsAnswer, 1, answers));
		Assert.AreEqual("Too short.", ErrorsAnswer.Document!.FieldErrors["phone"]);
		Assert.AreEqual(ServiceFormPostOutcome.Refused,
			ServiceFormRules.ClassifyPost(await Client(Failing).SendAsync(address, "<x/>", null, CancellationToken.None), 1, answers));
		Assert.AreEqual(ServiceFormPostOutcome.Failed,
			ServiceFormRules.ClassifyPost(await Quick.SendAsync(address, "<x/>", null, CancellationToken.None), 1, answers));
	}

	/// <summary>Names the app only as NeuroAccess, with no version, device or system, and asks that no copy is kept on the
	/// way, on the GET and on the POST.</summary>
	[TestMethod]
	public async Task Test_08_Headers_GenericAgentAndNoCache()
	{
		MockFormHandler Fetched = new(HttpStatusCode.OK, formMediaType, Utf8("<x xmlns='jabber:x:data' type='form'/>"));
		MockFormHandler Sent = new(HttpStatusCode.NoContent, null, null);

		await Client(Fetched).FetchAsync(address, "sv", CancellationToken.None);
		await Client(Sent).SendAsync(address, "<x xmlns='jabber:x:data' type='submit'/>", "sv", CancellationToken.None);

		foreach (MockFormHandler Server in new[] { Fetched, Sent })
		{
			Assert.AreEqual("NeuroAccess", Server.UserAgent);
			Assert.IsTrue(Server.CacheControl?.NoStore == true);
			Assert.IsTrue(Server.CacheControl?.NoCache == true);
			Assert.AreEqual("no-cache", Server.Pragma);
		}
	}

	/// <summary>Takes a 2xx answer to the answers sent that is a form the app doesn't show as more questions for the
	/// browser, and any other 2xx answer as done.</summary>
	[TestMethod]
	public async Task Test_09_Send_FormNotShown_MoreQuestions()
	{
		string TooMany = string.Concat(Enumerable.Repeat("<value>a</value>", 51));
		MockFormHandler PostBack = new(HttpStatusCode.OK, formMediaType,
			Utf8("<x xmlns='jabber:x:data' type='form'><field var='c' type='list-single'><postBack xmlns='urn:xmpp:xdata:dynamic'/></field></x>"));
		MockFormHandler Complex = new(HttpStatusCode.OK, formMediaType,
			Utf8("<x xmlns='jabber:x:data' type='form'><field var='m' type='list-multi'>" + TooMany + "</field></x>"));
		MockFormHandler Result = new(HttpStatusCode.OK, formMediaType, Utf8("<x xmlns='jabber:x:data' type='result'/>"));
		MockFormHandler Page = new(HttpStatusCode.OK, "text/html", Utf8("<html/>"));

		ServiceFormAnswer PostBackAnswer = await Client(PostBack).SendAsync(address, "<x/>", null, CancellationToken.None);
		ServiceFormAnswer ComplexAnswer = await Client(Complex).SendAsync(address, "<x/>", null, CancellationToken.None);
		ServiceFormAnswer ResultAnswer = await Client(Result).SendAsync(address, "<x/>", null, CancellationToken.None);
		ServiceFormAnswer PageAnswer = await Client(Page).SendAsync(address, "<x/>", null, CancellationToken.None);

		Assert.AreEqual(ServiceFormCheck.PostBack, PostBackAnswer.Check);
		Assert.IsTrue(PostBackAnswer.IsForm);
		Assert.AreEqual(ServiceFormPostOutcome.MoreQuestions, ServiceFormRules.ClassifyPost(PostBackAnswer, 1, answers));
		Assert.AreEqual(ServiceFormCheck.TooComplex, ComplexAnswer.Check);
		Assert.IsTrue(ComplexAnswer.IsForm);
		Assert.AreEqual(ServiceFormPostOutcome.MoreQuestions, ServiceFormRules.ClassifyPost(ComplexAnswer, 1, answers));
		Assert.IsFalse(ResultAnswer.IsForm);
		Assert.AreEqual(ServiceFormPostOutcome.Done, ServiceFormRules.ClassifyPost(ResultAnswer, 1, answers));
		Assert.IsFalse(PageAnswer.IsForm);
		Assert.AreEqual(ServiceFormPostOutcome.Done, ServiceFormRules.ClassifyPost(PageAnswer, 1, answers));
	}

	private static ServiceFormClient Client(MockFormHandler Server)
	{
		return new ServiceFormClient(new HttpClient(Server));
	}

	private static byte[] Utf8(string Text)
	{
		return Encoding.UTF8.GetBytes(Text);
	}
}
