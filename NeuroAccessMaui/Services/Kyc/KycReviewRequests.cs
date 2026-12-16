using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// The rules for the requests the user sent to people and review services to confirm the details of an application:
	/// which are kept, which one a service works on, how an answer or a pushed address changes them, and how they are saved.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Requests are kept for the application that waits for review, and let go when it ends or another takes its place; at
	/// most <see cref="MaxCount"/> are kept. Only one review service works at a time: choosing another stops waiting for the
	/// first. A pushed address is kept only for a service that still works on a request for the application, and is let go
	/// when the service is done, fails or is cancelled. A confirmation counts as confirmed only once it is added to the
	/// application.
	/// </para>
	/// <para>
	/// Every change returns a new list of copies, so a list a reader holds never changes. Identifiers are compared without
	/// regard to case. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycReviewRequests
	{
		/// <summary>
		/// The most requests kept. The oldest go first.
		/// </summary>
		public const int MaxCount = 20;

		/// <summary>
		/// How long after the user chose to continue to a review service its first address may open by itself.
		/// </summary>
		public static readonly TimeSpan AutoOpenWindow = TimeSpan.FromMinutes(2);

		private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
		{
			Converters = { new JsonStringEnumConverter() }
		};

		/// <summary>
		/// Saves requests as JSON, with their kinds and states by name.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <returns>The JSON.</returns>
		public static string Serialize(IReadOnlyList<KycReviewRequest> Requests)
		{
			return JsonSerializer.Serialize(Requests, jsonOptions);
		}

		/// <summary>
		/// Reads requests saved with <see cref="Serialize"/>. Requests without a petition or an application are dropped, and
		/// unreadable JSON gives none.
		/// </summary>
		/// <param name="Json">The JSON, if any.</param>
		/// <returns>The requests.</returns>
		public static IReadOnlyList<KycReviewRequest> Deserialize(string? Json)
		{
			if (string.IsNullOrWhiteSpace(Json))
				return Array.Empty<KycReviewRequest>();

			try
			{
				List<KycReviewRequest>? Requests = JsonSerializer.Deserialize<List<KycReviewRequest>>(Json, jsonOptions);
				if (Requests is null)
					return Array.Empty<KycReviewRequest>();

				return Requests
					.Where(Request => Request is not null &&
						!string.IsNullOrWhiteSpace(Request.PetitionId) &&
						!string.IsNullOrWhiteSpace(Request.ApplicationId))
					.ToList();
			}
			catch (JsonException)
			{
				return Array.Empty<KycReviewRequest>();
			}
			catch (NotSupportedException)
			{
				return Array.Empty<KycReviewRequest>();
			}
		}

		/// <summary>
		/// Keeps only the requests for the application that waits for review, the newest <see cref="MaxCount"/> of them. None
		/// are kept when no application waits: once it is approved, withdrawn or turned down, or the profile holds none.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application the profile holds, if any.</param>
		/// <param name="ApplicationWaits">If that application still waits for review.</param>
		/// <returns>The requests kept.</returns>
		public static IReadOnlyList<KycReviewRequest> KeepFor(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId, bool ApplicationWaits)
		{
			if (string.IsNullOrWhiteSpace(ApplicationId) || !ApplicationWaits)
				return Array.Empty<KycReviewRequest>();

			return Requests
				.Where(Request => SameId(Request.ApplicationId, ApplicationId))
				.OrderByDescending(Request => Request.AskedUtc)
				.Take(MaxCount)
				.OrderBy(Request => Request.AskedUtc)
				.ToList();
		}

		/// <summary>
		/// Gets if the first address a review service pushes opens by itself: only within <see cref="AutoOpenWindow"/> after
		/// the user chose to continue to the service, and only while the application's page shows. Otherwise the user opens it
		/// with Open again.
		/// </summary>
		/// <param name="ContinuedUtc">When the user chose to continue to the service.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <param name="PageShown">If the application's page shows.</param>
		/// <returns>If the address opens by itself.</returns>
		public static bool OpensByItself(DateTime ContinuedUtc, DateTime NowUtc, bool PageShown)
		{
			TimeSpan Since = NowUtc - ContinuedUtc;
			return PageShown && Since >= TimeSpan.Zero && Since <= AutoOpenWindow;
		}

		/// <summary>
		/// Gets if an address a review service pushed may still open once the app has read the service's questions, which can
		/// take a while: only while the request waits for the service, for the profile's current application and at the same
		/// address, while the application's page shows, and, for the first address that opens by itself, within
		/// <see cref="AutoOpenWindow"/> after the user chose to continue. Otherwise nothing opens, and the user can open it
		/// again.
		/// </summary>
		/// <param name="Request">The request, read again after the questions, or null when it is no longer kept.</param>
		/// <param name="Url">The address the questions were read from.</param>
		/// <param name="IsCurrentApplication">If the request is for the application the profile holds now.</param>
		/// <param name="PageShown">If the application's page shows.</param>
		/// <param name="ContinuedUtc">When the user chose to continue to the service, for the first address that opens by
		/// itself, or null when the user asked to open it again.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If the questions or the web page may open.</returns>
		public static bool MayOpenAfterFetch(KycReviewRequest? Request, string Url, bool IsCurrentApplication, bool PageShown,
			DateTime? ContinuedUtc, DateTime NowUtc)
		{
			if (Request is null || !WaitsForService(Request) || !IsCurrentApplication || !PageShown)
				return false;

			if (!string.Equals(Request.LastUrl, Url, StringComparison.Ordinal))
				return false;

			return ContinuedUtc is null || OpensByItself(ContinuedUtc.Value, NowUtc, PageShown);
		}

		/// <summary>
		/// Gets if an address a review service's questions came from may open in the browser, when the user chooses to
		/// continue there: only while the request waits for the service, for the profile's current application, and the
		/// address is still the last one the service pushed. An older address never opens once a newer one came.
		/// </summary>
		/// <param name="Request">The request, read again, or null when it is no longer kept.</param>
		/// <param name="Url">The address the questions came from.</param>
		/// <param name="IsCurrentApplication">If the request is for the application the profile holds now.</param>
		/// <returns>If the address may open in the browser.</returns>
		public static bool MayContinueInBrowser(KycReviewRequest? Request, string Url, bool IsCurrentApplication)
		{
			return Request is not null &&
				WaitsForService(Request) &&
				IsCurrentApplication &&
				string.Equals(Request.LastUrl, Url, StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets if a review service the user chose for an application has answered or was cancelled. It is offered only after
		/// the automatic result, so a message after that is never a new automatic result.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>If a service was used.</returns>
		public static bool ServiceWasUsed(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId)
		{
			return ForApplication(Requests, ApplicationId)
				.Any(Request => Request.Kind == KycReviewRequestKind.Service && Request.State != KycReviewRequestState.Waiting);
		}

		/// <summary>
		/// Compares two chat addresses without their resources, and without regard to case.
		/// </summary>
		/// <param name="First">The first address.</param>
		/// <param name="Second">The second address.</param>
		/// <returns>If both are given and name the same account.</returns>
		public static bool SameAddress(string? First, string? Second)
		{
			return SameId(BareOf(First), BareOf(Second));
		}

		/// <summary>
		/// Gets the requests for an application, newest first.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>The requests for the application.</returns>
		public static IReadOnlyList<KycReviewRequest> ForApplication(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId)
		{
			if (string.IsNullOrWhiteSpace(ApplicationId))
				return Array.Empty<KycReviewRequest>();

			return Requests
				.Where(Request => SameId(Request.ApplicationId, ApplicationId))
				.OrderByDescending(Request => Request.AskedUtc)
				.ToList();
		}

		/// <summary>
		/// Gets the requests the application's page lists under who was asked: all but the services the user stopped waiting
		/// for, newest first.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>The requests to list.</returns>
		public static IReadOnlyList<KycReviewRequest> Listed(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId)
		{
			return ForApplication(Requests, ApplicationId)
				.Where(Request => Request.State != KycReviewRequestState.Cancelled)
				.ToList();
		}

		/// <summary>
		/// Finds a request by its petition.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>The request, or null when none was sent with that petition.</returns>
		public static KycReviewRequest? Find(IReadOnlyList<KycReviewRequest> Requests, string? PetitionId)
		{
			if (string.IsNullOrWhiteSpace(PetitionId))
				return null;

			return Requests.FirstOrDefault(Request => SameId(Request.PetitionId, PetitionId));
		}

		/// <summary>
		/// Gets the review service that works on the application now: the request to a service that still waits for an answer.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>The request, or null when no service works on the application.</returns>
		public static KycReviewRequest? PendingService(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId)
		{
			return ForApplication(Requests, ApplicationId)
				.FirstOrDefault(Request => Request.Kind == KycReviewRequestKind.Service && Request.State == KycReviewRequestState.Waiting);
		}

		/// <summary>
		/// Gets the review service the application's page shows on its own: the one that works now, or the last one that
		/// could not confirm the user, until the user has seen that and chosen another way.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>The request, or null when the page shows the ways to choose from.</returns>
		public static KycReviewRequest? ActiveService(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId)
		{
			KycReviewRequest? Latest = ForApplication(Requests, ApplicationId)
				.FirstOrDefault(Request => Request.Kind == KycReviewRequestKind.Service && Request.State != KycReviewRequestState.Cancelled);

			if (Latest is null)
				return null;

			return Latest.State switch
			{
				KycReviewRequestState.Waiting => Latest,
				KycReviewRequestState.Failed when !Latest.FailureSeen => Latest,
				_ => null
			};
		}

		/// <summary>
		/// Gets the latest request to a review service whose legal ID signed a review, so the review can be named after the
		/// service.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <param name="ReviewerId">The legal ID that signed the review.</param>
		/// <returns>The request, or null when no service with that legal ID was asked.</returns>
		public static KycReviewRequest? ServiceOfReviewer(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId, string? ReviewerId)
		{
			if (string.IsNullOrWhiteSpace(ReviewerId))
				return null;

			return ForApplication(Requests, ApplicationId)
				.FirstOrDefault(Request => Request.Kind == KycReviewRequestKind.Service && SameId(Request.ReviewerId, ReviewerId));
		}

		/// <summary>
		/// Adds a request, in place of any with the same petition. A request to a review service stops waiting for any other
		/// service that works on the same application.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="Request">The request to add.</param>
		/// <returns>The requests afterwards.</returns>
		public static IReadOnlyList<KycReviewRequest> Add(IReadOnlyList<KycReviewRequest> Requests, KycReviewRequest Request)
		{
			List<KycReviewRequest> Result = new List<KycReviewRequest>();

			foreach (KycReviewRequest Existing in Requests)
			{
				if (SameId(Existing.PetitionId, Request.PetitionId))
					continue;

				KycReviewRequest Copy = Existing.Copy();
				if (Request.Kind == KycReviewRequestKind.Service &&
					Copy.Kind == KycReviewRequestKind.Service &&
					Copy.State == KycReviewRequestState.Waiting &&
					SameId(Copy.ApplicationId, Request.ApplicationId))
				{
					Copy.State = KycReviewRequestState.Cancelled;
					Copy.LastUrl = null;
				}

				Result.Add(Copy);
			}

			Result.Add(Request.Copy());
			return Result;
		}

		/// <summary>
		/// Removes a request, such as one that could not be sent.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>The requests afterwards.</returns>
		public static IReadOnlyList<KycReviewRequest> Remove(IReadOnlyList<KycReviewRequest> Requests, string? PetitionId)
		{
			return Requests
				.Where(Request => !SameId(Request.PetitionId, PetitionId))
				.Select(Request => Request.Copy())
				.ToList();
		}

		/// <summary>
		/// Records the answer to a request: accepted, which waits until the confirmation is added, or else declined by a
		/// person or failed for a service. A no only changes a request that still waits; a yes also one the user stopped
		/// waiting for, since the service went on. A confirmation already added stays confirmed.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="PetitionId">The identifier of the petition answered.</param>
		/// <param name="Accepted">If the person or service confirmed the details.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The requests afterwards.</returns>
		public static IReadOnlyList<KycReviewRequest> Answer(IReadOnlyList<KycReviewRequest> Requests, string? PetitionId, bool Accepted,
			DateTime NowUtc)
		{
			return Change(Requests, Request => SameId(Request.PetitionId, PetitionId), Request =>
			{
				if (Request.State == KycReviewRequestState.Confirmed)
					return;

				if (Accepted)
					Finish(Request, KycReviewRequestState.Accepted, NowUtc);
				else if (Request.State == KycReviewRequestState.Waiting)
				{
					Finish(Request, Request.Kind == KycReviewRequestKind.Service ? KycReviewRequestState.Failed : KycReviewRequestState.Declined,
						NowUtc);
				}
			});
		}

		/// <summary>
		/// Records that the confirmation by a legal ID was added to an application, where the server counts it: the latest
		/// request to that legal ID that is not declined or failed is confirmed.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <param name="ReviewerId">The legal ID that signed the confirmation.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The requests afterwards.</returns>
		public static IReadOnlyList<KycReviewRequest> Added(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId, string? ReviewerId,
			DateTime NowUtc)
		{
			KycReviewRequest? Latest = ForApplication(Requests, ApplicationId)
				.FirstOrDefault(Request => SameId(Request.ReviewerId, ReviewerId) &&
					Request.State is not (KycReviewRequestState.Declined or KycReviewRequestState.Failed));

			if (Latest is null)
				return Requests;

			return Change(Requests, Request => SameId(Request.PetitionId, Latest.PetitionId),
				Request => Finish(Request, KycReviewRequestState.Confirmed, NowUtc));
		}

		/// <summary>
		/// Records that the review service that works on an application could not confirm the user.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The requests afterwards.</returns>
		public static IReadOnlyList<KycReviewRequest> FailService(IReadOnlyList<KycReviewRequest> Requests, string? ApplicationId, DateTime NowUtc)
		{
			KycReviewRequest? Pending = PendingService(Requests, ApplicationId);
			if (Pending is null)
				return Requests;

			return Change(Requests, Request => SameId(Request.PetitionId, Pending.PetitionId),
				Request => Finish(Request, KycReviewRequestState.Failed, NowUtc));
		}

		/// <summary>
		/// Stops waiting for a review service on this phone, so the user can choose another way.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>The requests afterwards.</returns>
		public static IReadOnlyList<KycReviewRequest> Cancel(IReadOnlyList<KycReviewRequest> Requests, string? PetitionId)
		{
			return Change(Requests,
				Request => SameId(Request.PetitionId, PetitionId) && Request.Kind == KycReviewRequestKind.Service &&
					Request.State == KycReviewRequestState.Waiting,
				Request =>
				{
					Request.State = KycReviewRequestState.Cancelled;
					Request.LastUrl = null;
				});
		}

		/// <summary>
		/// Records that the user has seen that a review service could not confirm them.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="PetitionId">The identifier of the petition.</param>
		/// <returns>The requests afterwards.</returns>
		public static IReadOnlyList<KycReviewRequest> SeeFailure(IReadOnlyList<KycReviewRequest> Requests, string? PetitionId)
		{
			return Change(Requests, Request => SameId(Request.PetitionId, PetitionId), Request => Request.FailureSeen = true);
		}

		/// <summary>
		/// Keeps an address a review service pushed, only for a request to a service that still waits.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="PetitionId">The identifier of the petition the address is for.</param>
		/// <param name="Url">The address.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The requests afterwards.</returns>
		public static IReadOnlyList<KycReviewRequest> SetAddress(IReadOnlyList<KycReviewRequest> Requests, string? PetitionId, string Url,
			DateTime NowUtc)
		{
			return Change(Requests, Request => SameId(Request.PetitionId, PetitionId) && WaitsForService(Request), Request =>
			{
				Request.LastUrl = Url;
				Request.LastUrlUtc = NowUtc;
			});
		}

		/// <summary>
		/// Gets if a request is to a review service that still waits for an answer, so an address it pushes may be kept.
		/// </summary>
		/// <param name="Request">The request, if any.</param>
		/// <returns>If the request waits for a service.</returns>
		public static bool WaitsForService(KycReviewRequest? Request)
		{
			return Request is not null && Request.Kind == KycReviewRequestKind.Service && Request.State == KycReviewRequestState.Waiting;
		}

		/// <summary>
		/// Records an answer, and lets go of the address the service pushed.
		/// </summary>
		/// <param name="Request">The request, a copy.</param>
		/// <param name="State">The new state.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		private static void Finish(KycReviewRequest Request, KycReviewRequestState State, DateTime NowUtc)
		{
			Request.State = State;
			Request.AnsweredUtc = NowUtc;
			Request.LastUrl = null;
		}

		/// <summary>
		/// Changes the requests that match, on copies.
		/// </summary>
		/// <param name="Requests">The requests.</param>
		/// <param name="Matches">Which requests to change.</param>
		/// <param name="Apply">The change, made on a copy.</param>
		/// <returns>The requests afterwards.</returns>
		private static IReadOnlyList<KycReviewRequest> Change(IReadOnlyList<KycReviewRequest> Requests, Func<KycReviewRequest, bool> Matches,
			Action<KycReviewRequest> Apply)
		{
			List<KycReviewRequest> Result = new List<KycReviewRequest>(Requests.Count);

			foreach (KycReviewRequest Request in Requests)
			{
				KycReviewRequest Copy = Request.Copy();
				if (Matches(Request))
					Apply(Copy);

				Result.Add(Copy);
			}

			return Result;
		}

		/// <summary>
		/// Gets a chat address without its resource.
		/// </summary>
		/// <param name="Address">The address, if any.</param>
		/// <returns>The bare address, or null when none is given.</returns>
		private static string? BareOf(string? Address)
		{
			if (string.IsNullOrWhiteSpace(Address))
				return null;

			string Clean = Address.Trim();
			int Slash = Clean.IndexOf('/');
			return Slash >= 0 ? Clean[..Slash] : Clean;
		}

		/// <summary>
		/// Compares two identifiers without regard to case or surrounding white space.
		/// </summary>
		/// <param name="First">The first identifier.</param>
		/// <param name="Second">The second identifier.</param>
		/// <returns>If both are given and the same.</returns>
		private static bool SameId(string? First, string? Second)
		{
			return !string.IsNullOrWhiteSpace(First) &&
				!string.IsNullOrWhiteSpace(Second) &&
				string.Equals(First.Trim(), Second.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}
}
