using Waher.Persistence;
using Waher.Persistence.Serialization;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Storage
{
	/// <summary>
	/// Wraps the <see cref="Database"/> for easy access to persistent encrypted storage. Use this for any sensitive data.
	/// </summary>
	[DefaultImplementation(typeof(StorageService))]
	public interface IStorageService
	{
		/// <summary>
		/// Folder for database.
		/// </summary>
		string DataFolder { get; }

        /// <summary>Checks whether the actual data directory contains existing files.</summary>
        /// <returns>Whether any files exist; access and enumeration errors propagate.</returns>
        bool HasExistingData();

		#region LifeCycle management

		/// <summary>
		/// Starts or joins the retained persistent-storage initialization attempt.
		/// </summary>
		/// <param name="cancellationToken">Cancels only this caller's wait; shared initialization continues.</param>
		Task Init(CancellationToken? cancellationToken);

		/// <summary>
		/// Waits for initialization of the storage service to be completed.
		/// </summary>
		/// <returns>Successful completion, or the original initialization failure.</returns>
		Task WaitForInitializationAsync();

		/// <summary>
		/// Shuts down this persistent storage instance.
		/// </summary>
		Task Shutdown();

		/// <summary>
		/// Notes that the app is using the database, so a start after a crash or a kill repairs it first. Called when the app
		/// comes to the foreground.
		/// </summary>
		/// <returns>A task that completes when the note is written. A failure is logged, not thrown.</returns>
		Task BeginUseAsync();

		/// <summary>
		/// Saves everything to the database and, unless a collection was found damaged, notes that it was left consistent, so the
		/// next start need not repair it. Called when the app goes to the background.
		/// </summary>
		/// <returns>A task that completes when everything is saved and the note is written. A failure is logged, not thrown.</returns>
		Task EndUseAsync();

		#endregion

		/// <summary>
		/// Inserts an object into the database.
		/// </summary>
		/// <param name="obj">The object to store.</param>
		Task Insert(object obj);

		/// <summary>
		/// Updates an object in the database.
		/// </summary>
		/// <param name="obj">The object to update.</param>
		Task Update(object obj);

		/// <summary>
		/// Returns the first match (if any) of the given type. Deletes the other matching entries.
		/// </summary>
		/// <typeparam name="T">The type of the objects to retrieve.</typeparam>
		Task<T> FindFirstDeleteRest<T>() where T : class;

		/// <summary>
		/// Returns the first match (if any) of the given type. Ignores (leaves) the other matching entries.
		/// </summary>
		/// <typeparam name="T">The type of the objects to retrieve.</typeparam>
		Task<T> FindFirstIgnoreRest<T>() where T : class;

		/// <summary>
		/// Exports the contents of the database to <paramref name="exportOutput"/>.
		/// </summary>
		/// <param name="exportOutput">Receives the contents of the database.</param>
		Task Export(IDatabaseExport exportOutput);

		/// <summary>
		/// Flags the database for repair, so that the next time the app is opened, the database will be repaired.
		/// </summary>
		void FlagForRepair();
	}
}
