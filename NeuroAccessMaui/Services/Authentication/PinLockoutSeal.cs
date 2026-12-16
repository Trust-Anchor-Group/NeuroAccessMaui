using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.Services.Tag;
using Waher.Persistence;

namespace NeuroAccessMaui.Services.Authentication
{
	/// <summary>
	/// Keeps what the authentication service needs apart from its records in the app's database, in the phone's secure
	/// storage (the Android Keystore on Android, and the Keychain on iOS): the key that seals the records, the note of the last
	/// sealed record of wrong PINs, and the binding of fingerprint or face checks to the phone's fingerprints and faces.
	/// </summary>
	/// <remarks>
	/// The key is read once per process and then kept in memory, so a read that fails now and then, or an Android secure
	/// storage that drops a value it cannot decrypt, cannot make the records unreadable later in the same run.
	/// </remarks>
	internal sealed class PinLockoutSeal : IPinLockoutSeal
	{
		private const string keyName = "PinLockoutSealKey";
		private const string noteName = "PinLockoutSealNote";
		private const string bindingName = "BiometricBindingNote";

		/// <summary>
		/// Lets one call at a time read or make the key, so two callers never store different keys. It is shared by every
		/// instance, because they all use the same key in the secure storage.
		/// </summary>
		private static readonly SemaphoreSlim keyLock = new(1, 1);

		/// <summary>
		/// The key, once read or made in this process.
		/// </summary>
		private static byte[]? key;

		/// <summary>
		/// If the secure storage has been read for the key in this process, also when it held none.
		/// </summary>
		private static bool isKeyRead;

		/// <summary>
		/// The id of the stored profile, once there is one. It does not change while the app runs.
		/// </summary>
		private string? profileId;

		/// <inheritdoc/>
		public async Task<byte[]?> LoadKeyAsync()
		{
			byte[]? Known = key;
			if (Known is not null)
				return Known;

			await keyLock.WaitAsync();
			try
			{
				return await LoadKeyLockedAsync();
			}
			finally
			{
				keyLock.Release();
			}
		}

		/// <inheritdoc/>
		public async Task<byte[]> GetOrCreateKeyAsync()
		{
			byte[]? Known = key;
			if (Known is not null)
				return Known;

			await keyLock.WaitAsync();
			try
			{
				byte[]? Stored = await LoadKeyLockedAsync();
				if (Stored is not null)
					return Stored;

				byte[] Created = RecordSeal.CreateKey();
				await SecureStorage.Default.SetAsync(keyName, Convert.ToBase64String(Created));
				key = Created;

				return Created;
			}
			finally
			{
				keyLock.Release();
			}
		}

		/// <inheritdoc/>
		public Task<string?> LoadNoteAsync()
		{
			return SecureStorage.Default.GetAsync(noteName);
		}

		/// <inheritdoc/>
		public Task SaveNoteAsync(string Note)
		{
			return SecureStorage.Default.SetAsync(noteName, Note);
		}

		/// <inheritdoc/>
		public async Task<string?> GetProfileIdAsync()
		{
			if (this.profileId is not null)
				return this.profileId;

			// The same record the app loads the profile from: the first one stored.
			IEnumerable<TagConfiguration?> Configurations = await Database.Find<TagConfiguration>(0, 1);

			foreach (TagConfiguration? Configuration in Configurations)
			{
				if (Configuration is null)
					throw new InvalidDataException("The stored profile could not be read.");

				this.profileId = Configuration.ObjectId;
				return this.profileId;
			}

			return null;
		}

		/// <summary>
		/// Reads the note that keeps the binding of fingerprint or face checks, see
		/// <see cref="BiometricBindingPolicy.FormatNote"/>.
		/// </summary>
		/// <returns>The note, or null when no binding was made. A note that cannot be read throws.</returns>
		public Task<string?> LoadBindingNoteAsync()
		{
			return SecureStorage.Default.GetAsync(bindingName);
		}

		/// <summary>
		/// Stores the note that keeps the binding of fingerprint or face checks. A note that cannot be stored throws.
		/// </summary>
		/// <param name="Note">The note.</param>
		/// <returns>A task that completes when the note is stored.</returns>
		public Task SaveBindingNoteAsync(string Note)
		{
			return SecureStorage.Default.SetAsync(bindingName, Note);
		}

		/// <summary>
		/// Reads the key from the secure storage the first time, and from memory after that. The caller holds the key lock.
		/// </summary>
		/// <returns>The key, or null if none has been made. A key that cannot be read throws, and is read again next time.</returns>
		private static async Task<byte[]?> LoadKeyLockedAsync()
		{
			if (key is not null || isKeyRead)
				return key;

			string? Text = await SecureStorage.Default.GetAsync(keyName);
			byte[]? Stored = null;

			if (Text is not null)
			{
				Stored = Convert.FromBase64String(Text);
				if (Stored.Length != RecordSeal.KeySize)
					throw new CryptographicException("The key that seals the PIN lock is damaged.");
			}

			key = Stored;
			isKeyRead = true;

			return Stored;
		}
	}
}
