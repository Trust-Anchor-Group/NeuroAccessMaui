namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// What sending does with a reserved preview the app believes is not sent yet, once the server has said what it holds,
	/// as <see cref="KycChipReadoutRules.Recover"/> decides.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycReservationRecovery
	{
		/// <summary>
		/// The reservation still waits, so the application is sent with it.
		/// </summary>
		Send,

		/// <summary>
		/// The reservation still waits, and sending it had begun: the server holds some of its files. Only the files it lacks
		/// are uploaded, and it is marked ready for approval, then recorded as sent.
		/// </summary>
		FinishSending,

		/// <summary>
		/// The reservation was already sent, and the provider has acted on it, such as when the app stopped between sending
		/// it and recording it. It is recorded as sent and never sent again.
		/// </summary>
		RecordAsSent,

		/// <summary>
		/// The server no longer has the reservation, so it can never be sent. It is let go, with its chip read, and the chip
		/// is read again for a new one.
		/// </summary>
		StartOver,

		/// <summary>
		/// The server could not be asked. Nothing is sent or let go, and the user tries again later.
		/// </summary>
		TryLater
	}
}
