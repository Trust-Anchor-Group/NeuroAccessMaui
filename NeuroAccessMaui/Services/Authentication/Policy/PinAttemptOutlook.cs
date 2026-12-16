using System;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// What more wrong PINs lead to, if the user keeps trying now: how many more the app accepts before it locks, and when that
	/// lock ends.
	/// </summary>
	/// <param name="IsLocked">If the app is locked already. <paramref name="LockEnd"/> then says when the lock ends.</param>
	/// <param name="TriesLeft">Wrong PINs the user can still enter now before the app locks. Zero when locked.</param>
	/// <param name="LockEnd">When the coming or current lock ends, in UTC, or null when it is for good.</param>
	public readonly record struct PinAttemptOutlook(bool IsLocked, int TriesLeft, DateTime? LockEnd);
}
