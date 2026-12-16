using System;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// A request the user sent to a person or a review service to confirm the details of an application, kept on the phone
	/// so the application's page can say who was asked, and what they answered, also after the app restarts.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. It is saved as JSON, see <see cref="KycReviewRequests"/>.
	/// </remarks>
	public sealed class KycReviewRequest
	{
		/// <summary>
		/// The identifier of the petition sent, which the answer and any address the service pushes name.
		/// </summary>
		public string PetitionId { get; set; } = string.Empty;

		/// <summary>
		/// The identifier of the application the request is for.
		/// </summary>
		public string ApplicationId { get; set; } = string.Empty;

		/// <summary>
		/// Who was asked: a person or a review service.
		/// </summary>
		public KycReviewRequestKind Kind { get; set; }

		/// <summary>
		/// The name of the person or service, if known.
		/// </summary>
		public string? Name { get; set; }

		/// <summary>
		/// The legal ID the request was sent to.
		/// </summary>
		public string ReviewerId { get; set; } = string.Empty;

		/// <summary>
		/// The bare address that holds the legal ID the request was sent to. A review service sends its answer and any address
		/// to open from there, so nothing from another address is taken for the service's. Null when it was not read.
		/// </summary>
		public string? ReviewerJid { get; set; }

		/// <summary>
		/// The identifier of the review service, for a service.
		/// </summary>
		public string? ServiceId { get; set; }

		/// <summary>
		/// The address of the service's logo, for a service that has one.
		/// </summary>
		public string? IconUrl { get; set; }

		/// <summary>
		/// The width the service gives for its logo, or 0 when it gives none.
		/// </summary>
		public int IconWidth { get; set; }

		/// <summary>
		/// The height the service gives for its logo, or 0 when it gives none.
		/// </summary>
		public int IconHeight { get; set; }

		/// <summary>
		/// When the request was sent (UTC).
		/// </summary>
		public DateTime AskedUtc { get; set; }

		/// <summary>
		/// Where the request is.
		/// </summary>
		public KycReviewRequestState State { get; set; }

		/// <summary>
		/// When the answer came (UTC), if one has.
		/// </summary>
		public DateTime? AnsweredUtc { get; set; }

		/// <summary>
		/// The last address the service pushed for the user to open, while it still works. It is cleared when the service is
		/// done, fails or is cancelled.
		/// </summary>
		public string? LastUrl { get; set; }

		/// <summary>
		/// When the last address came (UTC), if one has.
		/// </summary>
		public DateTime? LastUrlUtc { get; set; }

		/// <summary>
		/// If the user has seen that the service could not confirm them, and chose another way.
		/// </summary>
		public bool FailureSeen { get; set; }

		/// <summary>
		/// Makes a copy of the request, so a change never touches a list another reader holds.
		/// </summary>
		/// <returns>The copy.</returns>
		public KycReviewRequest Copy()
		{
			return (KycReviewRequest)this.MemberwiseClone();
		}
	}
}
