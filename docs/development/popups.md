# Popups, alerts and toasts

For a standard question, use [AlertService](#alerts-and-prompts). For a short confirmation, use a [toast](#toasts). Create a custom popup when a user needs to interact with a view before returning to the same page.

## Popups

### Building blocks

| Type | Role |
| --- | --- |
| [`BasePopupView`](../../NeuroAccessMaui/UI/Popups/BasePopupView.cs) | A full-screen surface that places its `PopupContent` by `Placement`, `AnchorPoint`, `PopupMargin` and `PopupPadding`, and raises `BackgroundTapped` for taps outside the content. Implements `ILifeCycleView`. |
| [`BasicPopup`](../../NeuroAccessMaui/UI/Popups/BasicPopup.cs) | A `BasePopupView` with a card (`Border` with the `PopupBorder` style). Its XAML content goes in the card. `CardWidthFraction` (default 0.875) and `CardMaxHeightFraction` (default 0.8) size it. |
| [`BasePopup`](../../NeuroAccessMaui/UI/Popups/BasePopup.cs) | A `BasicPopup` kept from the move away from Mopups. It only adds `CustomContent` as another name for the card content. All popups in the app use it. |
| [`BasePopupViewModel`](../../NeuroAccessMaui/UI/Popups/BasePopupViewModel.cs) | Base view model. `OnPopAsync` runs when the popup is dismissed for any reason, and the `Popped` task completes after it. |
| [`ReturningPopupViewModel<TReturn>`](../../NeuroAccessMaui/UI/Popups/ReturningPopupViewModel.cs) | A popup view model with a result. Set it with `TrySetResult`. If the popup closes without a result, the result is `default`. |
| [`PopupOptions`](../../NeuroAccessMaui/Services/UI/Popups/PopupOptions.cs) | How a popup is shown and dismissed. |
| [`PopupPlacement`](../../NeuroAccessMaui/UI/Popups/PopupPlacement.cs) | `Center`, `Top`, `Bottom`, `Left`, `Right`, `Anchor`, `Fill` and the four corners. |

A minimal popup in XAML, with its content inside the card:

```xml
<base:BasePopup
	x:Class="NeuroAccessMaui.UI.Popups.Receipt.ReceiptPopup"
	x:DataType="viewmodel:ReceiptPopupViewModel"
	xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
	xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
	xmlns:l="clr-namespace:NeuroAccessMaui.Services.Localization"
	xmlns:base="clr-namespace:NeuroAccessMaui.UI.Popups"
	xmlns:viewmodel="clr-namespace:NeuroAccessMaui.UI.Popups.Receipt"
	xmlns:controls="clr-namespace:NeuroAccessMaui.UI.Controls">
	<VerticalStackLayout
		Spacing="{DynamicResource MediumSpacing}">
		<Label
			Style="{DynamicResource PageTitleLabel}"
			Text="{l:Localize Confirm}" />
		<controls:TextButton
			Command="{Binding CloseCommand}"
			Style="{DynamicResource FilledTextButton}"
			LabelData="{l:Localize Close}" />
	</VerticalStackLayout>
</base:BasePopup>
```

### Showing a popup

[`IPopupService`](../../NeuroAccessMaui/Services/UI/Popups/IPopupService.cs) has these overloads:

| Overload | Creates |
| --- | --- |
| `PushAsync<TPopup>(Options)` | The view from dependency injection. |
| `PushAsync<TPopup, TViewModel>(Options)` | The view and the view model from dependency injection. |
| `PushAsync<TPopup, TViewModel>(ViewModel, Options)` | The view from dependency injection, bound to your view model. |
| `PushAsync<TPopup, TViewModel, TReturn>(Options)` and `PushAsync<TPopup, TViewModel, TReturn>(ViewModel, Options)` | The same, for a `ReturningPopupViewModel<TReturn>`. Returns the result. |
| `PushAsync(ContentView Popup, Options)` | Nothing. Shows the instance you pass. |

Types that the service resolves must be registered in `RegisterPages` in [`PageAppExtension`](../../NeuroAccessMaui/UI/PageAppExtension.cs), under the popups section.

The overloads without a result complete when the popup is closed, not when it is shown. If you do not want to wait, discard the task on purpose: `_ = ServiceRef.PopupService.PushAsync(Popup);`. The overloads with a result complete as soon as the view model sets its result, which is usually just before it pops.

To close the top popup, call `PopAsync`. When a popup closes itself after asynchronous work, call `PopIfTopAsync(this)` from its view model instead, so it never closes another popup that was pushed on top in the meantime. `HasOpenPopups` and the `PopupStackChanged` event tell you whether any popup is open.

### Show a popup and await its result

The view model derives from `ReturningPopupViewModel<TReturn>`, sets the result, then pops. A static helper keeps the call site short. This is trimmed from [`SigningBlockersViewModel`](../../NeuroAccessMaui/UI/Pages/Contracts/SigningBlockers/SigningBlockersViewModel.cs):

```csharp
public partial class SigningBlockersViewModel : ReturningPopupViewModel<bool>
{
	/// <summary>
	/// Shows the sheet, and waits until the user closes it or chooses an action.
	/// </summary>
	/// <param name="Blockers">What stops the user from signing.</param>
	/// <returns>True if the user chose an action.</returns>
	public static async Task<bool> ShowAsync(IEnumerable<ContractSigningBlocker> Blockers)
	{
		SigningBlockersViewModel ViewModel = new(Blockers);
		return await ServiceRef.PopupService.PushAsync<SigningBlockersPopup, SigningBlockersViewModel, bool>(ViewModel);
	}

	[RelayCommand]
	private async Task CloseAsync()
	{
		this.TrySetResult(false);
		await ServiceRef.PopupService.PopAsync();
	}
}
```

The caller then writes `bool ActionChosen = await SigningBlockersViewModel.ShowAsync(Blockers);`. If the user dismisses the popup with the back button or a background tap, the result is `default`, which is `false` here. Override `OnPopAsync` if a dismissal needs another result. Setting the result does not close the popup by itself.

### Popup options

| Option | Default | Effect |
| --- | --- | --- |
| `ShowTransition` | `Scale` | `None`, `Fade`, `Scale` or `SlideUp`. |
| `HideTransition` | `Fade` | The same values. |
| `OverlayOpacity` | 0.7 | Opacity of the black backdrop, clamped to 0 to 1. |
| `CloseOnBackgroundTap` | `true` | A tap outside the content closes the popup. |
| `DisableBackgroundTap` | `false` | Turns background taps off, whatever `CloseOnBackgroundTap` says. |
| `CloseOnBackButton` | `true` | The hardware back button closes the popup. |
| `IsBlocking` | `false` | See below. |
| `Placement`, `AnchorPoint`, `Margin`, `Padding` | `Center`, none, 0, 0 | Where the content sits. Copied onto the `BasePopupView` when the popup is pushed. |

The service copies `Placement`, `AnchorPoint`, `Margin`, `Padding` and the background tap setting onto every `BasePopupView` when it is pushed, so values set in the popup's XAML or constructor are replaced. Set them in the options:

```csharp
PopupOptions Options = new()
{
	Placement = PopupPlacement.Bottom,
	ShowTransition = PopupTransition.SlideUp,
	HideTransition = PopupTransition.SlideUp
};

await ServiceRef.PopupService.PushAsync(new NoteCommandPopup(ViewModel), Options);
```

`PopupOptions.CreateModal(overlayOpacity, closeOnBackButton)` returns options for a blocking popup. A blocking popup:

- Closes every popup that is already open, blocking or not, before it is shown.
- Never closes on a background tap.
- Gets an overlay opacity of at least 0.3 (lower values become 0.7).
- Still closes on the back button unless `CloseOnBackButton` is `false`.

A popup pushed while a blocking popup is open is stacked on top of it as usual.

### Popup lifecycle

When a popup is pushed, the service calls `OnInitializeAsync` on the view and the view model, shows the popup, then calls `OnAppearingAsync` on both. When it is dismissed (by `PopAsync`, a background tap or the back button), it calls `OnDisappearingAsync` on both, then the view model's `OnPopAsync`, plays the hide transition, then calls `OnDisposeAsync` on both and disposes the view model if it is disposable. Popup view models do not get `RestoreState` and `SaveState`.

### Alerts and prompts

For a message, question or prompt, use [`IAlertService`](../../NeuroAccessMaui/Services/UI/Alerts/IAlertService.cs) through `ServiceRef.AlertService`: `AskAsync`, `ConfirmAsync`, `ShowNoticeAsync`, `ShowErrorAsync`, `ShowExceptionAsync` and `PromptAsync`. Alerts show one at a time in the app's own sheet in `CustomShell`, above the page and any popup, and do not go through `PopupService`. For a short note that something was done or copied, use the `ShowDoneAsync` toast instead. See [Services](../services.md).

## Toasts

A toast is a short message over the current page. Only one is shown at a time. Showing a new toast replaces the current one.

### Show a toast

For a text message, use the `ShowTextAsync` extension in [`ToastServiceExtensions`](../../NeuroAccessMaui/Services/UI/Toasts/ToastServiceExtensions.cs). It creates a [`NotificationToastView`](../../NeuroAccessMaui/UI/Controls/Toasts/NotificationToastView.xaml.cs) on the main thread, logs errors instead of throwing, and does nothing while no page is shown yet:

```csharp
await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.TokenCreated)]);
```

The optional second parameter is a `Func<Task>` to run when the user taps the toast. The toast is hidden first.

To show your own view or change the options, call `ShowAsync` on [`IToastService`](../../NeuroAccessMaui/Services/UI/Toasts/IToastService.cs). Create the view on the main thread. [`ContractOrchestratorService`](../../NeuroAccessMaui/Services/Contracts/ContractOrchestratorService.cs) does this for notification toasts:

```csharp
await ServiceRef.ToastService.ShowAsync(Toast, new ToastOptions()
{
	Duration = TimeSpan.FromSeconds(6)
});
```

| [`ToastOptions`](../../NeuroAccessMaui/Services/UI/Toasts/ToastOptions.cs) | Default | Effect |
| --- | --- | --- |
| `ShowTransition`, `HideTransition` | `SlideFromTop` | `Fade`, `SlideFromTop` or `SlideFromBottom`. `SlideFromTop` on a bottom toast slides from the bottom. |
| `Placement` | `Top` | `Top` or `Bottom`. |
| `AutoDismiss` | `true` | Hide the toast after `Duration`. |
| `Duration` | 3 seconds | How long the toast stays. |

`ShowAsync` completes when the toast is shown. `HideAsync` hides it early. `HasActiveToast` and the `ToastChanged` event report the current state. When no popup is open, the hardware back button hides a visible toast instead of going back.

Check [keyboard insets](layout.md#keyboard-insets) before adding padding to a popup. The shell already adjusts overlays when the keyboard opens.

---

[All documentation](../README.md)
