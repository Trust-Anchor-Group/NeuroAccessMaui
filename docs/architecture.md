# App architecture

Neuro-Access is the .NET MAUI client for Neuro. Each provider runs a server called a **Neuron**. The app talks to that server to exchange messages, request an identity or sign a contract. In the code, the server that handles an account's XMPP connection is called the *broker*.

```mermaid
flowchart LR
	View["Page or control"] <-->|Bindings| Model["View model"]
	Model -->|Commands| Service["App service"]
	Service <--> DB["Local storage"]
	Service <-->|XMPP or HTTPS| Neuron["Provider's Neuron"]
```

A page describes what you see. Its view model decides what a tap does. A service handles work that continues when you leave the page, such as receiving a reply or saving a notification.

## Where to start

- [Startup and lifecycle](architecture/application-lifecycle.md) explains why the app opens sign-up or Home.
- [Pages and view models](development/view-models.md) covers bindings, lifecycle events and asynchronous commands.
- [Services](services.md) explains how to register a dependency and choose its lifetime.
- [Networking](architecture/networking.md) follows a connection from a provider domain to a feature.
- [Local storage](architecture/storage.md) covers the database, settings, profile and file caches.

## Follow a notification tap

Open these files side by side. Search for the symbol in the middle column to follow a tap on a row in the app.

| File | Find | What happens |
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
| The way a feature talks to a provider | [Services](reference/services.md) for XMPP and HTTPS, [Links](../NeuroAccessMaui/Links) for URI handlers |
| A translated label or broker format | [Languages](../NeuroAccessMaui/Resources/Languages) or [XML schemas](../NeuroAccessMaui/Resources/Raw/Schemas) |
| Device behavior | [Platforms](../NeuroAccessMaui/Platforms) and [permissions](../NeuroAccessMaui/CustomPermissions) |
| Registration or boot order | [MauiProgram](../NeuroAccessMaui/MauiProgram.cs), [PageAppExtension](../NeuroAccessMaui/UI/PageAppExtension.cs) and [App](../NeuroAccessMaui/App.xaml.cs) |

---

[All documentation](README.md)
