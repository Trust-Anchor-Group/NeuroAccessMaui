using System;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// What the app decides about the phone number and the email address an application for an ID sends, right before it is
	/// sent (<see cref="KycContactRules.Check"/>).
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="NeedsCodes">If both are confirmed with fresh codes before the application is sent.</param>
	/// <param name="LastConfirmedUtc">When they were last confirmed, in UTC, or null when that is not known.</param>
	public sealed record KycContactCheck(bool NeedsCodes, DateTime? LastConfirmedUtc)
	{
		/// <summary>
		/// The application is sent without codes, and nothing is known about when the phone number and email address were
		/// confirmed.
		/// </summary>
		public static readonly KycContactCheck None = new(false, null);
	}
}
