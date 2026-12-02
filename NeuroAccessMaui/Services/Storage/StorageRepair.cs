namespace NeuroAccessMaui.Services.Storage
{
	/// <summary>
	/// How the database is checked for damage when the app starts, see <see cref="StorageSessionRules"/>.
	/// </summary>
	public enum StorageRepair
	{
		/// <summary>
		/// The app left the database in a consistent state last time, so nothing is checked.
		/// </summary>
		None,

		/// <summary>
		/// The app stopped while it was using the database, so every collection is checked and repaired.
		/// </summary>
		Full,

		/// <summary>
		/// The app has not recorded its use of the database yet, as after an update from an earlier version or a fresh install.
		/// The database's own start and stop times decide, as in earlier versions.
		/// </summary>
		AskDatabase
	}
}
