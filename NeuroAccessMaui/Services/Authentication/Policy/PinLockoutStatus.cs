using System;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Whether the app is locked after wrong PINs, and until when.
	/// </summary>
	/// <param name="IsLocked">If no PIN may be entered now.</param>
	/// <param name="IsBlockedForever">If the lock is for good. Only a reset after a strong fingerprint or face check ends it.</param>
	/// <param name="LockedUntil">When a timed lock ends, in UTC, or null when not locked, locked for good, or when the end is
	/// not known.</param>
	/// <param name="IsUnreadable">If the stored record of wrong PINs could not be read, parsed or verified. The app then counts
	/// as locked until the record can be read again.</param>
	public readonly record struct PinLockoutStatus(bool IsLocked, bool IsBlockedForever, DateTime? LockedUntil, bool IsUnreadable = false)
	{
		/// <summary>
		/// Not locked: a PIN may be entered now.
		/// </summary>
		public static PinLockoutStatus NotLocked => new(false, false, null);

		/// <summary>
		/// Locked for good.
		/// </summary>
		public static PinLockoutStatus Forever => new(true, true, null);

		/// <summary>
		/// Locked because the stored record of wrong PINs cannot be read, until it can be read again.
		/// </summary>
		public static PinLockoutStatus Unreadable => new(true, false, null, true);

		/// <summary>
		/// Locked until a time.
		/// </summary>
		/// <param name="End">When the lock ends, in UTC.</param>
		/// <returns>The status.</returns>
		public static PinLockoutStatus Until(DateTime End) => new(true, false, End);
	}
}
