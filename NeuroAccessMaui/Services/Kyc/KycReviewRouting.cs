using System;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Decides what a review message from the server is: the automatic result of an application, or the answer of a review
	/// service. Both come as the same kind of message, naming the application, so the app tells them apart by who sends it
	/// and by what it already knows.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The provider's legal component checks an application automatically once, when it is sent, and sends the result from
	/// its own address. A review service answers from the address that holds its legal ID, and is offered only after that
	/// result has come. So:
	/// </para>
	/// <list type="bullet">
	/// <item><description>A message that names no application is dropped.</description></item>
	/// <item><description>A message from the service that works on the application, once the automatic result is stored, is
	/// the service's answer. It never replaces the automatic result.</description></item>
	/// <item><description>Anything else must come from the legal component. <c>UnableReview</c> is only ever a service's
	/// answer, and a message about an application that already has a review stored, or whose service has been used, is not a
	/// new automatic result. A first automatic result about an application the app has not recorded yet is held, since it can
	/// come before the app records the sending.</description></item>
	/// </list>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycReviewRouting
	{
		/// <summary>
		/// The code a review service's answer has when it could not confirm the user.
		/// </summary>
		public const string UnableReviewCode = "UnableReview";

		/// <summary>
		/// Decides what a review message is.
		/// </summary>
		/// <param name="Facts">What the app knows about the message.</param>
		/// <returns>What the message is.</returns>
		public static KycReviewRoute Route(KycReviewFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			if (string.IsNullOrWhiteSpace(Facts.ApplicationId))
				return KycReviewRoute.Ignored;

			if (Facts.FromWaitingService && Facts.HasStoredReview)
				return KycReviewRoute.ServiceResult;

			if (!Facts.FromLegalComponent ||
				string.Equals(Facts.Code?.Trim(), UnableReviewCode, StringComparison.OrdinalIgnoreCase) ||
				Facts.HasStoredReview ||
				Facts.ServiceWasUsed)
			{
				return KycReviewRoute.Ignored;
			}

			return Facts.HasReference ? KycReviewRoute.AutomaticResult : KycReviewRoute.Held;
		}
	}
}
