using System;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// When the user's phone number and email address were last confirmed with codes, and which number and address they were.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Phone">The phone number that was confirmed, in international form, or an empty string.</param>
	/// <param name="EMail">The email address that was confirmed, or an empty string.</param>
	/// <param name="ConfirmedUtc">When they were confirmed, in UTC. When the two were confirmed at different times, the earlier
	/// of the two.</param>
	public sealed record KycContactConfirmation(string Phone, string EMail, DateTime ConfirmedUtc);
}
