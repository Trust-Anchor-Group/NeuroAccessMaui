using System.Globalization;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// What the app knows about a sent application for a Personal ID, from which <see cref="KycApplicationNews"/> writes the
	/// one line of news on the application card on Home. Every value comes from the app's own record of the application;
	/// a value that is not known is left empty, and the line leaves it out.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycApplicationNewsFacts
	{
		/// <summary>
		/// Where the application is.
		/// </summary>
		public KycApplicationPhase Phase { get; init; }

		/// <summary>
		/// When the application was sent, in words, such as "today at 18:20", or null when it is not known.
		/// </summary>
		public string? SentText { get; init; }

		/// <summary>
		/// The name of the ID provider that checks the application, as the app shows it for the application, or null when it
		/// is not known.
		/// </summary>
		/// <remarks>
		/// No line names the provider: <see cref="KycApplicationNews"/> says the application is checked automatically, and
		/// that an operator reviews what the automatic check left open, without naming who.
		/// </remarks>
		public string? ProviderName { get; init; }

		/// <summary>
		/// The name of the review service that works on the application now, or null when none does.
		/// </summary>
		public string? ServiceName { get; init; }

		/// <summary>
		/// The names of the people the user asked who have confirmed the details, in the order they were asked.
		/// </summary>
		public IReadOnlyList<string> ConfirmedPeople { get; init; } = Array.Empty<string>();

		/// <summary>
		/// The names of the people the user asked who have not answered yet, in the order they were asked.
		/// </summary>
		public IReadOnlyList<string> PendingPeople { get; init; } = Array.Empty<string>();

		/// <summary>
		/// The details and photos the automatic check left open, by the names the app shows for them elsewhere, in the order
		/// the review lists them.
		/// </summary>
		public IReadOnlyList<string> OpenDetails { get; init; } = Array.Empty<string>();

		/// <summary>
		/// If the provider offers ways for the user to have the open details confirmed sooner: people who know the user, or
		/// review services.
		/// </summary>
		public bool CanSpeedUp { get; init; }

		/// <summary>
		/// How many people have confirmed the application, as the server counts them.
		/// </summary>
		public int ConfirmedCount { get; init; }

		/// <summary>
		/// The reviewer's reason for asking for changes, as the app shows it (<see cref="KycApplicationNews.ReasonOf"/>), or
		/// null when the review gives none.
		/// </summary>
		public string? Reason { get; init; }

		/// <summary>
		/// The culture of the app's texts, which decides how the names of details are written inside a sentence.
		/// </summary>
		public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;
	}
}
