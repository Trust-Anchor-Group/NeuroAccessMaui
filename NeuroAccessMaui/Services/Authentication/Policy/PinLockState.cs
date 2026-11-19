namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Whether the user is locked out after too many wrong PINs, and until when, as told to the user.
	/// </summary>
	public enum PinLockState
	{
		/// <summary>
		/// The user may enter the PIN now.
		/// </summary>
		NotLocked,

		/// <summary>
		/// Locked until later today.
		/// </summary>
		LockedUntilLaterToday,

		/// <summary>
		/// Locked until tomorrow.
		/// </summary>
		LockedUntilTomorrow,

		/// <summary>
		/// Locked until a later date.
		/// </summary>
		LockedUntilLaterDate,

		/// <summary>
		/// Locked for good.
		/// </summary>
		LockedForever
	}
}
