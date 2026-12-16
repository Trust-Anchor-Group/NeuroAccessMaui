namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// An error that a review of an application reported.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. It is stored with <see cref="ApplicationReview"/>.
	/// </remarks>
	public sealed class ApplicationReviewError
	{
		/// <summary>
		/// The type of an error that the user caused, which turns the application down.
		/// </summary>
		public const string ClientType = "Client";

		/// <summary>
		/// Initializes a new instance of the <see cref="ApplicationReviewError"/> class.
		/// </summary>
		public ApplicationReviewError()
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="ApplicationReviewError"/> class.
		/// </summary>
		/// <param name="Type">Who caused the error: <c>Client</c>, <c>Server</c> or <c>Service</c>.</param>
		/// <param name="Message">The error, in words.</param>
		/// <param name="Code">Machine readable code of the error, if provided.</param>
		/// <param name="Service">The service that reported the error, if provided.</param>
		/// <param name="Language">Language code of the message, if provided.</param>
		public ApplicationReviewError(string Type, string Message, string? Code, string? Service, string? Language)
		{
			this.Type = Type;
			this.Message = Message;
			this.Code = Code;
			this.Service = Service;
			this.Language = Language;
		}

		/// <summary>
		/// Who caused the error: <c>Client</c>, <c>Server</c> or <c>Service</c>.
		/// </summary>
		public string Type { get; set; } = string.Empty;

		/// <summary>
		/// The error, in words.
		/// </summary>
		public string Message { get; set; } = string.Empty;

		/// <summary>
		/// Machine readable code of the error, if provided.
		/// </summary>
		public string? Code { get; set; }

		/// <summary>
		/// The service that reported the error, if provided.
		/// </summary>
		public string? Service { get; set; }

		/// <summary>
		/// Language code of the message, if provided.
		/// </summary>
		public string? Language { get; set; }
	}
}
