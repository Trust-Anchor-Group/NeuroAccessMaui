# Working with services

Start with the [service catalog](reference/services.md) to find which interface owns an operation. For example, a notification row only needs its ID to open a contract. The notification service looks up the record and chooses the route.

## Reaching a service

Follow [NotificationsViewModel](../NeuroAccessMaui/UI/Pages/Notifications/NotificationsViewModel.cs). Its constructor accepts `INotificationServiceV2`. The view model asks the service to open a record by ID and leaves storage and routing to the service.

| Where you are | How to get the service |
| --- | --- |
| A page, view model or service created by the container | Declare a constructor parameter with the interface type. |
| Existing app code using a common service | Use its [ServiceRef](../NeuroAccessMaui/Services/ServiceRef.cs) property, for example `ServiceRef.XmppService`. |
| A caller without constructor injection or a matching property | Resolve the registered interface through `ServiceRef.Provider.GetRequiredService<INotificationServiceV2>()`. |

The container owns these instances. Let it create and dispose them. [Service resolution](#dependency-injection-and-service-resolution) explains what happens when an explicit registration is missing.

## Choose a lifetime

A registered singleton can survive many foreground sessions. Decide separately how long its work should run.

| What the service does | Start | Stop |
| --- | --- | --- |
| Answers a question when called | First resolution | No lifecycle hooks needed |
| Reads local state during startup or background delivery | `InitializeProcessAsync` after its dependencies | `CleanupProcessAsync` |
| Observes XMPP or uses a live session | `ActivateAsync` after the required session services | `CleanupActivationAsync` |

For example, a contract event subscription belongs to a session. If a single event fires twice after resume, check whether `Unload` removed every handler attached by `Load`.

## Adding a service

1. Put the interface and implementation in their own files under [Services](../NeuroAccessMaui/Services). Keep calculations independent of MAUI so [unit tests](../tests/NeuroAccessMaui.UnitTests) can exercise them directly.
2. Register the pair in `PageAppExtension.RegisterTypes`. This is the [existing notification registration](../NeuroAccessMaui/UI/PageAppExtension.cs).

```csharp
Builder.Services.AddSingleton<INotificationServiceV2, NotificationServiceV2>();
```

3. Inject the interface. Add a `ServiceRef` property only when many callers need the same lookup.
4. For work with a start and stop, implement [ILoadableService](../NeuroAccessMaui/Services/ILoadableService.cs). Use [LoadableService](../NeuroAccessMaui/Services/LoadableService.cs) to guard repeated calls. Wire both ends into [App](../NeuroAccessMaui/App.xaml.cs) in the phase you chose. Unload in reverse dependency order.
5. Check cold start, background during startup, resume twice and offline launch. After each resume, one event should produce one response. Add the interface and its role to the catalog.

For a service that only reads the profile, use [TagProfile](#tagprofile) directly. Adding another cache would give you two copies to keep current.

## Loadable services

Services that must start and stop with the app implement [`ILoadableService`](../NeuroAccessMaui/Services/ILoadableService.cs):

| Member | Purpose |
| --- | --- |
| `Load(bool isResuming, CancellationToken cancellationToken)` | Starts the service. `isResuming` is `false` the first time in a process and `true` when a session starts again after the app was in the background. |
| `Unload()` | Stops the service. It must undo `Load`, so that `Load` can run again later. |

### The LoadableService base class

Most loadable services derive from [`LoadableService`](../NeuroAccessMaui/Services/LoadableService.cs). It keeps `IsLoaded`, `IsLoading`, `IsUnloading` and `IsResuming`, and gives you four helpers to call from your overrides:

| Helper | What it does |
| --- | --- |
| `BeginLoad(IsResuming, CancellationToken)` | Returns `false` if the service is already loaded. Otherwise it sets `IsLoading` and `IsResuming`, throws if cancellation was requested, and returns `true`. |
| `EndLoad(bool IsLoaded)` | Sets `IsLoaded` and clears `IsLoading`. Pass `false` when loading failed. |
| `BeginUnload()` | Returns `false` if the service is not loaded. Otherwise it sets `IsUnloading` and returns `true`. |
| `EndUnload()` | Clears `IsLoaded` and `IsUnloading`. |

The default `Load` and `Unload` do nothing, not even update the flags. `LoadableService` has no locking either. `App` never runs two lifecycle transitions at once, but a service that other code can load or call concurrently needs its own guard. `XmppService`, `NotificationService` and `PushNotificationService` use a `SemaphoreSlim` for this.

### When services load

[`App`](../NeuroAccessMaui/App.xaml.cs) loads services in two phases, described in [Startup and lifecycle](architecture/application-lifecycle.md):

| Phase | Services, in load order | Loaded | Unloaded |
| --- | --- | --- | --- |
| Core | `LogService`, then `StorageService.Init` (its own lifecycle, not `ILoadableService`), then `AttachmentCacheService`, `InternetCacheService`, `NotificationService`, `PushNotificationService` | Once per process, always with `isResuming` set to `false` | At termination, in reverse order, followed by the final profile save, `StorageService.Shutdown` and disposing `CryptoService` |
| Session | `NetworkService`, `XmppService`, `ContractOrchestratorService`, `ThingRegistryOrchestratorService`, `NeuroWalletOrchestratorService` | At each activation | In reverse order when the app goes to the background, and at termination. A crash uses `XmppService.UnloadFast` |

Keep the load order in mind when adding dependencies.

- `App.WaitForServicesAsync()`, and with it every page's lifecycle, waits for all session services to load. Keep `Load` short and never wait for the network in it. `XmppService` starts connecting in `Load` but does not wait for the connection.
- Core services must not depend on session services, which load later.
- The activation's cancellation token is cancelled when the app goes to the background before startup has finished. Pass it on to anything slow in `Load`.
- `TagProfile` is not loadable. Core initialization restores it from the database right after storage starts.

`ContractOrchestratorService.Load` shows the usual shape of a session service: it subscribes to `XmppService` events, starts work if the connection is already up, and `Unload` removes every subscription again.

## TagProfile

[`TagProfile`](../NeuroAccessMaui/Services/Tag/TagProfile.cs), reached as `ServiceRef.TagProfile`, is the in-memory profile of the user on this device. It is persisted as a single [`TagConfiguration`](../NeuroAccessMaui/Services/Tag/TagConfiguration.cs) record in the `Configuration` collection.

### What it holds

| Area | Properties |
| --- | --- |
| Onboarding | `Step` (a [`RegistrationStep`](../NeuroAccessMaui/Services/Tag/RegistrationStep.cs)), `InitialDomain`, `InitialApiKey`, `InitialApiSecret`, `InitialDefaultXmppConnectivity`, `SelectedCountry`, `PhoneNumber`, `EMail`, `FirstName`, `LastName`, `FriendlyName`, `Purpose`, `IsTest`, `TestOtpTimestamp` |
| Account | `Domain`, `ApiKey`, `ApiSecret`, `DefaultXmppConnectivity`, `Account`, `XmppPasswordHash`, `XmppPasswordHashMethod` |
| Identity | `LegalIdentity`, `IdentityApplication`, `NrReviews`, `LastIdentityUpdate`, `TrustProviderId` |
| Server components | `LegalJid`, `RegistryJid`, `ProvisioningJid`, `HttpFileUploadJid` and `HttpFileUploadMaxSize`, `LogJid`, `EDalerJid`, `NeuroFeaturesJid`, `PubSubJid`, `SupportsPushNotification` |
| Local security | `LocalPasswordHash`, `HasLocalPassword`, `IsNumericPassword`, `AuthenticationMethod` |
| Preferences and flags | `Theme`, `HasWallet`, `HasThing`, `HasBetaFeatures`, `HasContractReferences`, `HasContractTemplateReferences`, `HasContractTokenCreationTemplatesReferences`, `LastEDalerBalanceDecimal`, `LastEDalerBalanceUpdate`, `LastEDalerBalanceAccount`, `LastEDalerBalanceCurrency`, `LastEDalerBalanceReserved`, `LastEDalerBalanceTimestamp`, `IsMerchant` |

Most setters are private. Change the profile through its methods, such as `SetDomain`, `SetAccount`, `SetLegalIdentity`, `SetIdentityApplication`, `SetPurpose`, `GoToStep` or `ClearAll`, so that related fields change together.

### Questions it answers

| Method | Returns `true` when |
| --- | --- |
| `IsComplete()` | The profile has a legal identity and a local password. The loading page uses this to choose between onboarding and the main page. |
| `IsCompleteOrWaitingForValidation()` | The step is at least `CreateAccount`, or the legal identity has been created and waits for approval. |
| `ShouldCreateClient()` | There is enough account information for `XmppService` to create an XMPP client. |
| `NeedsUpdating()`, `LegalIdentityNeedsUpdating()`, `LegalIdentityNeedsRefreshing()` | Server components or the legal identity should be fetched again. |

It also hashes and scores passwords (`ComputePasswordHash`, `ValidatePasswordStrength`, `CalculatePasswordScore`).

### Events

| Event | Raised |
| --- | --- |
| `StepChanged` | When `Step` changes, unless the change suppresses it. |
| `Changed` | For each property that changes, with the property name, on the thread that changed it. |
| `OnPropertiesChanged` | After the profile has been saved, when `IsDirty` is reset. Not on each change. |

`StepChanged` and `Changed` keep only weak references to their handlers. Subscribe with a method on an object that stays alive, not with a lambda that nothing else references, or the handler can be collected and stop firing. Marshal to the main thread before touching bound properties.

### Saving

Every change sets `IsDirty`. While a session is active, `App` saves the profile shortly after the first change and on a slow timer as a safety net, and it always saves when the session stops. To save at once, call `ForceSaveAsync()` on `App.Current`. Details are in [Local storage](architecture/storage.md#the-profile).

## Dependency injection and service resolution

### Registration

Everything the app creates through dependency injection is registered on MAUI's service collection while the app is built:

| Where | What it registers |
| --- | --- |
| `PageAppExtension.RegisterTypes` | Every app service, as a singleton keyed by its interface, for example `Builder.Services.AddSingleton<IXmppService, XmppService>()`. A few services are created by a factory that picks the platform implementation, such as `INotificationRenderer` and `INfcIsoDepSessionService`. |
| `PageAppExtension.RegisterPages` | Pages, onboarding steps, popups and their view models, as transients. `AddTransient<TView, TViewModel>()` comes from CommunityToolkit.Maui and registers both types. `CustomShell` is a singleton. |
| `OcrServiceCollectionExtensions.RegisterOcrServices` | The OCR services from `NeuroAccessMaui.OCR`. |
| `MauiProgram.CreateMauiApp` | `IPlatformSpecific` and `IKeyboardInsetsService`, inside `#if ANDROID \|\| IOS \|\| WINDOWS`. |

Because services are registered with their implementation types, the container builds them with constructor injection. [`LoadingPage`](../NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.cs), for example, takes `ITagProfile`, `INavigationService`, `IThemeService` and `INotificationServiceV2` in its constructor, and `NotificationServiceV2` takes its router, filter registry and renderer.

### The hybrid service provider

`ServiceRef.Provider` is a [`HybridServiceProvider`](../NeuroAccessMaui/Services/HybridServiceProvider.cs) wrapped around the built container. `GetService` tries three things in order:

1. The MAUI container. Registered services, pages and view models resolve here.
2. If the requested type is a class named in the `[DefaultImplementation]` attribute of a registered interface, the singleton registered for that interface. This stops a second instance from being created when code asks for `XmppService` instead of `IXmppService`.
3. The Waher type inventory, through `Types.Instantiate`. This is the fallback for popups, toasts and view models that are resolved by their own type without being registered. The first fallback for each type is logged, as a warning when the type is an interface or abstract class, since such a type should have been registered.

The fallback never blocks. If the type inventory is still being built, it returns `null`, so `GetRequiredService` throws.

### Waher type inventory

[RuntimeTypeInventory](../NeuroAccessMaui/Services/Startup/RuntimeTypeInventory.cs) starts indexing assemblies on the thread pool in `CreateMauiApp`. Core initialization waits for it before opening the database. Persistence, serialization, content encoding and scripting all use this index.

The app assembly is already indexed. If a new dependency introduces persisted or scripted types, include its assembly in `RuntimeTypeInventory`.

`[DefaultImplementation]` (on an interface) and `[Singleton]` (on a class) are Waher attributes. Most app services carry them, and some newer ones such as `ContractStore` and `TokenUnreadTracker` do not. The MAUI registration decides how a registered service is created and how long it lives. The attributes only matter for step 2 above and for types that are created through the inventory fallback.

### ServiceRef

[`ServiceRef`](../NeuroAccessMaui/Services/ServiceRef.cs) is a static facade with one property per common service. Registered singletons are resolved through the process service provider, which manages their lifetime. Use it from view models, controls and services:

```csharp
ServiceRef.LogService.LogException(Ex);
await ServiceRef.UiService.DisplayException(Ex);
```

Services without a property, such as `INotificationServiceV2`, `ILinkService` or `IQrService`, are resolved with `ServiceRef.Provider.GetRequiredService<T>()` or injected through a constructor. The [service catalog](reference/services.md) lists the available interfaces.

`ServiceHelper.GetService<T>()` and `BaseContentView.Create<T>()` resolve from `MauiProgram.Current.Services` directly, which skips the hybrid fallback. Prefer `ServiceRef.Provider` in new code.

The old `DependencyService` and `DependencyResolver` are not used anywhere in the app.

---

[All documentation](README.md)
