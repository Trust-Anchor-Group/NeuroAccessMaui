namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model
{
	/// <summary>
	/// A peer review of the user's ID application that someone accepted, kept on the phone until the user adds it to the
	/// application. Adding it signs with the user's keys, so it waits for the user to choose and confirm.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. It is saved as JSON, see <see cref="PendingPeerReviews"/>.
	/// </remarks>
	public sealed class PendingPeerReview
	{
		/// <summary>
		/// The ID of the application that was reviewed.
		/// </summary>
		public string ApplicationId { get; set; } = string.Empty;

		/// <summary>
		/// The application as it was reviewed, as XML: the reviewer signed this version.
		/// </summary>
		public string ApplicationXml { get; set; } = string.Empty;

		/// <summary>
		/// The legal ID of the person who reviewed the application.
		/// </summary>
		public string ReviewerId { get; set; } = string.Empty;

		/// <summary>
		/// The reviewer's identity, as XML.
		/// </summary>
		public string ReviewerXml { get; set; } = string.Empty;

		/// <summary>
		/// The reviewer's signature of the application, in Base64.
		/// </summary>
		public string Signature { get; set; } = string.Empty;

		/// <summary>
		/// When the review arrived (UTC).
		/// </summary>
		public DateTime Received { get; set; }
	}
}
