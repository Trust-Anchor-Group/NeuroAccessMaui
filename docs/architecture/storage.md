# Local storage

The app keeps its data on the device in four places:

| Store | What goes there | How to use it |
| --- | --- | --- |
| Encrypted object database | The profile, contacts, contract references, notifications, chat messages, KYC references, cache indexes and the persisted event log | Waher's static `Database` class, or `ServiceRef.StorageService` |
| Settings | Key and value pairs such as UI state | `ServiceRef.SettingsService`, backed by Waher `RuntimeSettings` in the same database |
| `SecureStorage` | The keys that encrypt the database files | `CryptoService` only |
| `Preferences` | The selected language, which is needed before the database is open | Only for values that must be read before core initialization |

## The object database

[`StorageService`](../../NeuroAccessMaui/Services/Storage/StorageService.cs) creates a Waher `FilesProvider` in the `Data` folder under the app's application data folder and registers it as `Database.Provider`. Each database file is encrypted with its own key and IV, which `CryptoService.GetCustomKeyAsync` creates on first use and keeps in the platform's secure storage. `StorageService` also registers a persisted event log that keeps 90 days of log events. On Windows debug builds, the `NEUROACCESS_DATA_PROFILE` environment variable is appended to the folder name, so you can keep several profiles side by side.

Keys are only created for files that did not exist when storage started. If the keys for existing files are gone, for example after the data folder was copied to another device, opening those files fails with a `CryptographicException`. When that happens during core initialization, the app shows the bootstrap error page.

Storage is ready once core initialization has finished. Code that can run earlier must await `App.WaitForCoreAsync()` first.

A persisted class needs a collection name and an object ID. [`ContactInfo`](../../NeuroAccessMaui/Services/Contacts/ContactInfo.cs) and [`NfcTagReference`](../../NeuroAccessMaui/Services/Nfc/NfcTagReference.cs) are good models:

```csharp
using Waher.Persistence.Attributes;

namespace NeuroAccessMaui.Services.Bookmarks
{
	/// <summary>
	/// A link the user has saved for later.
	/// </summary>
	[CollectionName("Bookmarks")]
	[TypeName(TypeNameSerialization.None)]
	[Index("Url")]
	public sealed class Bookmark
	{
		/// <summary>
		/// Primary key, assigned by the database when the object is inserted.
		/// </summary>
		[ObjectId]
		public string? ObjectId { get; set; }

		/// <summary>
		/// The saved link.
		/// </summary>
		[DefaultValueStringEmpty]
		public string Url { get; set; } = string.Empty;
	}
}
```

Read and write it with the static `Database` API and the filter classes in `Waher.Persistence.Filters`:

```csharp
Bookmark? Existing = await Database.FindFirstIgnoreRest<Bookmark>(new FilterFieldEqualTo("Url", Url));
if (Existing is null)
	await ServiceRef.StorageService.Insert(new Bookmark() { Url = Url });
```

`StorageService.Insert` and `Update` flush the database after writing. `Database.Insert`, `Update` and `Delete` do not, which is fine for frequent writes that can wait for the next flush.

Some things to keep in mind:

- `[TypeName(TypeNameSerialization.None)]` stores objects without their .NET type name. Without it the full type name is stored, and renaming or moving the class can make existing records unreadable. [`TagConfiguration`](../../NeuroAccessMaui/Services/Tag/TagConfiguration.cs) keeps an old namespace for that reason.
- Add an `[Index]` for every field combination you search or sort on.
- `[DefaultValue...]` attributes keep default values out of the stored objects.
- The type must be in an assembly that the type inventory knows (see [Waher type inventory](../services.md#waher-type-inventory)). Types in the app assembly always are.

The `Waher.Persistence` sources in the [IoTGateway repository](https://github.com/PeterWaher/IoTGateway) document the full set of queries, filters and attributes.

## The profile

The user profile, `ITagProfile`, is persisted as a single `TagConfiguration` record. Core initialization restores it. While a session is active, `App` saves it about a second after the first change (`Constants.Intervals.AutoSave`), with a 30 second timer as a safety net (`Constants.Intervals.AutoSaveFallback`), and it saves again when the session stops. Call `ForceSaveAsync()` on `App.Current` when a change must be on disk at once. [Services](../services.md#tagprofile) describes what the profile holds.

## File caches

`AttachmentCacheService` and `InternetCacheService` store cached content in the encrypted database in the `FileCache` collection. They migrate older files from `FileSystem.CacheDirectory` during startup and on access.

## What Free up space removes

[FreeSpaceRules](../../NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpaceRules.cs) separates downloadable files from records the app needs to keep. Removing downloaded pictures and attachments leaves the ID, applications, chats and contracts in place. The app can fetch images again when needed.

Use the [settings tests](../../tests/NeuroAccessMaui.UnitTests/Settings/FreeSpaceRulesTests.cs) to check which files qualify. To test a first launch without changing your own data, use a [second Windows profile](../getting-started.md#windows).

---

[All documentation](../README.md)
