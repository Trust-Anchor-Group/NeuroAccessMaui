using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NeuroAccessMaui.Services.Identity;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Holds the automatic result of an application that came before the app recorded the application as sent, until the
	/// app records it.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Holding and taking run under one lock. A result is held only after checking, under that lock, that the application is
	/// still not recorded; and the app takes the held result, under that lock, only after it has saved the application as
	/// sent. So a result is either found recorded when it comes, or held before the app looks for it: it is never lost
	/// between the two.
	/// </para>
	/// <para>
	/// At most <see cref="MaxCount"/> results are held, each for at most <see cref="Lifetime"/>; the race lasts seconds. They
	/// are kept in memory only, so a restart in those seconds loses the result: the application then shows as being
	/// checked until the provider decides. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public sealed class KycHeldReviews : IDisposable
	{
		/// <summary>
		/// The most results held at once. The oldest goes first.
		/// </summary>
		public const int MaxCount = 8;

		/// <summary>
		/// How long a result is held.
		/// </summary>
		public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

		private readonly SemaphoreSlim synch = new SemaphoreSlim(1, 1);
		private readonly Dictionary<string, (ApplicationReview Review, DateTime HeldUtc)> held =
			new Dictionary<string, (ApplicationReview Review, DateTime HeldUtc)>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// Gets how many results are held.
		/// </summary>
		public int Count
		{
			get
			{
				lock (this.held)
				{
					return this.held.Count;
				}
			}
		}

		/// <summary>
		/// Holds a result, unless its application is recorded by now.
		/// </summary>
		/// <param name="ApplicationId">The application the result is for.</param>
		/// <param name="Review">The result.</param>
		/// <param name="IsRecordedAsync">Tells if the app has recorded the application as sent.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>True when the result was held; false when the application is recorded, and the caller applies it.</returns>
		public async Task<bool> HoldUnlessRecordedAsync(string ApplicationId, ApplicationReview Review, Func<Task<bool>> IsRecordedAsync,
			DateTime NowUtc)
		{
			await this.synch.WaitAsync().ConfigureAwait(false);
			try
			{
				if (await IsRecordedAsync().ConfigureAwait(false))
					return false;

				lock (this.held)
				{
					this.Prune(NowUtc);

					while (this.held.Count >= MaxCount)
					{
						string Oldest = this.held.OrderBy(Entry => Entry.Value.HeldUtc).First().Key;
						this.held.Remove(Oldest);
					}

					this.held[ApplicationId.Trim()] = (Review, NowUtc);
				}

				return true;
			}
			finally
			{
				this.synch.Release();
			}
		}

		/// <summary>
		/// Takes the result held for an application. Call it after the application is saved as sent.
		/// </summary>
		/// <param name="ApplicationId">The application.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The result, or null when none is held, or it was held too long.</returns>
		public async Task<ApplicationReview?> TakeAsync(string? ApplicationId, DateTime NowUtc)
		{
			if (string.IsNullOrWhiteSpace(ApplicationId))
				return null;

			await this.synch.WaitAsync().ConfigureAwait(false);
			try
			{
				lock (this.held)
				{
					this.Prune(NowUtc);
					return this.held.Remove(ApplicationId.Trim(), out (ApplicationReview Review, DateTime HeldUtc) Entry) ? Entry.Review : null;
				}
			}
			finally
			{
				this.synch.Release();
			}
		}

		/// <inheritdoc/>
		public void Dispose()
		{
			this.synch.Dispose();
		}

		/// <summary>
		/// Lets go of results held longer than <see cref="Lifetime"/>.
		/// </summary>
		/// <param name="NowUtc">The time now, in UTC.</param>
		private void Prune(DateTime NowUtc)
		{
			foreach (string Key in this.held.Where(Entry => NowUtc - Entry.Value.HeldUtc > Lifetime).Select(Entry => Entry.Key).ToList())
				this.held.Remove(Key);
		}
	}
}
