# Animate a view or transition

A popup should reach the same final position when it slides in, when the user turns off motion and when another action interrupts it. Set the final state in the control or code-behind first.

| What changes | Use | Example |
| --- | --- | --- |
| A view appears or disappears | `PlayAsync` | Fade in a hint with `Shell.ToastShowFade` |
| One view replaces another | `PlayTransitionAsync` | Cross-fade tabs with `ViewSwitcher.CrossFade` |
| The shell shows a page, popup or toast | [Presentation options](development/popups.md#popup-options) | Let the shell run the transition once |
| No built-in effect fits | [Register a descriptor](reference/animations.md#registering-a-custom-animation) | Compose a fade and a scale |

## Playing an animation

Inject [IAnimationCoordinator](../NeuroAccessMaui/Animations/IAnimationCoordinator.cs) when the container creates the view. A control can also resolve it through `ServiceHelper`, as the single-view example does.

### One view

A built-in show profile sets its own start value, so `ToastShowFade` starts from opacity 0. A hide profile starts from the current value.

```csharp
/// <summary>
/// Shows the hint with a fade.
/// </summary>
/// <param name="Hint">The view to show.</param>
/// <param name="Token">Stops the fade.</param>
private async Task ShowHintAsync(View Hint, CancellationToken Token)
{
	IAnimationCoordinator Coordinator = ServiceHelper.GetService<IAnimationCoordinator>();

	Hint.IsVisible = true;
	await Coordinator.PlayAsync(AnimationKeys.Shell.ToastShowFade, Hint, null, null, Token);
}
```

### Two views

Pass the size the profile needs. The slide profiles fall back to a width of 400 without it.

```csharp
AnimationOptions Options = new()
{
	DurationOverride = TimeSpan.FromMilliseconds(200)
};
AnimationContextOptions ContextOptions = new()
{
	ViewportWidth = this.Width > 0 ? this.Width : null
};

await Coordinator.PlayTransitionAsync(AnimationKeys.Shell.PageSlideLeft, Incoming, Outgoing, Options, ContextOptions, Token);
```

### Options

| `AnimationOptions` | Effect |
| --- | --- |
| `DurationOverride` | Replaces the executor's duration. The duration scale is not applied to it. |
| `ForceMotion` | Runs the animation even when motion is reduced. Use it only when the motion carries meaning that a jump would lose. |
| `Completed` | Called after the animation completes, and also when it is skipped. Not called when the executor throws. |

| `AnimationContextOptions` | Effect |
| --- | --- |
| `Platform` | Overrides the platform used for the lookup. |
| `Theme` | Theme name for the lookup. Nothing in the app sets it, so theme-scoped descriptors only match if you pass it. |
| `ViewportWidth`, `ViewportHeight`, `KeyboardInset`, `SafeAreaInsets` | Values the factory and executor can read. They are zero when left out. |

The built-in executors set their end value when they finish, also when the animation is cancelled, so after the `await` the view is in its final state.

## Testing

Try the same interaction three times on a device.

| Run | What to do | Expected result |
| --- | --- | --- |
| Normal | Open and dismiss the view. Repeat with the keyboard visible for a bottom sheet. | The view reaches its final position relative to the visible area. |
| Reduced motion | Enable the [system setting](#motion-settings-and-accessibility), return to the app and repeat. | The same content is immediately visible or hidden. |
| Interrupted | Cancel during playback, then reopen. | No leftover translation, opacity or scale. The next play starts cleanly. |

If nothing moves, inspect `AnimationEvent` before changing the timing. **Skipped** means the registry found no match and the target was left alone. **Completed** can also mean the executor jumped to the end because motion was reduced or a token was cancelled.

## Motion settings and accessibility

[`IMotionSettings`](../NeuroAccessMaui/Animations/IMotionSettings.cs) holds two values:

| Member | Meaning |
| --- | --- |
| `ReduceMotion` | When `true`, executors skip to their end state. |
| `DurationScale` | Multiplies every executor's base duration. 1.0 by default. Not applied to `DurationOverride`. |
| `Update(ReduceMotion, DurationScale)` | Changes both. Throws if `DurationScale` is zero or less. Raises `MotionSettingsChanged` when a value changes. |

`ReduceMotion` mirrors the operating system. `App.SyncMotionSettings` copies `IPlatformSpecific.IsReduceMotionEnabled` into it when the window is created and every time the app returns to the foreground, and keeps the current `DurationScale`:

| Platform | Setting that turns on reduced motion |
| --- | --- |
| Android | Animator duration scale set to off, which "Remove animations" also does. |
| iOS | Reduce Motion in the accessibility settings. |
| Windows | Animation effects turned off. |

There is no in-app setting, so a value you set with `Update` is replaced at the next activation. The context is built on every play, so a change applies to the next animation without any extra work.

### Views that animate on their own

Many controls call `FadeToAsync`, `Animate` or an animated `ScrollToAsync` directly. They must check [`MotionPreferences.ReduceMotion`](../NeuroAccessMaui/Animations/MotionPreferences.cs) and show the settled end state instead:

```csharp
if (MotionPreferences.ReduceMotion)
{
	this.Indicator.Opacity = 1;
	return;
}

await this.Indicator.FadeToAsync(1, 150, Easing.CubicOut);
```

- **Scrolling.** Pass `!MotionPreferences.ReduceMotion` as the final argument to `ScrollToAsync(Element, ScrollToPosition.MakeVisible, ...)`.
- **Loops.** Listen to `MotionSettingsChanged` while loaded. See [IndeterminateProgressLine](../NeuroAccessMaui/UI/Controls/ListCard/IndeterminateProgressLine.cs), [NfcScanVisual](../NeuroAccessMaui/UI/Controls/NfcScan/NfcScanVisual.cs) and [StatusVisual](../NeuroAccessMaui/UI/Controls/StatusVisual/StatusVisual.cs).
- **System animations disabled.** MAUI can call `finished` with the cancelled flag and skip `repeat`. [LogoLoader](../NeuroAccessMaui/UI/Controls/Kit/LogoLoader.cs) handles that callback and checks `Ticker.SystemEnabled` before starting.
- **Design time.** Without a service provider, `MotionPreferences.Settings` is null and `ReduceMotion` defaults to false.

## Built-in keys

`AnimationCatalog.RegisterDefaults` registers these profiles:

| Key | Kind | Animation | Played for |
| --- | --- | --- | --- |
| `Shell.PageCrossFade` | Transition | 300 ms, linear. Fades the new page from 0 to 1 and the old page to 0. | Every `NavigationService` navigation (`TransitionType.Fade`). |
| `Shell.PageSlideLeft`, `Shell.PageSlideRight` | Transition | 250 ms, `CubicOut`. Slides both pages by the viewport width (400 if unknown). | `TransitionType.SwipeLeft` and `SwipeRight`. `NavigationService` does not use them today. |
| `Shell.PopupShowScale` | View | 200 ms, `CubicOut`. Fade from 0 and scale from 0.9 to 1. | `PopupTransition.Scale`, the default show transition. |
| `Shell.PopupHideScale` | View | 150 ms, `CubicIn`. Fade to 0 and scale to 0.9. | `PopupTransition.Scale` on hide. |
| `Shell.PopupShowFade`, `Shell.PopupHideFade` | View | 150 ms. Fade in with `CubicOut`, fade out with `CubicIn`. | `PopupTransition.Fade`. Fade is the default hide transition. |
| `Shell.PopupShowSlideUp` | View | 200 ms, `CubicOut`. Fade in and move up from half the viewport height (200 if unknown). | `PopupTransition.SlideUp` on show. |
| `Shell.PopupHideSlideUp` | View | 150 ms, `CubicIn`. Fade out and move 50 down. | `PopupTransition.SlideUp` on hide. |
| `Shell.ToastShowFade`, `Shell.ToastHideFade` | View | 150 ms fade in or out. | `ToastTransition.Fade`. |
| `Shell.ToastShowSlideTop`, `Shell.ToastHideSlideTop` | View | 150 ms. Fade, and move from or to 40 above. | `ToastTransition.SlideFromTop` on a top toast (the default). |
| `Shell.ToastShowSlideBottom`, `Shell.ToastHideSlideBottom` | View | 150 ms. Fade, and move from or to 40 below. | `ToastTransition.SlideFromBottom`, and `SlideFromTop` on a bottom toast. |
| `ViewSwitcher.CrossFade` | Transition | 250 ms, linear. Cross-fade. | `ViewSwitcher` with its default `CrossFadeViewTransition`. It passes its `TransitionDuration` as `DurationOverride`. |

`AnimationKeys` also defines `Shell.PageSlideHorizontal`, `Shell.PopupFadeScale`, `Shell.ToastSlideTop` and `NavigationBars.SwitchCrossFade`, but nothing registers or plays them. Playing one of them is skipped.

`CustomShell` passes its own width, height and the current keyboard inset in `ContextOptions`, which is what the slide profiles read. It also animates two things without the coordinator: the popup backdrop fade and the padding change when the keyboard opens. Both are applied at once when motion is reduced.

## Custom animations

The [animation reference](reference/animations.md) covers key resolution, custom executors and the registry. Check the [diagnostic output](#diagnostics) first if an effect is missing.

## Diagnostics

`IAnimationCoordinator.AnimationEvent` reports each play with an [`AnimationEvent`](../NeuroAccessMaui/Animations/AnimationEvent.cs) record:

| Stage | Raised when | `Elapsed` |
| --- | --- | --- |
| `Started` | Before the executor runs. | Zero |
| `Completed` | The executor returned. | Run time |
| `Cancelled` | The executor threw an `OperationCanceledException`. `WasCancelled` is `true`. | Run time |
| `Failed` | The executor threw anything else. `Exception` holds it. | Run time |
| `Skipped` | No descriptor matched the key. | Zero |

Nothing in the app listens to the event today. To trace animations while you tune them, subscribe from a place with a clear lifetime and unsubscribe again, because the coordinator is a singleton:

```csharp
private void OnAnimationEvent(object? Sender, AnimationEvent Event)
{
	ServiceRef.LogService.LogDebug("Animation",
		new KeyValuePair<string, object?>("Key", Event.Key.Value),
		new KeyValuePair<string, object?>("Stage", Event.Stage.ToString()),
		new KeyValuePair<string, object?>("ElapsedMs", Event.Elapsed?.TotalMilliseconds));
}
```

The event is raised in the caller's context, usually the main thread, so keep the handler short.

The built-in executors do not throw when their token is cancelled. They stop and jump to the end state, so a cancelled play is reported as `Completed`, and `Options.Completed` runs. You only see `Cancelled` from an executor that throws on cancellation.

---

[All documentation](README.md)
