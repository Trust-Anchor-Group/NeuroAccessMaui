namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// What the answer to a form sent to a review service means for the form page. See
	/// <see cref="ServiceFormRules.ClassifyPost"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ServiceFormPostOutcome
	{
		/// <summary>
		/// The service took the answers and asks more questions in another form, which the page shows.
		/// </summary>
		NextForm,

		/// <summary>
		/// The service took the answers. The page closes.
		/// </summary>
		Done,

		/// <summary>
		/// The service took the answers and asks more questions in a form the app doesn't show, or after the last form the
		/// app shows for one address. The page stays, and offers to continue in the browser.
		/// </summary>
		MoreQuestions,

		/// <summary>
		/// The service marked some of the answers the page shows as wrong. The page stays and shows its texts on the fields.
		/// </summary>
		FieldErrors,

		/// <summary>
		/// The service answered with a status other than 2xx, a redirection among them, without marking any answer the page
		/// shows. The page stays, and offers to try again or to continue in the browser.
		/// </summary>
		Refused,

		/// <summary>
		/// No answer came in time, or the service could not be reached. The page stays, and offers to try again or to
		/// continue in the browser.
		/// </summary>
		Failed,

		/// <summary>
		/// The user left the page while the answers were sent.
		/// </summary>
		Cancelled
	}
}
