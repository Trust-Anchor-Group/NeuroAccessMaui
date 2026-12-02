using System;

namespace NeuroAccessMaui.Services.Storage
{
	/// <summary>
	/// Decides when the database is repaired at startup, from a small note the app keeps beside the database.
	/// </summary>
	/// <remarks>
	/// The database is only stopped when the process ends in an orderly way, which a phone rarely lets an app do, so the
	/// database's own start and stop times would ask for a full repair at almost every start. Instead, the app notes that the
	/// database is open when it comes to the foreground, and that it is closed when everything has been saved as the app goes
	/// to the background or shuts down. A start that finds the note open follows a crash or a kill while the app was in use,
	/// and repairs every collection. A collection found damaged during a session keeps the note open, so the next start
	/// repairs it. A process started only for a push leaves the note as it was.
	/// The class holds no state and has no platform code, so it can be unit tested.
	/// </remarks>
	public static class StorageSessionRules
	{
		/// <summary>
		/// The note written while the app uses the database.
		/// </summary>
		public const string OpenNote = "Open";

		/// <summary>
		/// The note written once everything has been saved and nothing was found damaged.
		/// </summary>
		public const string ClosedNote = "Closed";

		/// <summary>
		/// Chooses how the database is checked at startup.
		/// </summary>
		/// <param name="Note">The note the app kept, or null when there is none.</param>
		/// <returns>The check. A note that cannot be understood counts as open.</returns>
		public static StorageRepair ChooseRepair(string? Note)
		{
			if (Note is null)
				return StorageRepair.AskDatabase;

			return string.Equals(Note.Trim(), ClosedNote, StringComparison.Ordinal) ? StorageRepair.None : StorageRepair.Full;
		}

		/// <summary>
		/// Gets if the note may say closed after everything was saved.
		/// </summary>
		/// <param name="DamagedCollections">The number of collections the database has found damaged and not repaired yet.</param>
		/// <returns>If the database is consistent as far as the app knows.</returns>
		public static bool MayClose(int DamagedCollections)
		{
			return DamagedCollections == 0;
		}
	}
}
