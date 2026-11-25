namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Where a sent application for a Personal ID is while it is not finished, as the application card on Home tells the
	/// user. <see cref="KycApplicationProgress"/> gives each phase its step, its tint and its words.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycApplicationPhase
	{
		/// <summary>
		/// No sent application is running: none was sent, it is only saved on the phone, or it has ended.
		/// </summary>
		None,

		/// <summary>
		/// The provider checks the application automatically.
		/// </summary>
		Checking,

		/// <summary>
		/// The automatic check left details open, or people have started to confirm the user, so the application waits for
		/// a final check by the provider, by people the user asked, or by a review service.
		/// </summary>
		InReview,

		/// <summary>
		/// The reviewer asked the user to change something before the application can be approved.
		/// </summary>
		NeedsChanges,

		/// <summary>
		/// The application was approved and the Personal ID is being made.
		/// </summary>
		Finishing
	}
}
