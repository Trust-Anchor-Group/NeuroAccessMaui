using System.Runtime.CompilerServices;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UnitTests.Localization;

/// <summary>
/// Checks the weak set the app's localized texts sign up in for language changes: it lists the texts in use, and doesn't
/// keep texts alive that nothing else uses, so a screen's texts are released with the screen.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class WeakListenersTests
{
	/// <summary>Lists a listener that was added.</summary>
	[TestMethod]
	public void Test_01_Add_ListenerListed()
	{
		WeakListeners<object> Listeners = new();
		object Listener = new();

		Listeners.Add(Listener);

		CollectionAssert.AreEqual(new[] { Listener }, Listeners.Snapshot().ToArray());
		GC.KeepAlive(Listener);
	}

	/// <summary>Lists a listener added twice only once.</summary>
	[TestMethod]
	public void Test_02_AddTwice_ListedOnce()
	{
		WeakListeners<object> Listeners = new();
		object Listener = new();

		Listeners.Add(Listener);
		Listeners.Add(Listener);

		Assert.AreEqual(1, Listeners.Snapshot().Count);
		GC.KeepAlive(Listener);
	}

	/// <summary>Stops listing a listener that was removed, and says if it was there.</summary>
	[TestMethod]
	public void Test_03_Remove_NotListed()
	{
		WeakListeners<object> Listeners = new();
		object Kept = new();
		object Removed = new();

		Listeners.Add(Kept);
		Listeners.Add(Removed);

		Assert.IsTrue(Listeners.Remove(Removed));
		Assert.IsFalse(Listeners.Remove(Removed));
		CollectionAssert.AreEqual(new[] { Kept }, Listeners.Snapshot().ToArray());
		GC.KeepAlive(Kept);
	}

	/// <summary>Doesn't keep listeners alive: those nothing else uses are collected and no longer listed.</summary>
	[TestMethod]
	public void Test_04_UnusedListeners_Collected()
	{
		WeakListeners<object> Listeners = new();
		object Kept = new();

		Listeners.Add(Kept);
		WeakReference[] Dropped = AddUnreferenced(Listeners, 1000);

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		Assert.IsTrue(Dropped.All(Reference => !Reference.IsAlive));
		CollectionAssert.AreEqual(new[] { Kept }, Listeners.Snapshot().ToArray());
		GC.KeepAlive(Kept);
	}

	/// <summary>Gives a list that stays the same when listeners are added while it is read.</summary>
	[TestMethod]
	public void Test_05_Snapshot_UnchangedByLaterAdds()
	{
		WeakListeners<object> Listeners = new();
		object First = new();
		object Second = new();

		Listeners.Add(First);
		IReadOnlyList<object> Snapshot = Listeners.Snapshot();
		Listeners.Add(Second);

		Assert.AreEqual(1, Snapshot.Count);
		Assert.AreEqual(2, Listeners.Snapshot().Count);
		GC.KeepAlive(First);
		GC.KeepAlive(Second);
	}

	/// <summary>
	/// Adds listeners that nothing else refers to, in a method of its own so no local variable keeps them alive.
	/// </summary>
	/// <param name="Listeners">The set.</param>
	/// <param name="Count">How many to add.</param>
	/// <returns>Weak references to the added listeners.</returns>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference[] AddUnreferenced(WeakListeners<object> Listeners, int Count)
	{
		WeakReference[] References = new WeakReference[Count];

		for (int i = 0; i < Count; i++)
		{
			object Listener = new();
			Listeners.Add(Listener);
			References[i] = new WeakReference(Listener);
		}

		return References;
	}
}
