using System.Threading;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Numbers the loads of a page, so the latest load wins: an answer that arrives after a newer load has started is dropped
	/// before it touches anything the page shows or acts on.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Safe to use from several threads.
	/// </remarks>
	public sealed class KycLoadSequence
	{
		private int latest;

		/// <summary>
		/// Starts a load.
		/// </summary>
		/// <returns>The load's number, to check with <see cref="IsLatest"/> before its answer is used.</returns>
		public int Begin()
		{
			return Interlocked.Increment(ref this.latest);
		}

		/// <summary>
		/// Gets if a load is still the latest one, so its answer may be used.
		/// </summary>
		/// <param name="Load">The number <see cref="Begin"/> gave the load.</param>
		/// <returns>If no newer load has started since.</returns>
		public bool IsLatest(int Load)
		{
			return Volatile.Read(ref this.latest) == Load;
		}
	}
}
