using System;

namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// A change of the phone number or email address, as the phone keeps it between app starts: the application for the new
	/// ID, the ID it replaces, the details the new ID carries, and how far the change has come.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. It is kept as JSON.
	/// </remarks>
	public sealed record KeptContactChange
	{
		/// <summary>
		/// The account the change belongs to, as its bare address. A change kept for another account is ignored.
		/// </summary>
		public string Account { get; init; } = string.Empty;

		/// <summary>
		/// What the user changed.
		/// </summary>
		public ContactChangeKind Kind { get; init; }

		/// <summary>
		/// The number of the application for the new ID.
		/// </summary>
		public string ApplicationId { get; init; } = string.Empty;

		/// <summary>
		/// The number of the ID the new one replaces: the ID in use when the change was sent.
		/// </summary>
		public string ReplacesId { get; init; } = string.Empty;

		/// <summary>
		/// The phone number the new ID carries, in international form, or an empty string.
		/// </summary>
		public string Phone { get; init; } = string.Empty;

		/// <summary>
		/// The email address the new ID carries, or an empty string.
		/// </summary>
		public string EMail { get; init; } = string.Empty;

		/// <summary>
		/// The country the new ID carries, as its two-letter code, or an empty string.
		/// </summary>
		public string Country { get; init; } = string.Empty;

		/// <summary>
		/// How far the change has come.
		/// </summary>
		public ContactChangeStage Stage { get; init; }

		/// <summary>
		/// Why the new ID was turned down, once the provider said so.
		/// </summary>
		public ContactChangeRejection Rejection { get; init; }

		/// <summary>
		/// When the application was sent, in UTC.
		/// </summary>
		public DateTime SentUtc { get; init; }
	}
}
