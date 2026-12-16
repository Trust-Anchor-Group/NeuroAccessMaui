using System.Net;

namespace NeuroAccessMaui.UnitTests.Services.Mocks
{
	/// <summary>Returns queued OTP responses and records the last submitted form.</summary>
	/// <param name="Replies">HTTP status and body for each expected request.</param>
	internal sealed class MockOtpHandler(params (HttpStatusCode Status, string Body)[] Replies) : HttpMessageHandler
	{
		internal int Requests { get; private set; }
		internal string? Form { get; private set; }

		/// <inheritdoc/>
		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel)
		{
			Assert.AreEqual(HttpMethod.Post, Request.Method);
			Assert.AreEqual("/otp", Request.RequestUri?.AbsolutePath);
			Assert.AreEqual("text/html", Request.Headers.Accept.ToString());
			Assert.IsNotNull(Request.Content);
			Assert.AreEqual("application/x-www-form-urlencoded", Request.Content.Headers.ContentType?.MediaType);
			this.Form = await Request.Content.ReadAsStringAsync(Cancel);

			Assert.IsTrue(this.Requests < Replies.Length, "Unexpected OTP retry.");
			(HttpStatusCode Status, string Body) = Replies[this.Requests++];
			return new HttpResponseMessage(Status) { Content = new StringContent(Body) };
		}
	}
}
