namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// Whether the user's ID lets the general scanner open codes that need an approved ID, and if not, why.
	/// </summary>
	public enum ScanIdStatus
	{
		/// <summary>
		/// The user has an approved ID with personal details, so every code opens.
		/// </summary>
		Valid,

		/// <summary>
		/// The user has no approved ID with personal details yet, or only a basic one.
		/// </summary>
		Missing,

		/// <summary>
		/// The user has applied for an ID, and it is being checked.
		/// </summary>
		BeingChecked,

		/// <summary>
		/// The user's ID was valid, but its end date has passed.
		/// </summary>
		Expired
	}
}
