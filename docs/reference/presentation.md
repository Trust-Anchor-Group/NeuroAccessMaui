# How the shell presents a page

Start with [navigation](../navigation.md) to add a screen. Use this reference to trace a request that reaches the shell but fails to display.

The app does not use MAUI `Shell` or `NavigationPage`. The window's root page is [`CustomShell`](../../NeuroAccessMaui/Services/UI/CustomShell.cs), a `ContentPage` that implements [`IShellPresenter`](../../NeuroAccessMaui/Services/UI/IShellPresenter.cs). It hosts every screen of the app in one layout. A "page" in this app is a [`BaseContentPage`](../../NeuroAccessMaui/UI/Pages/BaseContentPage.cs), which derives from `ContentView`, not from `Page`.

Three services decide what is shown, and `CustomShell` draws it:

| Component | Role |
| --- | --- |
| [`NavigationService`](../../NeuroAccessMaui/Services/UI/NavigationService.cs) (`ServiceRef.NavigationService`) | Keeps the stack of pages and their navigation arguments, runs page lifecycle callbacks and handles back presses. |
| [`PopupService`](../../NeuroAccessMaui/Services/UI/Popups/PopupService.cs) (`ServiceRef.PopupService`) | Keeps a stack of popups, creates them from dependency injection, applies [`PopupOptions`](../../NeuroAccessMaui/Services/UI/Popups/PopupOptions.cs) and returns popup results. |
| [`ToastService`](../../NeuroAccessMaui/Services/UI/Toasts/ToastService.cs) (`ServiceRef.ToastService`) | Shows one toast at a time and hides it after a delay. |
| [`CustomShell`](../../NeuroAccessMaui/Services/UI/CustomShell.cs) | The visual host. Plays transitions through the [animation system](../animations.md), applies safe-area and keyboard insets, and routes the hardware back button. |
| [`IShellPresenter`](../../NeuroAccessMaui/Services/UI/IShellPresenter.cs) | The contract between the services and the host: `ShowScreen`, `ShowPopup`, `HidePopup`, `ShowToast`, `HideToast`, `UpdateBars`, and the `PopupBackgroundTapped` and `PopupBackRequested` events. |
| [`UiPageResolver`](../../NeuroAccessMaui/Services/UI/UiPageResolver.cs) | Finds the presenter from the current window. The services use it instead of the obsolete `Application.MainPage`. |

```mermaid
flowchart TD
    Callers[View models and services] --> Nav[NavigationService]
    Callers --> Pop[PopupService]
    Callers --> Toast[ToastService]
    Nav --> Presenter[IShellPresenter]
    Pop --> Presenter
    Toast --> Presenter
    Presenter --> Shell[CustomShell]
    Keyboard[KeyboardInsetsService] --> Shell
    Shell --> Anim[IAnimationCoordinator]
```

`CustomShell` stacks these layers in one grid, from back to front:

1. A top bar row, two page slots that take turns holding the current page (so the old and new page can cross-fade), and a bottom bar row.
2. The popup overlay: a black backdrop whose opacity follows the top popup, and a host that holds the popup views.
3. The toast layer, with a row at the top and a row at the bottom.

Always go through the services. Never set `Window.Page`, push a MAUI page, or call the presenter directly. Each service runs its work through its own queue on the main thread, one operation at a time, so overlapping transitions cannot happen and the services can be called from any thread.

## Startup

`App.CreateWindow` resolves `CustomShell` from dependency injection, where it is a singleton (a `BootstrapErrorPage` takes its place if startup failed). The shell shows [`LoadingPage`](../../NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.cs) directly, outside the navigation stack. When services are ready, `LoadingPage` calls `SetRootAsync` with `OnboardingPage` or `MainPage`. Until that first call, `ServiceRef.NavigationService.CurrentPage` is `null`.

---

[All documentation](../README.md)
