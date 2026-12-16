# Startup and lifecycle

A background notification can arrive before a page exists. The app opens storage and starts notification handling early so it can save that event. A separate set of services runs while the user is active.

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

## Startup sequence

1. `MauiProgram.CreateMauiApp` starts the type inventory, configures handlers and platform hooks, registers services and pages, then initializes `ServiceRef`.
2. `App.InitializeProcessAsync` runs once. It registers schemas and routes, opens storage, restores the profile and loads the caches and notification services.
3. `App.ActivateAsync` loads [session services in order](../services.md#when-services-load). The session can start in the background. An active session can still be connecting to XMPP.
4. `CreateWindow` resolves the shell and its loading view. `AppWindow.OnCreated` joins the activation. A bootstrap failure replaces the window content with `BootstrapErrorPage`.

## Choosing onboarding or the main page

`LoadingPage.OnAppearingAsync` waits for `App.WaitForServicesAsync()` and then asks the profile whether onboarding is finished. `ITagProfile.IsComplete()` returns `true` when the profile has a legal identity and a local password.

- If the profile is not complete, the page sets [`OnboardingPage`](../../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml.cs) as the root with `OnboardingScenario.FullSetup`. If an onboarding link opened the app, `IIntentService.TryGetAndDequeueOnboardingUrl()` returns it and it is passed along in the navigation arguments. See [Sign-up](../onboarding.md).
- If the profile is complete, the page checks the [provider banner](../branding.md) cache and sets [`MainPage`](../../NeuroAccessMaui/UI/Pages/Main/MainPage.xaml.cs) as the root. Missing or expired descriptors refresh in the background.

Both use `SetRootAsync`, so back navigation never returns to the loading page. After choosing, the page schedules the deferred work, lets `INotificationServiceV2` run notification routes that were waiting for startup (onboarded profiles only), and processes intents that arrived before startup finished, such as deep links. For onboarded profiles it first gives the XMPP connection up to three seconds to come up, without delaying the first page.

## Background, resume and shutdown

`App` does not override `OnStart`, `OnResume` or `OnSleep`. [`AppWindow`](../../NeuroAccessMaui/UI/AppWindow.cs) forwards the window events instead:

| Window event | What happens |
| --- | --- |
| `OnCreated` | Starts or joins the current activation and applies the foreground state. |
| `OnStopped` | Cancels pending activation and deferred work, unloads the session services in reverse order and saves the profile. Core services stay loaded. |
| `OnResumed` | Starts a new activation. Session services are loaded again with `isResuming` set to `true`. |
| `OnDestroying` | Terminates, except on Android: unloads the session and core services, saves the profile one last time, shuts down storage and closes the event log. |

An unhandled exception on the app domain is logged, saved as an exception dump, and terminates the app the same way, with a fast XMPP shutdown. An unobserved task exception is logged and dumped too, but the app keeps running, and debug builds show it in an alert. The dump is sent as a crash report during the next run's deferred work.

Pages are not told when the app goes to the background. A view model that must react to that should watch the service it depends on, for example `IXmppService.ConnectionStateChanged`.

## Waiting for startup

Code that can run before startup has finished must wait for the right stage:

| Method | Completes when | Use it in |
| --- | --- | --- |
| `App.WaitForServicesAsync()` | The current activation is active. Throws `OperationCanceledException` if the activation ends first, for example because the app went to the background. | UI code. `BaseContentPage` and `BaseViewModel` already await it in their lifecycle methods. |
| `App.WaitForCoreAsync()` | Core initialization has finished, so storage and the profile are available. It does not wait for the network. | Code that can run while the process is starting or without a session, such as push and notification handlers. |

Both throw when the stage they wait for fails or is cancelled. Use `App.IsLifecycleException(Ex)` to recognize those exceptions in a `catch` filter: they have already been reported, so log nothing more.

See [service load order](../services.md#when-services-load) for the two groups of services and [notification routing](../notifications.md#taps-actions-and-routing) for taps received during startup.

---

[All documentation](../README.md)
