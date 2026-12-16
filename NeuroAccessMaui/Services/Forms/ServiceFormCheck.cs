namespace NeuroAccessMaui.Services.Forms
{
	/// <summary>
	/// What the check of a review service's web answer found: a form the app can show, or why not. See
	/// <see cref="ServiceFormRules"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ServiceFormCheck
	{
		/// <summary>
		/// A form the app can show.
		/// </summary>
		Form,

		/// <summary>
		/// The address is not an <c>https</c> address with a host, so it is not asked for a form.
		/// </summary>
		NotHttps,

		/// <summary>
		/// The server answered with a status other than 2xx, such as a redirection or 406 Not Acceptable.
		/// </summary>
		NotSuccess,

		/// <summary>
		/// The answer is not of the media type <see cref="ServiceFormLimits.MediaType"/>.
		/// </summary>
		NotXmpp,

		/// <summary>
		/// The answer is larger than <see cref="ServiceFormLimits.MaxBodyBytes"/>, or says it is.
		/// </summary>
		TooLarge,

		/// <summary>
		/// The answer is not valid UTF-8.
		/// </summary>
		NotUtf8,

		/// <summary>
		/// The answer is empty, not well-formed XML, or has a document type.
		/// </summary>
		Malformed,

		/// <summary>
		/// The answer is past one of the limits of its structure: depth, elements, fields, options, values in a field, or the
		/// length of the text of an element or of an attribute.
		/// </summary>
		TooComplex,

		/// <summary>
		/// The answer is not a form to fill in: its root is not an <c>x</c> element of <c>jabber:x:data</c> with the type
		/// <c>form</c>, or two fields share a name.
		/// </summary>
		NotForm,

		/// <summary>
		/// The form has fields that send each change to the server as it is made, which only works over the chat network.
		/// </summary>
		PostBack,

		/// <summary>
		/// The form has media other than images carried in the form within the limits. Media elsewhere is never fetched.
		/// </summary>
		Media,

		/// <summary>
		/// A pattern a field's value must match is too long, doesn't compile, or took too long on a test, the tests of the
		/// form's patterns didn't end within <see cref="ServiceFormLimits.PatternBudget"/>, or the form has too many patterns.
		/// </summary>
		UnsafePattern,

		/// <summary>
		/// A field checks its values in more than one <c>validate</c> element, or with list ranges inside each other, which
		/// the form page can't run with its own time limit.
		/// </summary>
		UnsupportedValidation,

		/// <summary>
		/// The form carries records, in <c>reported</c> or <c>item</c> elements, which the form page doesn't show.
		/// </summary>
		Records,

		/// <summary>
		/// The server did not answer in time, or its answer could not be checked in time.
		/// </summary>
		Timeout,

		/// <summary>
		/// The server could not be reached, or the connection broke.
		/// </summary>
		NetworkError,

		/// <summary>
		/// The user left before the answer came or was checked, or the check was stopped.
		/// </summary>
		Cancelled
	}
}
