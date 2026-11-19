namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// What a stored notification asks the user: the kind of request, who asks, why, and which petition or contract it is
	/// about. Made by <see cref="NotificationRequests.Describe"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class NotificationRequest
	{
		/// <summary>
		/// Creates a description of a request.
		/// </summary>
		/// <param name="Kind">What the user is asked.</param>
		/// <param name="RequestorAddress">The address of the one who asks, if known.</param>
		/// <param name="PetitionId">The petition the request is, for petitions.</param>
		/// <param name="Purpose">Why the one who asks says they ask, if they said.</param>
		/// <param name="ContractId">The contract the request is about, for contract requests.</param>
		/// <param name="RequestorIdentityId">The ID of the one who asks, if the request carried it.</param>
		public NotificationRequest(NotificationRequestKind Kind, string? RequestorAddress, string? PetitionId, string? Purpose,
			string? ContractId, string? RequestorIdentityId)
		{
			this.Kind = Kind;
			this.RequestorAddress = RequestorAddress;
			this.PetitionId = PetitionId;
			this.Purpose = Purpose;
			this.ContractId = ContractId;
			this.RequestorIdentityId = RequestorIdentityId;
		}

		/// <summary>
		/// What the user is asked.
		/// </summary>
		public NotificationRequestKind Kind { get; }

		/// <summary>
		/// The address of the one who asks, if known.
		/// </summary>
		public string? RequestorAddress { get; }

		/// <summary>
		/// The petition the request is, for petitions. Answering the petition answers the notification.
		/// </summary>
		public string? PetitionId { get; }

		/// <summary>
		/// Why the one who asks says they ask, if they said. For a contract invitation, the message that came with it.
		/// </summary>
		public string? Purpose { get; }

		/// <summary>
		/// The contract the request is about, for contract invitations and requests to see a contract.
		/// </summary>
		public string? ContractId { get; }

		/// <summary>
		/// The ID of the one who asks, if the request carried it.
		/// </summary>
		public string? RequestorIdentityId { get; }

		/// <summary>
		/// If the request stays under Needs you until it is answered, rather than leaving when it is opened.
		/// </summary>
		public bool StaysUntilAnswered => NotificationRequests.StaysUntilAnswered(this.Kind);
	}
}
