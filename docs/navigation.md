# Open a page and handle Back

Use `ServiceRef.NavigationService` to open a screen. The app's `CustomShell` manages the page stack and shows popups and toasts over the current page.

| What the user needs | How to present it |
| --- | --- |
| A detail screen with a way back | [Navigate with arguments](#go-to-a-page-with-arguments) |
| A fresh start after sign-up | [Replace the root](#the-navigation-api) |
| A choice that returns a value | [Show a popup](development/popups.md#show-a-popup-and-await-its-result) |
| A confirmation or error | [Show an alert](development/popups.md#alerts-and-prompts) |
| Brief feedback after an action | [Show a toast](development/popups.md#toasts) |

## Adding a page

Use the calculator as a working example. Open [its folder](../NeuroAccessMaui/UI/Pages/Main/Calculator) and trace these four connections.

1. **View and state.** Put the XAML, code-behind, view model and any arguments together under `UI/Pages/<Area>/<Feature>`. Use `BaseContentPage` as the XAML root and a `BaseViewModel` subclass for the commands and state.
2. **Inputs.** For a typed input, derive from [NavigationArgs](../NeuroAccessMaui/Services/UI/NavigationArgs.cs) and provide a public parameterless constructor. [CalculatorPage](../NeuroAccessMaui/UI/Pages/Main/Calculator/CalculatorPage.xaml.cs) consumes the latest arguments once. For a page without inputs, see [MainPage](../NeuroAccessMaui/UI/Pages/Main/MainPage.xaml.cs) for constructor injection.
3. **Construction.** Register the page and view model together in [PageAppExtension.RegisterPages](../NeuroAccessMaui/UI/PageAppExtension.cs).

```csharp
Builder.Services.AddTransient<CalculatorPage, CalculatorViewModel>();
```

4. **Route.** Register the same page name in [App.RegisterRoutes](../NeuroAccessMaui/App.xaml.cs).

```csharp
Routing.RegisterRoute(nameof(CalculatorPage), typeof(CalculatorPage));
```

Open the screen twice with different input and go back each time. The second visit should show the second input, with no duplicate subscriptions. Give controls that UI tests need [stable automation IDs](../tests/contracts/automation-ids.md).

## Navigating between pages

### Go to a page with arguments

This command opens the calculator for one of the view model's properties, as [`BuyEDalerViewModel`](../NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerViewModel.cs) does:

```csharp
[RelayCommand]
private async Task OpenCalculatorAsync()
{
	try
	{
		CalculatorNavigationArgs Args = new(this, nameof(this.AmountText));
		await ServiceRef.NavigationService.GoToAsync(nameof(CalculatorPage), Args, BackMethod.Pop);
	}
	catch (Exception Ex)
	{
		ServiceRef.LogService.LogException(Ex);
		await ServiceRef.AlertService.ShowExceptionAsync(Ex);
	}
}
```

A navigation arguments class is a plain class with read-only properties and a parameterless constructor:

```csharp
using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Wallet.Receipt
{
	/// <summary>
	/// Navigation arguments for the receipt page.
	/// </summary>
	public class ReceiptNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates empty arguments, as required by the navigation service.
		/// </summary>
		public ReceiptNavigationArgs()
			: this(null)
		{
		}

		/// <summary>
		/// Creates arguments for a transaction.
		/// </summary>
		/// <param name="TransactionId">ID of the transaction to show.</param>
		public ReceiptNavigationArgs(string? TransactionId)
		{
			this.TransactionId = TransactionId;
		}

		/// <summary>
		/// ID of the transaction to show.
		/// </summary>
		public string? TransactionId { get; }
	}
}
```

How the arguments reach the page:

- `GoToAsync` stores the arguments as the latest arguments before it creates the page, so `PopLatestArgs<TArgs>()` in the page or view model constructor returns them. Call it once: it clears what it returns.
- It returns `null` when the page was opened without arguments of that type, for example with plain `GoToAsync(Route)`. Pages must cope with that.
- A `UniqueId` passed to `GoToAsync` ends up in `Args.UniqueId`, so a page can tell which instance it is. [`ChatViewModel`](../NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatViewModel.cs) reads it this way.

### Wait for a page, or get a result back

`GoToAsync` completes when the transition has finished. The new page's `OnInitializeAsync` may still be running, and `OnAppearingAsync` runs after that. To wait until the page has appeared, await `Args.GetNavigationCompletionTask()` on the arguments you passed. It completes for the route-based `GoToAsync` and `SetRootAsync<TArgs>` overloads.

There is no built-in "page result". The pattern in the app is to put a `TaskCompletionSource` on the arguments, await it after navigating, and let the page's view model set it before it goes back. [`QrService`](../NeuroAccessMaui/Services/UI/QR/QrService.cs) does this with [`ScanQrCodeNavigationArgs.QrCodeScanned`](../NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodeNavigationArgs.cs), and [`VerifyCodeViewModel`](../NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodeViewModel.cs) sets its result when the page closes. For a short choice, a popup that returns a value is usually simpler (see [Show a popup and await its result](development/popups.md#show-a-popup-and-await-its-result)).

### Back methods

The [`BackMethod`](../NeuroAccessMaui/Services/UI/BackMethod.cs) passed to `GoToAsync` decides how many pages a later back press from the new page removes:

| Value | Back from the new page |
| --- | --- |
| `Inherited` (default) | Uses the back method of the nearest earlier page that set one, or `Pop` if none did. |
| `Pop` | Removes the new page. |
| `Pop2` | Removes the new page and the one below it. |
| `Pop3` | Removes three pages. |
| `CurrentPage` | Meant to return to the page that started the flow, also from later pages opened with `Inherited`. Today it behaves like `Pop` (see [Known issues](#known-issues)). |
| `PopToRoot` | Not handled. Behaves like `Pop`. Call `PopToRootAsync` instead. |

For example, after a contract has been created, [`NewContractViewModel`](../NeuroAccessMaui/UI/Pages/Contracts/NewContract/NewContractViewModel.cs) opens the contract with `BackMethod.Pop3`, so back from the contract skips the creation pages.

### Check the return path

Imagine opening a form from a document scan. The form uses `Pop2` so Back skips the scanner. A camera opened from that form with `Inherited` also pops two screens. Pass `BackMethod.Pop` explicitly when Back from the camera must return to the form. [BackRouteTests](../tests/NeuroAccessMaui.UnitTests/Navigation/BackRouteTests.cs) covers both cases.

### The navigation API

All methods are on [`INavigationService`](../NeuroAccessMaui/Services/UI/INavigationService.cs):

| Member | What it does |
| --- | --- |
| `GoToAsync(string Route)` | Pushes the page for the route, with default arguments. |
| `GoToAsync(string Route, BackMethod BackMethod, string? UniqueId = null)` | The same, with a back method. |
| `GoToAsync<TArgs>(string Route, TArgs? Args)` | Pushes the page with navigation arguments. |
| `GoToAsync<TArgs>(string Route, TArgs? Args, BackMethod BackMethod, string? UniqueId = null)` | The same, with a back method. |
| `GoToAsync(BaseContentPage Page)` | Pushes a page instance you created yourself. No arguments are stored. |
| `SetRootAsync(string Route)`, `SetRootAsync<TArgs>(string Route, TArgs? Args)`, `SetRootAsync(BaseContentPage Page)` | Replaces the whole stack with one page. Back cannot return to the removed pages. |
| `ReplaceStackAsync(IReadOnlyList<BaseContentPage> Pages)` | Replaces the whole stack with new pages, the root first, and shows the last one at once without a transition. The pages under it are initialized but not shown. Removed pages are cleaned up as with `SetRootAsync`. |
| `GoBackAsync()` | Goes back as far as the current page's back method says. Does nothing on the root page. |
| `PopToRootAsync()` | Removes every page above the root. |
| `CurrentPage` | The page on top of the stack, or `null` before the first `SetRootAsync`. |
| `PopLatestArgs<TArgs>()` | Returns the arguments of the latest navigation and clears them. |

Every navigation uses the cross-fade page transition. The `Animated` property on `NavigationArgs` and the slide values of `TransitionType` are not used by `NavigationService`.

## Page lifecycle

`BaseContentPage` implements [`ILifeCycleView`](../NeuroAccessMaui/UI/Pages/ILifeCycleView.cs). The services call these methods instead of the MAUI `OnAppearing` and `OnDisappearing` methods:

| Method | When | What `BaseContentPage` does |
| --- | --- | --- |
| `OnInitializeAsync` | Once, the first time the page is shown | Forwards to the view model. |
| `OnAppearingAsync` | Each time the page becomes the visible page, including after back | Calls the view model's `OnAppearingAsync`, then `RestoreState`, then raises `OnBeforeAppearing`. |
| `OnDisappearingAsync` | Each time it stops being the visible page | Calls `SaveState`, then the view model's `OnDisappearingAsync`, then raises `OnAfterDisappearing`. |
| `OnDisposeAsync` | Once, when the page is removed from the stack | Forwards to the view model. The page is then disposed if it implements `IDisposable` or `IAsyncDisposable`. |

`BaseViewModel` passes each call on to its child view models (see `AddChildViewModel`). Override the view model methods for state and subscriptions, and the page methods only for visual work.

When you go to a page:

```mermaid
sequenceDiagram
    participant Caller
    participant Nav as NavigationService
    participant Shell as CustomShell
    participant Old as Current page
    participant New as New page
    Caller->>Nav: GoToAsync(Route, Args)
    Nav->>New: Create (constructor reads the arguments)
    Nav->>Shell: ShowScreen(New)
    Shell->>Shell: Cross-fade the page slots
    Shell->>Old: OnDisappearingAsync()
    Nav->>New: OnInitializeAsync(), first time only
    Nav-->>Caller: GoToAsync completes
    Nav->>New: OnAppearingAsync(), dispatched
```

When you go back, the target page gets `OnAppearingAsync` again (not `OnInitializeAsync`), the page you leave gets `OnDisappearingAsync`, and after the transition every removed page gets `OnDisposeAsync` and is disposed. `SetRootAsync`, `ReplaceStackAsync` and `PopToRootAsync` clean up the removed pages the same way.

Pages are created again on every navigation (they are registered as transient), so do not keep state in a page instance between visits. Use the view model's `SaveState` and `RestoreState`, or a service.

## Back handling

### Software back

Bind the back button in a page header to `GoBackCommand`, which `BaseViewModel` generates from its virtual `GoBack` method:

```xml
<controls:SvgButton
	Command="{Binding GoBackCommand}" />
```

From code, call `await ServiceRef.NavigationService.GoBackAsync();`.

### Hardware back

On Android, `CustomShell.OnBackButtonPressed` routes the press:

```mermaid
flowchart TD
    Press[Back pressed] --> Popup{Popup open?}
    Popup -- yes --> ClosePopup[PopupService closes the top popup if CloseOnBackButton is true]
    Popup -- no --> Toast{Toast visible?}
    Toast -- yes --> HideToast[The shell hides the toast]
    Toast -- no --> Handle[NavigationService.HandleBackAsync]
    Handle --> PageHandler{Page or its view model handles it?}
    PageHandler -- yes --> Done[Handled]
    PageHandler -- no --> GoBack[GoBackAsync]
```

`HandleBackAsync` first asks the page, then its view model, if they implement [`IBackButtonHandler`](../NeuroAccessMaui/Services/UI/IBackButtonHandler.cs). Every `BaseViewModel` does: it runs `GoBackCommand` and returns `true`. So a hardware back press and a software back button both end in the view model's `GoBack` method. Presses that arrive while a navigation is running are ignored.

The shell always consumes the press. On the root page nothing happens, and the app does not close or move to the background.

### Customizing back

Override `GoBack` in the view model. That covers both kinds of back. [`SettingsViewModel`](../NeuroAccessMaui/UI/Pages/Main/Settings/SettingsViewModel.cs) restarts the app instead when a setting needs it:

```csharp
/// <inheritdoc/>
public override async Task GoBack()
{
	if (this.RestartNeeded)
		await App.StopAsync();
	else
		await base.GoBack();
}
```

[`OnboardingViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingViewModel.cs) uses the same override to step back between onboarding steps. Prefer this over implementing `IBackButtonHandler` on a page, because the handler runs inside the navigation queue (see [queue behavior](#avoid-a-stalled-transition)).

## Avoid a stalled transition

Navigation and popups each serialize their work. A callback that waits for another operation on its own queue can block that queue indefinitely.

| Callback | Keep out of the callback |
| --- | --- |
| Page disappearance, disposal or a page back handler | Awaiting a second navigation |
| Popup initialization, appearance, disappearance, pop or disposal | Awaiting another operation on the same popup service |

Prefer initiating the next operation from a command or after the first operation completes. A command that awaits `PushAsync` stays busy for the entire popup lifetime. Set placement and margins in `PopupOptions` because those values replace the XAML defaults.

## Layout and transitions

Use [safe areas and keyboard insets](development/layout.md) for the page and its overlays. The [shell reference](reference/presentation.md) explains how requests become visible pages. For transitions, see [Animations](animations.md).

## Known issues

- `BackMethod.CurrentPage` and `BackMethod.PopToRoot` both produce a one-level relative route. Use `PopToRootAsync` to return directly to the root.
- A page that ignores safe areas can also place its popup or toast under the status bar. Check both layers on a device with a cutout.
- Hardware Back can hide the toast before the service's timer updates `HasActiveToast`. Avoid using that flag to decide whether a page can navigate.
- `IShellPresenter.ShowScreen` and the concrete shell have different default transitions. Pass an explicit transition when calling the presenter directly.

---

[All documentation](README.md)
