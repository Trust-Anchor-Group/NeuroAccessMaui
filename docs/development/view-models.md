# Pages and view models

Use the [notification example](../architecture.md#follow-a-notification-tap) as a working model. The page owns layout and visual effects. The view model owns commands and bindable state. A service owns work that outlives the page. Follow [Adding a page](../navigation.md#adding-a-page) to wire the three together.

## Base classes

| Type | Derives from | Use it for |
| --- | --- | --- |
| [`BaseContentPage`](../../NeuroAccessMaui/UI/Pages/BaseContentPage.cs) | `ContentView`, `ILifeCycleView` | Every page. It is a `ContentView` rather than a MAUI `Page` because `CustomShell` hosts it. It forwards its lifecycle to the view model. |
| [`BaseContentView`](../../NeuroAccessMaui/UI/Pages/BaseContentView.cs) | `ContentView` | Sections of a page, such as onboarding steps and wallet tabs. It has typed access to its view model but no lifecycle of its own. |
| [`BaseViewModel`](../../NeuroAccessMaui/UI/Pages/BaseViewModel.cs) | `ObservableObject`, `ILifeCycleView`, `IBackButtonHandler` | Every view model. |
| [`XmppViewModel`](../../NeuroAccessMaui/UI/Pages/XmppViewModel.cs) | `BaseViewModel` | View models that show the XMPP connection state. It subscribes to `ConnectionStateChanged` in `OnInitializeAsync`. |
| [`QrXmppViewModel`](../../NeuroAccessMaui/UI/Pages/QrXmppViewModel.cs) | `XmppViewModel`, `ILinkableView` | View models whose page can be shared as a link or QR code. |
| [`EmptyViewModel`](../../NeuroAccessMaui/UI/Pages/EmptyViewModel.cs) | `BaseViewModel` | Views that need a view model but have no logic of their own. |
| [`BasePopupView`](../../NeuroAccessMaui/UI/Popups/BasePopupView.cs) | `ContentView`, `ILifeCycleView` | Popup views. `BasicPopup` and `BasePopup` add the usual card layout. See [Popups](popups.md). |
| [`BasePopupViewModel`](../../NeuroAccessMaui/UI/Popups/BasePopupViewModel.cs) | `BaseViewModel` | Popup view models. Its `Popped` task completes when the popup closes, and `ReturningPopupViewModel<TReturn>` adds a `Result`. |

`BaseViewModel` also gives you:

- `IsBusy`, an observable flag for long-running work.
- `GoBackCommand`, which calls `NavigationService.GoBackAsync()`. The default `OnBackButtonPressedAsync` runs it.
- `AreYouSure(Message)`, a localized yes or no confirmation.
- Child view models (`AddChildViewModel`, `RemoveChildViewModel`), which receive every lifecycle call their parent receives.
- `DoSaveState` and `DoRestoreState` hooks, which run when the page disappears and appears, and `GetSettingsKey(PropertyName)` for building `ISettingsService` keys.

## Lifecycle hooks

[`ILifeCycleView`](../../NeuroAccessMaui/UI/Pages/ILifeCycleView.cs) has four methods: `OnInitializeAsync`, `OnAppearingAsync`, `OnDisappearingAsync` and `OnDisposeAsync`. `NavigationService`, `PopupService` and `CustomShell` call them on pages and popups, and `BaseContentPage` passes each call on to its view model. The exact order is described under [Page lifecycle in navigation.md](../navigation.md#page-lifecycle).

| Hook | Called | Typical use |
| --- | --- | --- |
| `OnInitializeAsync` | Once, the first time the page is shown, before `OnAppearingAsync` | Read navigation arguments, subscribe to service events, start the first load. |
| `OnAppearingAsync` | Each time the page becomes visible, including after back | Refresh data that may have changed elsewhere. |
| `OnDisappearingAsync` | Each time another page covers or replaces it | Pause timers or scanners. |
| `OnDisposeAsync` | Once, when the page leaves the navigation stack | Unsubscribe everything `OnInitializeAsync` subscribed, cancel running work. |

Always call the base method. The base methods wait for `App.WaitForServicesAsync()` and forward to child view models.

Views inside a page only get lifecycle calls when something forwards them. [`ViewSwitcher`](../../NeuroAccessMaui/UI/Controls/Tabs/ViewSwitcher.cs), which hosts the main page's tabs and the onboarding steps, calls the `ILifeCycleView` methods of the view it shows and of that view's binding context. In any other host, forward the calls yourself, for example by adding the section's view model with `AddChildViewModel`.

## Threading rules

The rule in [AGENTS.md](../../AGENTS.md) is short: change bound properties and UI on the main thread, and never block on a task. These are the places where it matters:

- Events from services can be raised on any thread. This includes every `EventHandlerAsync<T>` event on `IXmppService`, `INetworkService.ConnectivityChanged` and `ITagProfile.Changed`. Marshal to the main thread with `MainThread.BeginInvokeOnMainThread` or `MainThread.InvokeOnMainThreadAsync` before you touch bound state, as `XmppViewModel` and `ApplicationsViewModel` do.
- Lifecycle hooks called by `NavigationService` run on the main thread. Hooks of views hosted in `ViewSwitcher` can continue on a background thread, so marshal there too.
- `NavigationService`, `PopupService` and `ToastService` can be called from any thread. Their work runs in order on the main thread. Awaiting `GoToAsync` returns once the new page is shown, before its `OnAppearingAsync` has finished.
- `ObservableTask` posts its state changes to the main thread, but the operation runs on the thread that started it. Set `UseTaskRun` for CPU-heavy work.
- Startup and lifecycle work runs on the thread pool, and `App` changes its lifecycle state only on the main thread. Nothing at startup may block the main thread, which is why `HybridServiceProvider` returns `null` instead of waiting for the type inventory.
- Never use `.Result`, `.Wait()` or `GetAwaiter().GetResult()` on the main thread. Await instead, or start the work with `_ =` and handle its errors inside.
- Expect `OperationCanceledException` from `App.WaitForServicesAsync()` when the app goes to the background, and filter it with `App.IsLifecycleException(Ex)`.

## Async work with ObservableTask

[`ObservableTask<TProgress>`](../../NeuroAccessMaui/UI/MVVM/ObservableTask.cs) wraps an asynchronous operation in bindable state, so XAML can show loading, error and loaded states without extra properties in the view model. `ObservableTask` is the same type with `int` progress, and `ObservableTask<TResult, TProgress>` adds a `Result`.

| Member | What it does |
| --- | --- |
| `State`, `IsRunning`, `IsSucceeded`, `IsFailed`, `IsCanceled` and their `IsNot...` forms | The current state: `Pending`, `Running`, `Succeeded`, `Failed` or `Canceled`. |
| `IsRefreshing`, `Progress`, `ErrorMessage`, `Exception`, `InnerException` | Details of the current or last run. |
| `Load(...)` | Stores the operation and starts it. |
| `Configure(...)`, then `Run()` or `RunRefresh()` | Stores the operation and starts it later. |
| `Reload()`, `Refresh()`, `Cancel()` and `ReloadCommand`, `RefreshCommand`, `CancelCommand` | Restart the stored operation (cancelling a running one first), with or without the refresh flag, or cancel it. |

The operation receives a [`TaskContext<TProgress>`](../../NeuroAccessMaui/UI/MVVM/TaskContext.cs) with `IsRefreshing`, a `CancellationToken` and an `IProgress<TProgress>`. A newer run supersedes an older one, and late results from the older run are ignored. Exceptions are logged and exposed through `ErrorMessage`, and an `OperationCanceledException` ends in the `Canceled` state without being logged. State changes are posted to the main thread. The operation itself runs on the calling thread unless `UseTaskRun` is `true`.

[`EmbeddedLayoutViewModel`](../../NeuroAccessMaui/UI/Pages/Wallet/EmbeddedLayout/EmbeddedLayoutViewModel.cs) shows the basic pattern:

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

The page shows it with [`TaskView`](../../NeuroAccessMaui/UI/Controls/Containers/TaskView.cs), which picks content for the current state:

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

Use [ObservableTaskBuilder](../../NeuroAccessMaui/UI/MVVM/Building/ObservableTaskBuilder.cs) for a retry, timeout, debounce, bulkhead or circuit breaker. [ApplicationsViewModel](../../NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsViewModel.cs) demonstrates retries.

`Build` starts the operation immediately unless you set `AutoStart(false)`. Pass it the commands whose `CanExecute` depends on task state. Configure logging with `Named` and `WithTelemetry`, execution with `Run` and `UseTaskRun`, and policies with `WithPolicy`.

### The ObservableTaskCommand generator

The `[ObservableTaskCommand]` attribute asks [`ObservableTaskCommandGenerator`](../../NeuroAccessMaui.Generator/ObservableTaskCommandGenerator.cs) for an `ObservableTaskCommand<TProgress>` property, much like `[RelayCommand]`:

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

---

[All documentation](../README.md)
