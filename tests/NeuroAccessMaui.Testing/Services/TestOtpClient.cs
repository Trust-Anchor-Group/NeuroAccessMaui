using System.Text.RegularExpressions;

namespace NeuroAccessMaui.Testing.Services;

/// <summary>Retrieves the verification code sent to a temporary test phone number.</summary>
/// <param name="Endpoint">Temporary phone service address.</param>
/// <param name="Handler">Optional in-memory transport for unit tests.</param>
/// <param name="RetryDelay">Time between polls, normally one second.</param>
internal sealed class TestOtpClient(Uri Endpoint, HttpMessageHandler? Handler = null, TimeSpan? RetryDelay = null)
{
	private const int attempts = 15;

	/// <summary>Polls the endpoint until it returns a six-digit code for <paramref name="Phone"/>.</summary>
	internal async Task<string> FetchAsync(string Phone)
	{
		using HttpClient Client = Handler is null ? new() : new(Handler, disposeHandler: false);
		Client.Timeout = TimeSpan.FromSeconds(5);
		Client.MaxResponseContentBufferSize = 1024 * 1024;
		Client.DefaultRequestHeaders.Accept.ParseAdd("text/html");
		for (int i = 0; i < attempts; i++)
		{
			try
			{
				using FormUrlEncodedContent Form = new FormUrlEncodedContent(new Dictionary<string, string> { ["PhoneNr"] = Phone });
				using HttpResponseMessage Response = await Client.PostAsync(Endpoint, Form);
				if ((int)Response.StatusCode is >= 400 and < 500 and not (408 or 429))
					throw new AssertFailedException($"OTP endpoint returned non-retryable HTTP {(int)Response.StatusCode}.");

				if (Response.IsSuccessStatusCode)
				{
					string Content = await Response.Content.ReadAsStringAsync();
					Match Code = Regex.Match(Content, @"(?is)(?:verification\s*code|otp(?:\s*code)?|code)\D{0,240}?(?<!\d)(\d{6})(?!\d)");
					if (Code.Success)
						return Code.Groups[1].Value;
				}
			}
			catch (HttpRequestException Error) when (Error.HttpRequestError == HttpRequestError.ConfigurationLimitExceeded)
			{
				throw new AssertFailedException("OTP response exceeds the size limit.");
			}
			catch (Exception Error) when (Error is HttpRequestException or TaskCanceledException)
			{
				// The endpoint is temporary test infrastructure; retry until the attempts run out.
			}
			if (i + 1 < attempts)
				await Task.Delay(RetryDelay ?? TimeSpan.FromSeconds(1));
		}
		throw new AssertFailedException($"No verification code after {attempts} attempts.");
	}
}
