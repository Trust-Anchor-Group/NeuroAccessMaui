using System;
using System.Collections.Generic;
using System.Linq;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Remembers the applications the user withdrew on this phone, so the server's update that ends them is not taken for news:
	/// no "rejected" message and no stored notification for the user's own act.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The server turns an application that waits for review into a rejected one when the user obsoletes it, and sends that
	/// update before it answers the request, so the update can arrive while the withdrawal still runs. Only an update that
	/// ends the application (rejected or obsoleted), for an application withdrawn here within <see cref="Lifetime"/>, counts
	/// as the user's own. A rejection by the provider of any other application still shows.
	/// </para>
	/// <para>
	/// Identifiers are compared without their domain and without regard to case. Plain .NET without MAUI, so unit tests can
	/// link it. Safe to use from several threads.
	/// </para>
	/// </remarks>
	public sealed class KycUserWithdrawals
	{
		/// <summary>
		/// How long a withdrawal is remembered. The server's update follows within seconds.
		/// </summary>
		public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

		private readonly object synch = new object();
		private readonly Dictionary<string, DateTime> withdrawn = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
		private readonly Action<string>? ended;

		/// <summary>
		/// Initializes a new instance of the <see cref="KycUserWithdrawals"/> class.
		/// </summary>
		public KycUserWithdrawals()
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="KycUserWithdrawals"/> class, which also tells when the server has
		/// ended an application the user withdrew here, so the withdrawal can be remembered for longer, such as for the list of
		/// the user's applications. A withdrawal that fails is never told.
		/// </summary>
		/// <param name="Ended">Called with the application's identifier when the server's update that ends an application the
		/// user withdrew here is seen.</param>
		public KycUserWithdrawals(Action<string>? Ended)
		{
			this.ended = Ended;
		}

		/// <summary>
		/// Remembers that the user is withdrawing an application on this phone. Call it before the request is sent, since the
		/// server's update can arrive before its answer.
		/// </summary>
		/// <param name="IdentityId">The application's identifier.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		public void Record(string? IdentityId, DateTime NowUtc)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return;

			lock (this.synch)
			{
				this.Prune(NowUtc);
				this.withdrawn[LocalPartOf(IdentityId)] = NowUtc;
			}
		}

		/// <summary>
		/// Gets if an update of an application comes from the user's own withdrawal on this phone.
		/// </summary>
		/// <param name="IdentityId">The application's identifier.</param>
		/// <param name="EndsApplication">If the update ends the application: it is rejected or obsoleted.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If the update is the user's own withdrawal.</returns>
		public bool IsUserWithdrawal(string? IdentityId, bool EndsApplication, DateTime NowUtc)
		{
			if (!EndsApplication || string.IsNullOrWhiteSpace(IdentityId))
				return false;

			bool Withdrawn;
			lock (this.synch)
			{
				Withdrawn = this.withdrawn.TryGetValue(LocalPartOf(IdentityId), out DateTime When) &&
					NowUtc - When <= Lifetime;
			}

			// The server has ended the application the user withdrew, so the withdrawal succeeded.
			if (Withdrawn)
				this.ended?.Invoke(IdentityId.Trim());

			return Withdrawn;
		}

		/// <summary>
		/// Forgets withdrawals older than <see cref="Lifetime"/>.
		/// </summary>
		/// <param name="NowUtc">The time now, in UTC.</param>
		private void Prune(DateTime NowUtc)
		{
			foreach (string Key in this.withdrawn.Where(Entry => NowUtc - Entry.Value > Lifetime).Select(Entry => Entry.Key).ToList())
				this.withdrawn.Remove(Key);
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
