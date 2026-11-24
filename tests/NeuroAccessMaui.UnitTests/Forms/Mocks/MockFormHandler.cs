using System.Net;
using System.Net.Http.Headers;

namespace NeuroAccessMaui.UnitTests.Forms.Mocks;

/// <summary>A web server in memory: it answers every request with one prepared answer, and keeps what was asked.</summary>
internal sealed class MockFormHandler : HttpMessageHandler
{
	private readonly HttpStatusCode status;
	private readonly string? mediaType;
	private readonly byte[]? body;

	/// <summary>Creates the server.</summary>
	/// <param name="Status">The status it answers with.</param>
	/// <param name="MediaType">The media type of the answer, with any parameters, or null for no body.</param>
	/// <param name="Body">The body of the answer, or null for none.</param>
	internal MockFormHandler(HttpStatusCode Status, string? MediaType, byte[]? Body)
	{
		this.status = Status;
		this.mediaType = MediaType;
		this.body = Body;
	}

	/// <summary>Gets or sets how long the server waits before it answers.</summary>
	internal TimeSpan Delay { get; set; }

	/// <summary>Gets or sets an exception the server throws in place of an answer, such as a broken connection.</summary>
	internal Exception? Failure { get; set; }

	/// <summary>Gets or sets the length the server gives for the body. Null gives none, so the body must be read to know.</summary>
	internal long? GivenLength { get; set; }

	/// <summary>Gets or sets if the server gives the real length of the body.</summary>
	internal bool GivesLength { get; set; } = true;

	/// <summary>Gets or sets an address the server redirects to, with the status it answers with.</summary>
	internal string? Location { get; set; }

	/// <summary>Gets how many requests came.</summary>
	internal int Requests { get; private set; }

	/// <summary>Gets the method of the last request.</summary>
	internal HttpMethod? Method { get; private set; }

	/// <summary>Gets the address of the last request.</summary>
	internal Uri? Address { get; private set; }

	/// <summary>Gets the Accept header of the last request.</summary>
	internal string Accept { get; private set; } = string.Empty;

	/// <summary>Gets the Accept-Language header of the last request.</summary>
	internal string AcceptLanguage { get; private set; } = string.Empty;

	/// <summary>Gets the User-Agent header of the last request.</summary>
	internal string UserAgent { get; private set; } = string.Empty;

	/// <summary>Gets the Cache-Control header of the last request, if it had one.</summary>
	internal CacheControlHeaderValue? CacheControl { get; private set; }

	/// <summary>Gets the Pragma header of the last request.</summary>
	internal string Pragma { get; private set; } = string.Empty;

	/// <summary>Gets the Content-Type header of the body of the last request, if it had one.</summary>
	internal string? ContentType { get; private set; }

	/// <summary>Gets the body of the last request, if it had one.</summary>
	internal string? Sent { get; private set; }

	/// <inheritdoc/>
	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel)
	{
		this.Requests++;
		this.Method = Request.Method;
		this.Address = Request.RequestUri;
		this.Accept = Request.Headers.Accept.ToString();
		this.AcceptLanguage = Request.Headers.AcceptLanguage.ToString();
		this.UserAgent = Request.Headers.UserAgent.ToString();
		this.CacheControl = Request.Headers.CacheControl;
		this.Pragma = Request.Headers.Pragma.ToString();

		if (Request.Content is not null)
		{
			this.ContentType = Request.Content.Headers.ContentType?.ToString();
			this.Sent = await Request.Content.ReadAsStringAsync(Cancel);
		}

		if (this.Delay > TimeSpan.Zero)
			await Task.Delay(this.Delay, Cancel);

		if (this.Failure is not null)
			throw this.Failure;

		HttpResponseMessage Response = new(this.status);

		if (this.Location is not null)
			Response.Headers.Location = new Uri(this.Location);

		if (this.body is not null)
		{
			ByteArrayContent Content = new(this.body);

			if (this.mediaType is not null)
				Content.Headers.ContentType = MediaTypeHeaderValue.Parse(this.mediaType);

			if (this.GivenLength is not null)
				Content.Headers.ContentLength = this.GivenLength;
			else if (!this.GivesLength)
				Content.Headers.ContentLength = null;

			Response.Content = Content;
		}

		return Response;
	}
}
