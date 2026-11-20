namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// The answer of <see cref="KycPendingApplications.Check"/>: send the new application, or show one that already waits for
	/// review.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycSendCheck
	{
		/// <summary>
		/// The answer that sends the new application.
		/// </summary>
		public static readonly KycSendCheck Send = new KycSendCheck(KycSendCheckKind.Send, null);

		/// <summary>
		/// Initializes a new instance of the <see cref="KycSendCheck"/> class.
		/// </summary>
		/// <param name="Kind">What happens.</param>
		/// <param name="ApplicationId">The application that waits for review, or null when the new one is sent.</param>
		public KycSendCheck(KycSendCheckKind Kind, string? ApplicationId)
		{
			this.Kind = Kind;
			this.ApplicationId = ApplicationId;
		}

		/// <summary>
		/// Gets what happens.
		/// </summary>
		public KycSendCheckKind Kind { get; }

		/// <summary>
		/// Gets the identifier of the application that already waits for review, or null when the new one is sent.
		/// </summary>
		public string? ApplicationId { get; }
	}
}
