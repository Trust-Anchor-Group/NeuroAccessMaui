using System.Runtime.CompilerServices;

namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// A set of listeners that doesn't keep them alive. A listener that nothing else uses any more is dropped by the garbage
	/// collector, without being removed. Adding and removing take the same time however many listeners have come and gone.
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </summary>
	/// <remarks>
	/// Built on <see cref="ConditionalWeakTable{TKey, TValue}"/>, which holds its keys weakly and forgets the dead ones by
	/// itself.
	/// </remarks>
	/// <typeparam name="T">The type of listener.</typeparam>
	public sealed class WeakListeners<T>
		where T : class
	{
		private static readonly object mark = new();
		private readonly ConditionalWeakTable<T, object> listeners = new();

		/// <summary>
		/// Adds a listener. Adding one that is already in the set changes nothing.
		/// </summary>
		/// <param name="Listener">The listener.</param>
		public void Add(T Listener)
		{
			this.listeners.AddOrUpdate(Listener, mark);
		}

		/// <summary>
		/// Removes a listener.
		/// </summary>
		/// <param name="Listener">The listener.</param>
		/// <returns>If the listener was in the set.</returns>
		public bool Remove(T Listener)
		{
			return this.listeners.Remove(Listener);
		}

		/// <summary>
		/// Gets the listeners that are still alive, as a list that stays the same while it is used, even if listeners are
		/// added or removed meanwhile.
		/// </summary>
		/// <returns>The listeners.</returns>
		public IReadOnlyList<T> Snapshot()
		{
			List<T> Result = new();

			foreach (KeyValuePair<T, object> Pair in this.listeners)
				Result.Add(Pair.Key);

			return Result;
		}
	}
}
