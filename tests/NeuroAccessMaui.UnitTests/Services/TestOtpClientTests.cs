using System.Net;
using NeuroAccessMaui.Testing.Services;
using NeuroAccessMaui.UnitTests.Services.Mocks;

namespace NeuroAccessMaui.UnitTests.Services
{
	/// <summary>Checks OTP polling without a live endpoint or real retry delays.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class TestOtpClientTests
	{
		private static readonly Uri endpoint = new("https://example.test/otp");

		/// <summary>Retries transient errors and ignores numbers longer than six digits.</summary>
		/// <returns>The asynchronous polling check.</returns>
		[TestMethod]
		public async Task Test_01_PollUntilCodeAvailableAsync()
		{
			using MockOtpHandler Handler = new(
				(HttpStatusCode.RequestTimeout, ""),
				(HttpStatusCode.TooManyRequests, ""),
				(HttpStatusCode.ServiceUnavailable, ""),
				(HttpStatusCode.OK, "code: 1234567"),
				(HttpStatusCode.OK, "Verification code: <b>492816</b>"));
			TestOtpClient Client = new(endpoint, Handler, TimeSpan.Zero);

			Assert.AreEqual("492816", await Client.FetchAsync("+15550001234"));
			Assert.AreEqual("PhoneNr=%2B15550001234", Handler.Form);
			Assert.AreEqual(5, Handler.Requests);
		}

		/// <summary>Permanent errors stop polling without exposing the request or response.</summary>
		/// <returns>The asynchronous failure check.</returns>
		[TestMethod]
		public async Task Test_02_Unauthorized_RedactsDetailsAsync()
		{
			using MockOtpHandler Handler = new((HttpStatusCode.Unauthorized, "private-server-detail 492816"));
			TestOtpClient Client = new(endpoint, Handler, TimeSpan.Zero);

			AssertFailedException Error = await Assert.ThrowsExactlyAsync<AssertFailedException>(() => Client.FetchAsync("+15550001234"));
			Assert.AreEqual("OTP endpoint returned non-retryable HTTP 401.", Error.Message);
		}

		/// <summary>Limits the size of the response before searching for a code.</summary>
		/// <returns>The asynchronous size check.</returns>
		[TestMethod]
		public async Task Test_03_OversizedResponseAsync()
		{
			using MockOtpHandler Handler = new((HttpStatusCode.OK, new string('x', 1_048_577)));
			TestOtpClient Client = new(endpoint, Handler, TimeSpan.Zero);

			AssertFailedException Error = await Assert.ThrowsExactlyAsync<AssertFailedException>(() => Client.FetchAsync("+15550001234"));
			Assert.AreEqual("OTP response exceeds the size limit.", Error.Message);
		}
	}
}
