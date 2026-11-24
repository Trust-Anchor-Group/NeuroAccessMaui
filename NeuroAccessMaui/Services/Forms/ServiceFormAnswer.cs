namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// A review service's web answer to a request for a form, or to a form sent, as the app checked it. It holds no part of
	/// the body but the checked form, so it can be logged by its status, check and size.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class ServiceFormAnswer
	{
		/// <summary>
		/// The HTTP status code of the answer, or null when no answer came.
		/// </summary>
		public int? StatusCode { get; init; }

		/// <summary>
		/// What the check of the answer found.
		/// </summary>
		public ServiceFormCheck Check { get; init; }

		/// <summary>
		/// The form in the answer, when its body is a form that passed the structure check, even one the app doesn't show
		/// (see <see cref="Check"/>), so the texts it marks on fields can be read. Null otherwise.
		/// </summary>
		public ServiceFormDocument? Document { get; init; }

		/// <summary>
		/// If the body is a form to fill in, an <c>x</c> element of <c>jabber:x:data</c> with the type <c>form</c>, whether
		/// or not the app can show it. See <see cref="ServiceFormRules.HasFormRoot"/>.
		/// </summary>
		public bool IsForm { get; init; }

		/// <summary>
		/// The number of bytes of the body that were read.
		/// </summary>
		public long Bytes { get; init; }
	}
}
