[Neuro-Access](../README.md) / [Handbook](README.md)

# How Neuro-Access works

The app has two entry points worth knowing. A user action starts in a XAML view and reaches a service through a view model. An incoming message can reach a service before a window exists. Both paths can end on the same screen.

[Trace a tap](#follow-a-notification-tap) / [Find a project](#solution-projects) / [Trace startup](#startup-and-lifecycle) / [Read local data](#local-persistence)

## Follow a notification tap

Open these files side by side. Search for the symbol in the middle column to follow a tap on a row in the app.

| File | Find | What crosses the boundary |
| --- | --- | --- |
| [NotificationsPage.xaml](../NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml) | `OpenCommand` | The row template finds the command on its parent view model and passes the current row. |
| [NotificationsViewModel.cs](../NeuroAccessMaui/UI/Pages/Notifications/NotificationsViewModel.cs) | `OpenAsync` | CommunityToolkit.Mvvm generates the command. The method sends just the row ID to the injected service. |
| [NotificationServiceV2.cs](../NeuroAccessMaui/Services/Notification/NotificationServiceV2.cs) | `OpenAsync` | The service waits for storage, loads the record, marks it opened and checks whether it can still be acted on. |
| [NotificationIntentRouter.cs](../NeuroAccessMaui/Services/Notification/NotificationIntentRouter.cs) | `RouteAsync` | The action and entity ID determine the destination. [See the routing table](notifications.md#routing-table). |
| [CustomShell.cs](../NeuroAccessMaui/Services/UI/CustomShell.cs) | `ShowScreen` | The shell displays the screen selected by the navigation service. |

A breakpoint in `OpenAsync` on the view model tells you if the binding worked. If the record opens but the wrong page appears, start at the router. If a tap only fails on cold launch, inspect [pending routes](notifications.md#taps-actions-and-routing).

## Solution projects

[Open the solution](../NeuroAccessMaui.sln) or jump straight to a project. The app uses published Waher, EDaler and NeuroFeatures packages. Standard builds don't require adjacent broker repositories.

| Project | Target | Responsibility |
| --- | --- | --- |
| [NeuroAccessMaui](../NeuroAccessMaui/NeuroAccessMaui.csproj) | .NET 11 MAUI | Android, iOS and, on a Windows host, Windows |
| [DevTestPlatform](../DevTestPlatform/README.md) | .NET 11 Android | Production screens with sample data in a separate package |
| [Camera](../NeuroAccessMaui.Camera) | .NET 11 and platform targets | Camera view, native handlers and frames for QR and document scanning |
| [OCR](../NeuroAccessMaui.OCR) | .NET 11 and platform targets | Reads the machine-readable zone (MRZ) using ONNX models, image processing and document types |
| [IdApp.Cv](../IdApp.Cv) | `netstandard2.0` | Image processing and MRZ region detection |
| [NeuroAccess.Nfc](../NeuroAccess.Nfc) | `net8.0` | NFC tags and travel document chips |
| [Generator](../NeuroAccessMaui.Generator) | `netstandard2.0` | Generates commands for `[ObservableTaskCommand]` at compile time |
| [App tests](../tests/README.md) | `net11.0` | Unit tests, Appium journeys and shared test support |
| [NFC tests](../NeuroAccess.Nfc.Test) and [image tests](../IdApp.Cv.Test) | `net11.0` | Library checks against sample data |

## App project layout

| If you are changing… | Open |
| --- | --- |
| A feature | [UI/Pages](../NeuroAccessMaui/UI/Pages). Look for a page, its view model and navigation arguments together. |
| A reusable view | [Controls](../NeuroAccessMaui/UI/Controls), [popups](../NeuroAccessMaui/UI/Popups), [styles](../NeuroAccessMaui/Resources/Styles) or [animations](animations.md) |
| The way a feature talks to a provider | [Services](services.md#service-catalog) for XMPP and HTTPS, [Links](../NeuroAccessMaui/Links) for URI handlers |
| A translated label or broker format | [Languages](../NeuroAccessMaui/Resources/Languages) or [XML schemas](../NeuroAccessMaui/Resources/Raw/Schemas) |
| Device behavior | [Platforms](../NeuroAccessMaui/Platforms) and [permissions](../NeuroAccessMaui/CustomPermissions) |
| Registration or boot order | [MauiProgram](../NeuroAccessMaui/MauiProgram.cs), [PageAppExtension](../NeuroAccessMaui/UI/PageAppExtension.cs) and [App](../NeuroAccessMaui/App.xaml.cs) |

## Startup and lifecycle

```mermaid
flowchart TD
    Boot["MauiProgram builds the app"] --> Core["Core ready: profile and storage"]
    Core --> Active["Session active: services loaded"]
    Active --> Window{"Foreground window?"}
    Window -->|Yes| Loading["LoadingPage checks the profile"]
    Loading -->|Incomplete| Signup["Onboarding"]
    Loading -->|Complete| Main["MainPage"]
    Window -->|No| Background["Handle background work"]
    Active -->|Window stopped| Stop["Unload session and save profile"]
    Stop -->|Resume| Active
```

### Startup sequence

1. `MauiProgram.CreateMauiApp` starts the type inventory, configures handlers and platform hooks, registers services and pages, then initializes `ServiceRef`.
2. `App.InitializeProcessAsync` runs once. It registers schemas and routes, opens storage, restores the profile and loads the caches and notification services.
3. `App.ActivateAsync` loads [session services in order](services.md#when-services-load). The session can start in the background. An active session can still be connecting to XMPP.
4. `CreateWindow` resolves the shell and its loading view. `AppWindow.OnCreated` joins the activation. A bootstrap failure replaces the window content with `BootstrapErrorPage`.

### Choosing onboarding or the main page

`LoadingPage.OnAppearingAsync` waits for `App.WaitForServicesAsync()` and then asks the profile whether onboarding is finished. `ITagProfile.IsComplete()` returns `true` when the profile has a legal identity and a local password.

- If the profile is not complete, the page sets [`OnboardingPage`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml.cs) as the root with `OnboardingScenario.FullSetup`. If an onboarding link opened the app, `IIntentService.TryGetAndDequeueOnboardingUrl()` returns it and it is passed along in the navigation arguments. See [onboarding.md](onboarding.md).
- If the profile is complete, the page applies cached provider branding (a missing or expired cache is fetched in the background) and sets [`MainPage`](../NeuroAccessMaui/UI/Pages/Main/MainPage.xaml.cs) as the root.

Both use `SetRootAsync`, so back navigation never returns to the loading page. After choosing, the page schedules the deferred work, lets `INotificationServiceV2` run notification routes that were waiting for startup (onboarded profiles only), and processes intents that arrived before startup finished, such as deep links. For onboarded profiles it first gives the XMPP connection up to three seconds to come up, without delaying the first page.

### Background, resume and shutdown

`App` does not override `OnStart`, `OnResume` or `OnSleep`. [`AppWindow`](../NeuroAccessMaui/UI/AppWindow.cs) forwards the window events instead:

| Window event | What happens |
| --- | --- |
| `OnCreated` | Starts or joins the current activation and applies the foreground state. |
| `OnStopped` | Cancels pending activation and deferred work, unloads the session services in reverse order and saves the profile. Core services stay loaded. |
| `OnResumed` | Starts a new activation. Session services are loaded again with `isResuming` set to `true`. |
| `OnDestroying` | Terminates, except on Android: unloads the session and core services, saves the profile one last time, shuts down storage and closes the event log. |

An unhandled exception on the app domain is logged, saved as an exception dump, and terminates the app the same way, with a fast XMPP shutdown. An unobserved task exception is logged and dumped too, but the app keeps running, and debug builds show it in an alert. The dump is sent as a crash report during the next run's deferred work.

Pages are not told when the app goes to the background. A view model that must react to that should watch the service it depends on, for example `IXmppService.ConnectionStateChanged`.

### Waiting for startup

Code that can run before startup has finished must wait for the right stage:

| Method | Completes when | Use it in |
| --- | --- | --- |
| `App.WaitForServicesAsync()` | The current activation is active. Throws `OperationCanceledException` if the activation ends first, for example because the app went to the background. | UI code. `BaseContentPage` and `BaseViewModel` already await it in their lifecycle methods. |
| `App.WaitForCoreAsync()` | Core initialization has finished, so storage and the profile are available. It does not wait for the network. | Code that can run while the process is starting or without a session, such as push and notification handlers. |

Both throw when the stage they wait for fails or is cancelled. Use `App.IsLifecycleException(Ex)` to recognize those exceptions in a `catch` filter: they have already been reported, so log nothing more.

## Pages, views and view models

Use the [notification example](#follow-a-notification-tap) as a working model. The page owns layout and visual effects. The view model owns commands and bindable state. A service owns work that outlives the page. Follow [Adding a page](navigation.md#adding-a-page) to wire the three together.

### Base classes

| Type | Derives from | Use it for |
| --- | --- | --- |
| [`BaseContentPage`](../NeuroAccessMaui/UI/Pages/BaseContentPage.cs) | `ContentView`, `ILifeCycleView` | Every page. It is a `ContentView` rather than a MAUI `Page` because `CustomShell` hosts it. It forwards its lifecycle to the view model. |
| [`BaseContentView`](../NeuroAccessMaui/UI/Pages/BaseContentView.cs) | `ContentView` | Sections of a page, such as onboarding steps and wallet tabs. It has typed access to its view model but no lifecycle of its own. |
| [`BaseViewModel`](../NeuroAccessMaui/UI/Pages/BaseViewModel.cs) | `ObservableObject`, `ILifeCycleView`, `IBackButtonHandler` | Every view model. |
| [`XmppViewModel`](../NeuroAccessMaui/UI/Pages/XmppViewModel.cs) | `BaseViewModel` | View models that show the XMPP connection state. It subscribes to `ConnectionStateChanged` in `OnInitializeAsync`. |
| [`QrXmppViewModel`](../NeuroAccessMaui/UI/Pages/QrXmppViewModel.cs) | `XmppViewModel`, `ILinkableView` | View models whose page can be shared as a link or QR code. |
| [`EmptyViewModel`](../NeuroAccessMaui/UI/Pages/EmptyViewModel.cs) | `BaseViewModel` | Views that need a view model but have no logic of their own. |
| [`BasePopupView`](../NeuroAccessMaui/UI/Popups/BasePopupView.cs) | `ContentView`, `ILifeCycleView` | Popup views. `BasicPopup` and `BasePopup` add the usual card layout. See [navigation.md](navigation.md). |
| [`BasePopupViewModel`](../NeuroAccessMaui/UI/Popups/BasePopupViewModel.cs) | `BaseViewModel` | Popup view models. Its `Popped` task completes when the popup closes, and `ReturningPopupViewModel<TReturn>` adds a `Result`. |

`BaseViewModel` also gives you:

- `IsBusy`, an observable flag for long-running work.
- `GoBackCommand`, which calls `NavigationService.GoBackAsync()`. The default `OnBackButtonPressedAsync` runs it.
- `AreYouSure(Message)`, a localized yes or no confirmation.
- Child view models (`AddChildViewModel`, `RemoveChildViewModel`), which receive every lifecycle call their parent receives.
- `DoSaveState` and `DoRestoreState` hooks, which run when the page disappears and appears, and `GetSettingsKey(PropertyName)` for building `ISettingsService` keys.

### Lifecycle hooks

[`ILifeCycleView`](../NeuroAccessMaui/UI/Pages/ILifeCycleView.cs) has four methods: `OnInitializeAsync`, `OnAppearingAsync`, `OnDisappearingAsync` and `OnDisposeAsync`. `NavigationService`, `PopupService` and `CustomShell` call them on pages and popups, and `BaseContentPage` passes each call on to its view model. The exact order is described under [Page lifecycle in navigation.md](navigation.md#page-lifecycle).

| Hook | Called | Typical use |
| --- | --- | --- |
| `OnInitializeAsync` | Once, the first time the page is shown, before `OnAppearingAsync` | Read navigation arguments, subscribe to service events, start the first load. |
| `OnAppearingAsync` | Each time the page becomes visible, including after back | Refresh data that may have changed elsewhere. |
| `OnDisappearingAsync` | Each time another page covers or replaces it | Pause timers or scanners. |
| `OnDisposeAsync` | Once, when the page leaves the navigation stack | Unsubscribe everything `OnInitializeAsync` subscribed, cancel running work. |

Always call the base method. The base methods wait for `App.WaitForServicesAsync()` and forward to child view models.

Views inside a page only get lifecycle calls when something forwards them. [`ViewSwitcher`](../NeuroAccessMaui/UI/Controls/Tabs/ViewSwitcher.cs), which hosts the main page's tabs and the onboarding steps, calls the `ILifeCycleView` methods of the view it shows and of that view's binding context. In any other host, forward the calls yourself, for example by adding the section's view model with `AddChildViewModel`.

## Threading rules

The rule in [AGENTS.md](../AGENTS.md) is short: change bound properties and UI on the main thread, and never block on a task. These are the places where it matters:

- Events from services can be raised on any thread. This includes every `EventHandlerAsync<T>` event on `IXmppService`, `INetworkService.ConnectivityChanged` and `ITagProfile.Changed`. Marshal to the main thread with `MainThread.BeginInvokeOnMainThread` or `MainThread.InvokeOnMainThreadAsync` before you touch bound state, as `XmppViewModel` and `ApplicationsViewModel` do.
- Lifecycle hooks called by `NavigationService` run on the main thread. Hooks of views hosted in `ViewSwitcher` can continue on a background thread, so marshal there too.
- `NavigationService`, `PopupService` and `ToastService` can be called from any thread. Their work runs in order on the main thread. Awaiting `GoToAsync` returns once the new page is shown, before its `OnAppearingAsync` has finished.
- `ObservableTask` posts its state changes to the main thread, but the operation runs on the thread that started it. Set `UseTaskRun` for CPU-heavy work.
- Startup and lifecycle work runs on the thread pool, and `App` changes its lifecycle state only on the main thread. Nothing at startup may block the main thread, which is why `HybridServiceProvider` returns `null` instead of waiting for the type inventory.
- Never use `.Result`, `.Wait()` or `GetAwaiter().GetResult()` on the main thread. Await instead, or start the work with `_ =` and handle its errors inside.
- Expect `OperationCanceledException` from `App.WaitForServicesAsync()` when the app goes to the background, and filter it with `App.IsLifecycleException(Ex)`.

## Async work with ObservableTask

[`ObservableTask<TProgress>`](../NeuroAccessMaui/UI/MVVM/ObservableTask.cs) wraps an asynchronous operation in bindable state, so XAML can show loading, error and loaded states without extra properties in the view model. `ObservableTask` is the same type with `int` progress, and `ObservableTask<TResult, TProgress>` adds a `Result`.

| Member | What it does |
| --- | --- |
| `State`, `IsRunning`, `IsSucceeded`, `IsFailed`, `IsCanceled` and their `IsNot...` forms | The current state: `Pending`, `Running`, `Succeeded`, `Failed` or `Canceled`. |
| `IsRefreshing`, `Progress`, `ErrorMessage`, `Exception`, `InnerException` | Details of the current or last run. |
| `Load(...)` | Stores the operation and starts it. |
| `Configure(...)`, then `Run()` or `RunRefresh()` | Stores the operation and starts it later. |
| `Reload()`, `Refresh()`, `Cancel()` and `ReloadCommand`, `RefreshCommand`, `CancelCommand` | Restart the stored operation (cancelling a running one first), with or without the refresh flag, or cancel it. |

The operation receives a [`TaskContext<TProgress>`](../NeuroAccessMaui/UI/MVVM/TaskContext.cs) with `IsRefreshing`, a `CancellationToken` and an `IProgress<TProgress>`. A newer run supersedes an older one, and late results from the older run are ignored. Exceptions are logged and exposed through `ErrorMessage`, and an `OperationCanceledException` ends in the `Canceled` state without being logged. State changes are posted to the main thread. The operation itself runs on the calling thread unless `UseTaskRun` is `true`.

[`EmbeddedLayoutViewModel`](../NeuroAccessMaui/UI/Pages/Wallet/EmbeddedLayout/EmbeddedLayoutViewModel.cs) shows the basic pattern:

```csharp
/// <summary>
/// Renders the layout, and exposes its loading, error and loaded states.
/// </summary>
public ObservableTask RenderTask { get; } = new();

/// <inheritdoc/>
public override async Task OnInitializeAsync()
{
	await base.OnInitializeAsync();

	this.RenderTask.Load(this.RenderAsync);
}

/// <inheritdoc/>
public override Task OnDisposeAsync()
{
	this.RenderTask.Cancel();

	return base.OnDisposeAsync();
}

private async Task RenderAsync(TaskContext<int> Context)
{
	TokenItem? Item = this.navigationArguments?.TokenItem;
	if (Item is null)
		return;

	byte[]? Png = await Item.RenderEmbeddedLayoutPngAsync();
	ImageSource? Source = Png is null ? null : ImageSource.FromStream(() => new MemoryStream(Png));

	await MainThread.InvokeOnMainThreadAsync(() => this.RenderedLayout = Source);
}
```

The page shows it with [`TaskView`](../NeuroAccessMaui/UI/Controls/Containers/TaskView.cs), which picks content for the current state:

```xml
<controls:TaskView
	Task="{Binding RenderTask}">
	<controls:TaskView.RunningView>
		<ActivityIndicator
			IsRunning="True" />
	</controls:TaskView.RunningView>
	<controls:TaskView.ErrorView>
		<controls:TextButton
			Command="{Binding RenderTask.ReloadCommand}"
			LabelData="{l:Localize TryAgain}" />
	</controls:TaskView.ErrorView>
	<controls:TaskView.SucceededView>
		<Image
			Source="{Binding RenderedLayout}" />
	</controls:TaskView.SucceededView>
</controls:TaskView>
```

Use [ObservableTaskBuilder](../NeuroAccessMaui/UI/MVVM/Building/ObservableTaskBuilder.cs) for a retry, timeout, debounce, bulkhead or circuit breaker. [ApplicationsViewModel](../NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsViewModel.cs) demonstrates retries.

`Build` starts the operation immediately unless you set `AutoStart(false)`. Pass it the commands whose `CanExecute` depends on task state. Configure logging with `Named` and `WithTelemetry`, execution with `Run` and `UseTaskRun`, and policies with `WithPolicy`.

### The ObservableTaskCommand generator

The `[ObservableTaskCommand]` attribute asks [`ObservableTaskCommandGenerator`](../NeuroAccessMaui.Generator/ObservableTaskCommandGenerator.cs) for an `ObservableTaskCommand<TProgress>` property, much like `[RelayCommand]`:

```csharp
/// <summary>
/// Reloads the balance from the server.
/// </summary>
[ObservableTaskCommand]
private async Task RefreshBalanceAsync(TaskContext<int> Context)
{
	await this.LoadBalanceAsync(Context.CancellationToken);
}
```

This generates `RefreshBalanceCommand`. Bind `Command` to it, and bind state to its `Notifier`, which is the underlying `ObservableTask`, for example `{Binding RefreshBalanceCommand.Notifier.IsRunning}`. The method must return `Task` or `Task<T>` and take either no parameters or one `TaskContext<TProgress>`, otherwise the build fails with `NTSCG002`. The command cannot run again while it is running unless you pass `ObservableTaskCommandOptions.AllowConcurrentRestart`.

The generator writes `public partial class` in the method's namespace, so the containing class must be public, top level and not generic. Execute the command from the main thread, which bindings do. The attribute is not used in the app at the moment: existing view models create `ObservableTask` instances directly, as shown above.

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

Services without a property, such as `INotificationServiceV2`, `ILinkService` or `IQrService`, are resolved with `ServiceRef.Provider.GetRequiredService<T>()` or injected through a constructor. [services.md](services.md) lists what is available.

`ServiceHelper.GetService<T>()` and `BaseContentView.Create<T>()` resolve from `MauiProgram.Current.Services` directly, which skips the hybrid fallback. Prefer `ServiceRef.Provider` in new code.

The old `DependencyService` and `DependencyResolver` are not used anywhere in the app.

## Local persistence

The app keeps its data on the device in four places:

| Store | What goes there | How to use it |
| --- | --- | --- |
| Encrypted object database | The profile, contacts, contract references, notifications, chat messages, KYC references, cache indexes and the persisted event log | Waher's static `Database` class, or `ServiceRef.StorageService` |
| Settings | Key and value pairs such as UI state | `ServiceRef.SettingsService`, backed by Waher `RuntimeSettings` in the same database |
| `SecureStorage` | The keys that encrypt the database files | `CryptoService` only |
| `Preferences` | The selected language, which is needed before the database is open | Only for values that must be read before core initialization |

### The object database

[`StorageService`](../NeuroAccessMaui/Services/Storage/StorageService.cs) creates a Waher `FilesProvider` in the `Data` folder under the app's application data folder and registers it as `Database.Provider`. Each database file is encrypted with its own key and IV, which `CryptoService.GetCustomKeyAsync` creates on first use and keeps in the platform's secure storage. `StorageService` also registers a persisted event log that keeps 90 days of log events. On Windows debug builds, the `NEUROACCESS_DATA_PROFILE` environment variable is appended to the folder name, so you can keep several profiles side by side.

Keys are only created for files that did not exist when storage started. If the keys for existing files are gone, for example after the data folder was copied to another device, opening those files fails with a `CryptographicException`. When that happens during core initialization, the app shows the bootstrap error page.

Storage is ready once core initialization has finished. Code that can run earlier must await `App.WaitForCoreAsync()` first.

A persisted class needs a collection name and an object ID. [`ContactInfo`](../NeuroAccessMaui/Services/Contacts/ContactInfo.cs) and [`NfcTagReference`](../NeuroAccessMaui/Services/Nfc/NfcTagReference.cs) are good models:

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

- `[TypeName(TypeNameSerialization.None)]` stores objects without their .NET type name. Without it the full type name is stored, and renaming or moving the class can make existing records unreadable. [`TagConfiguration`](../NeuroAccessMaui/Services/Tag/TagConfiguration.cs) keeps an old namespace for that reason.
- Add an `[Index]` for every field combination you search or sort on.
- `[DefaultValue...]` attributes keep default values out of the stored objects.
- The type must be in an assembly that the type inventory knows (see [Waher type inventory](#waher-type-inventory)). Types in the app assembly always are.

The `Waher.Persistence` sources in the [IoTGateway repository](https://github.com/PeterWaher/IoTGateway) document the full set of queries, filters and attributes.

### The profile

The user profile, `ITagProfile`, is persisted as a single `TagConfiguration` record. Core initialization restores it. While a session is active, `App` saves it about a second after the first change (`Constants.Intervals.AutoSave`), with a 30 second timer as a safety net (`Constants.Intervals.AutoSaveFallback`), and it saves again when the session stops. Call `ForceSaveAsync()` on `App.Current` when a change must be on disk at once. [services.md](services.md#tagprofile) describes what the profile holds.

### File caches

`AttachmentCacheService` and `InternetCacheService` store cached content in the encrypted database in the `FileCache` collection. They migrate older files from `FileSystem.CacheDirectory` during startup and on access.

[Back to the handbook](README.md)
