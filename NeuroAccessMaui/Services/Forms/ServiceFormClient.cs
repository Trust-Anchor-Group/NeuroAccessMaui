using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// Asks a review service's web address for a form the app can show, and sends the filled-in form back to it.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A form is asked for with a GET that accepts only <see cref="ServiceFormLimits.MediaType"/>, in the app's language,
	/// and waits at most <see cref="ServiceFormLimits.FetchTimeout"/>. It is sent back with a POST to the same address, of
	/// the type <see cref="ServiceFormLimits.MediaType"/> in UTF-8, with the same headers, waiting at most
	/// <see cref="ServiceFormLimits.SendTimeout"/>. Both name the app only as <see cref="ServiceFormLimits.UserAgent"/>,
	/// with no version, device or system, and ask that no copy is kept on the way (<c>Cache-Control: no-store, no-cache</c>
	/// and <c>Pragma: no-cache</c>). Neither follows a redirection or sends or keeps cookies, and an answer is read only up
	/// to <see cref="ServiceFormLimits.MaxBodyBytes"/>. The answer is checked with <see cref="ServiceFormRules"/> away from
	/// the calling thread, and the check stops when the time for the request runs out or the user leaves.
	/// </para>
	/// <para>
	/// The app uses one client for the process, <see cref="Shared"/>. On iOS and Mac Catalyst its handler also keeps no
	/// answer in the system's shared web cache. Nothing of the form or the answer is logged here. Plain .NET without MAUI,
	/// so unit tests can link it with a handler of their own.
	/// </para>
	/// </remarks>
	public sealed class ServiceFormClient
	{
		private const int readChunkBytes = 16 * 1024;
		private static readonly HttpClient sharedHttp = new(CreatePlatformHandler());
		private readonly HttpClient http;
		private readonly TimeSpan fetchTimeout;
		private readonly TimeSpan sendTimeout;

		/// <summary>
		/// Creates a client that sends its requests through an HTTP client, and waits as long as
		/// <see cref="ServiceFormLimits"/> says.
		/// </summary>
		/// <param name="Http">The HTTP client. The caller keeps it, and disposes it if it must.</param>
		public ServiceFormClient(HttpClient Http)
			: this(Http, ServiceFormLimits.FetchTimeout, ServiceFormLimits.SendTimeout)
		{
		}

		/// <summary>
		/// Creates a client that sends its requests through an HTTP client, and waits as long as given.
		/// </summary>
		/// <param name="Http">The HTTP client. The caller keeps it, and disposes it if it must.</param>
		/// <param name="FetchTimeout">How long to wait for a form.</param>
		/// <param name="SendTimeout">How long to wait for the answer to a form sent.</param>
		public ServiceFormClient(HttpClient Http, TimeSpan FetchTimeout, TimeSpan SendTimeout)
		{
			this.http = Http;
			this.fetchTimeout = FetchTimeout;
			this.sendTimeout = SendTimeout;
		}

		/// <summary>
		/// The client the app uses, over its own HTTP client that follows no redirection and keeps no cookies.
		/// </summary>
		public static ServiceFormClient Shared { get; } = new(sharedHttp);

		/// <summary>
		/// Creates the handler of the app's HTTP client for forms: it follows no redirection, so a redirection is an answer
		/// like any other, and it sends and keeps no cookies.
		/// </summary>
		/// <returns>The handler.</returns>
		public static HttpClientHandler CreateHandler()
		{
			return new HttpClientHandler
			{
				AllowAutoRedirect = false,
				UseCookies = false
			};
		}

		/// <summary>
		/// Creates the handler of the app's HTTP client for forms on the platform it runs on. On iOS and Mac Catalyst it is
		/// the system's own handler, which then also keeps no answer in the shared web cache; elsewhere it is
		/// <see cref="CreateHandler"/>. Neither follows a redirection or sends or keeps cookies.
		/// </summary>
		/// <returns>The handler.</returns>
		private static HttpMessageHandler CreatePlatformHandler()
		{
#if IOS || MACCATALYST
			return new NSUrlSessionHandler
			{
				AllowAutoRedirect = false,
				UseCookies = false,
				DisableCaching = true
			};
#else
			return CreateHandler();
#endif
		}

		/// <summary>
		/// Asks an address for a form.
		/// </summary>
		/// <param name="Address">The <c>https</c> address, see <see cref="ServiceFormRules.MayAskForForm"/>.</param>
		/// <param name="Language">The app's language, such as <c>sv</c>, or null to send none.</param>
		/// <param name="Cancel">Stops the request when the user leaves.</param>
		/// <returns>The answer, as checked with <see cref="ServiceFormRules.CheckAnswer"/>.</returns>
		public async Task<ServiceFormAnswer> FetchAsync(Uri Address, string? Language, CancellationToken Cancel)
		{
			using HttpRequestMessage Request = new(HttpMethod.Get, Address);
			AddHeaders(Request, Language);

			return await this.ExchangeAsync(Request, this.fetchTimeout, true, Cancel).ConfigureAwait(false);
		}

		/// <summary>
		/// Sends a filled-in form back to the address it came from.
		/// </summary>
		/// <param name="Address">The <c>https</c> address the form came from.</param>
		/// <param name="Body">The submission, see <see cref="ServiceFormSubmitBody"/>.</param>
		/// <param name="Language">The app's language, such as <c>sv</c>, or null to send none.</param>
		/// <param name="Cancel">Stops the request when the user leaves.</param>
		/// <returns>The answer, with its media type and body checked with <see cref="ServiceFormRules.CheckContent"/>,
		/// whatever its status. See <see cref="ServiceFormRules.ClassifyPost"/>.</returns>
		public async Task<ServiceFormAnswer> SendAsync(Uri Address, string Body, string? Language, CancellationToken Cancel)
		{
			using HttpRequestMessage Request = new(HttpMethod.Post, Address);
			AddHeaders(Request, Language);

			ByteArrayContent Content = new(Encoding.UTF8.GetBytes(Body));
			Content.Headers.ContentType = new MediaTypeHeaderValue(ServiceFormLimits.MediaType)
			{
				CharSet = "utf-8"
			};
			Request.Content = Content;

			return await this.ExchangeAsync(Request, this.sendTimeout, false, Cancel).ConfigureAwait(false);
		}

		/// <summary>
		/// Sends a request and checks the answer, within a time limit.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Timeout">How long to wait, for the answer and its body together.</param>
		/// <param name="RequireSuccess">If only a 2xx answer is read, as for a request for a form.</param>
		/// <param name="Cancel">Stops the request when the user leaves.</param>
		/// <returns>The answer, as checked.</returns>
		private async Task<ServiceFormAnswer> ExchangeAsync(HttpRequestMessage Request, TimeSpan Timeout, bool RequireSuccess,
			CancellationToken Cancel)
		{
			using CancellationTokenSource Deadline = CancellationTokenSource.CreateLinkedTokenSource(Cancel);
			Deadline.CancelAfter(Timeout);

			int? Status = null;

			try
			{
				using HttpResponseMessage Response = await this.http.SendAsync(Request, HttpCompletionOption.ResponseHeadersRead,
					Deadline.Token).ConfigureAwait(false);

				Status = (int)Response.StatusCode;
				if (RequireSuccess && !ServiceFormRules.IsSuccess(Status.Value))
					return Answer(Status, ServiceFormCheck.NotSuccess);

				HttpContentHeaders Headers = Response.Content.Headers;
				if (!ServiceFormRules.IsFormMediaType(Headers.ContentType?.MediaType))
					return Answer(Status, ServiceFormCheck.NotXmpp);

				if (!ServiceFormRules.IsAcceptableLength(Headers.ContentLength))
					return Answer(Status, ServiceFormCheck.TooLarge);

				using Stream Body = await Response.Content.ReadAsStreamAsync(Deadline.Token).ConfigureAwait(false);
				byte[]? Data = await ReadAtMostAsync(Body, ServiceFormLimits.MaxBodyBytes, Deadline.Token).ConfigureAwait(false);
				if (Data is null)
					return Answer(Status, ServiceFormCheck.TooLarge);

				// Patterns are tried with time limits while the form is checked, so the check never runs on the caller's thread,
				// and it stops with the request's own time limit.
				byte[] Received = Data;
				CancellationToken Stop = Deadline.Token;
				(ServiceFormCheck Check, ServiceFormDocument? Document, bool IsForm) = await Task.Run(() => CheckBody(Received, Stop), Stop)
					.ConfigureAwait(false);

				if (Check == ServiceFormCheck.Cancelled && !Cancel.IsCancellationRequested)
					Check = ServiceFormCheck.Timeout;

				return new ServiceFormAnswer
				{
					StatusCode = Status,
					Check = Check,
					Document = Document,
					IsForm = IsForm,
					Bytes = Received.Length
				};
			}
			catch (OperationCanceledException) when (Cancel.IsCancellationRequested)
			{
				return Answer(Status, ServiceFormCheck.Cancelled);
			}
			catch (OperationCanceledException)
			{
				return Answer(Status, ServiceFormCheck.Timeout);
			}
			catch (HttpRequestException)
			{
				return Answer(Status, ServiceFormCheck.NetworkError);
			}
			catch (IOException)
			{
				return Answer(Status, ServiceFormCheck.NetworkError);
			}
		}

		/// <summary>
		/// Checks a body that was read.
		/// </summary>
		/// <param name="Data">The body.</param>
		/// <param name="Stop">Stops the check.</param>
		/// <returns>What the check found, the form when the body is one, and if the body is a form to fill in at all.</returns>
		private static (ServiceFormCheck Check, ServiceFormDocument? Document, bool IsForm) CheckBody(byte[] Data, CancellationToken Stop)
		{
			ServiceFormCheck Check = ServiceFormRules.CheckBody(Data, Stop, out ServiceFormDocument? Document);
			bool IsForm = Document is not null || ServiceFormRules.HasFormRoot(Data);
			return (Check, Document, IsForm);
		}

		/// <summary>
		/// Makes an answer without a form.
		/// </summary>
		/// <param name="Status">The HTTP status code, if an answer came.</param>
		/// <param name="Check">What the check found.</param>
		/// <returns>The answer.</returns>
		private static ServiceFormAnswer Answer(int? Status, ServiceFormCheck Check)
		{
			return new ServiceFormAnswer
			{
				StatusCode = Status,
				Check = Check
			};
		}

		/// <summary>
		/// Asks for a form only, and for the app's language when it is a valid language tag; names the app only as
		/// <see cref="ServiceFormLimits.UserAgent"/>, so the platform adds no device or system; and asks that no copy of the
		/// request or its answer is kept on the way.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Language">The app's language, if any.</param>
		private static void AddHeaders(HttpRequestMessage Request, string? Language)
		{
			Request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(ServiceFormLimits.MediaType));

			if (!string.IsNullOrWhiteSpace(Language) &&
				StringWithQualityHeaderValue.TryParse(Language.Trim(), out StringWithQualityHeaderValue? Tag))
			{
				Request.Headers.AcceptLanguage.Add(Tag);
			}

			Request.Headers.UserAgent.Clear();
			Request.Headers.UserAgent.Add(new ProductInfoHeaderValue(new ProductHeaderValue(ServiceFormLimits.UserAgent)));

			Request.Headers.CacheControl = new CacheControlHeaderValue
			{
				NoStore = true,
				NoCache = true
			};
			Request.Headers.Pragma.Add(new NameValueHeaderValue("no-cache"));
		}

		/// <summary>
		/// Reads a body to its end, unless it grows past a limit.
		/// </summary>
		/// <param name="Source">The body.</param>
		/// <param name="MaxBytes">The most bytes it may have.</param>
		/// <param name="Cancel">Stops the reading.</param>
		/// <returns>The bytes, or null when there are more than <paramref name="MaxBytes"/>. Reading stops as soon as the
		/// limit is passed.</returns>
		private static async Task<byte[]?> ReadAtMostAsync(Stream Source, int MaxBytes, CancellationToken Cancel)
		{
			using MemoryStream Collected = new();
			byte[] Chunk = new byte[readChunkBytes];
			int Read;

			while ((Read = await Source.ReadAsync(Chunk, Cancel).ConfigureAwait(false)) > 0)
			{
				if (Collected.Length + Read > MaxBytes)
					return null;

				Collected.Write(Chunk, 0, Read);
			}

			return Collected.ToArray();
		}
	}
}
