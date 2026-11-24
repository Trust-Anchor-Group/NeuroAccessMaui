namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Who the user asked to confirm the details of an application.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Saved by name, so the names never change.
	/// </remarks>
	public enum KycReviewRequestKind
	{
		/// <summary>
		/// A person who knows the user and has a digital ID.
		/// </summary>
		Person,

		/// <summary>
		/// A review service the ID provider offers, which may open a web page or another app.
		/// </summary>
		Service
	}
}
