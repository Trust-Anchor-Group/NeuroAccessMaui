using System;
using System.Collections.Generic;
using System.Linq;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Decides, before a new application for a Personal ID is sent, if the user already has one that waits for review on the
	/// server. A second one is never sent: the one that waits is shown instead, and taken into the profile when the profile
	/// does not hold it.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Identities the app has withdrawn but could not yet obsolete on the server, the ID in use, and the reserved preview the
	/// new application completes do not count. Identifiers are compared without their domain and without regard to case, as
	/// the list of withdrawn applications stores them.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycPendingApplications
	{
		/// <summary>
		/// Checks the user's own applications on the server.
		/// </summary>
		/// <param name="OnServer">The user's own identities, as the server lists them.</param>
		/// <param name="Excluded">Identities that do not count: withdrawn applications the server has not obsoleted yet, the
		/// ID in use, the reserved preview that the new application completes, and an application that is being replaced.</param>
		/// <param name="TrackedApplicationId">The identifier of the application the profile holds, if any.</param>
		/// <returns>Send the new application, or show the one that waits.</returns>
		public static KycSendCheck Check(IEnumerable<KycServerApplication> OnServer, IEnumerable<string?> Excluded, string? TrackedApplicationId)
		{
			HashSet<string> Skipped = new HashSet<string>(
				Excluded.Where(Id => !string.IsNullOrWhiteSpace(Id)).Select(Id => LocalPartOf(Id!)),
				StringComparer.OrdinalIgnoreCase);

			List<KycServerApplication> Waiting = OnServer
				.Where(Application => Application is not null &&
					Application.IsPending &&
					!string.IsNullOrWhiteSpace(Application.Id) &&
					!Skipped.Contains(LocalPartOf(Application.Id)))
				.ToList();

			if (Waiting.Count == 0)
				return KycSendCheck.Send;

			KycServerApplication? Tracked = string.IsNullOrWhiteSpace(TrackedApplicationId)
				? null
				: Waiting.FirstOrDefault(Application => SameIdentity(Application.Id, TrackedApplicationId));
			if (Tracked is not null)
				return new KycSendCheck(KycSendCheckKind.ShowTracked, Tracked.Id);

			KycServerApplication Newest = Waiting.OrderByDescending(Application => Application.Created).First();
			return new KycSendCheck(KycSendCheckKind.Adopt, Newest.Id);
		}

		/// <summary>
		/// Gets if two identity identifiers name the same identity, without their domain and without regard to case.
		/// </summary>
		/// <param name="First">An identifier.</param>
		/// <param name="Second">Another identifier.</param>
		/// <returns>If both are given and name the same identity.</returns>
		public static bool SameIdentity(string? First, string? Second)
		{
			if (string.IsNullOrWhiteSpace(First) || string.IsNullOrWhiteSpace(Second))
				return false;

			return string.Equals(LocalPartOf(First), LocalPartOf(Second), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets an identity identifier without its domain.
		/// </summary>
		/// <param name="IdentityId">The identifier, such as <c>2f1c@legal.example.org</c>.</param>
		/// <returns>The part before the domain.</returns>
		private static string LocalPartOf(string IdentityId)
		{
			string Clean = IdentityId.Trim();
			int At = Clean.IndexOf('@');
			return At >= 0 ? Clean[..At] : Clean;
		}
	}
}
