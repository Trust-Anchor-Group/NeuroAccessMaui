namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// What the app found when it checked an ID from someone else: if it could establish that the ID is authentic, now or
	/// earlier. An authentic ID can still be in a state that can't be used, such as expired or replaced.
	/// </summary>
	public enum IdCheck
	{
		/// <summary>
		/// The ID's own and its provider's signatures check out now, and its number and chat address are its provider's.
		/// </summary>
		Checked,

		/// <summary>
		/// The app can't check the ID now, for example because it is offline, but it found this very copy authentic before.
		/// </summary>
		CheckedEarlier,

		/// <summary>
		/// The app can't check the ID now, because it is offline or the ID's provider didn't answer, and it hasn't found this
		/// copy authentic before.
		/// </summary>
		CouldNotCheck,

		/// <summary>
		/// The ID's signatures don't check out, or its number or chat address isn't its provider's. It may be forged.
		/// </summary>
		NotAuthentic
	}
}
