# Register a custom animation

Check the [built-in keys](../animations.md#built-in-keys) first. If you need a new effect, register a descriptor and reuse an executor when possible.

## How an animation is resolved

1. The coordinator builds a fresh context. Platform defaults to the current device. Theme and viewport values come from the caller. Motion preferences come from `IMotionSettings`.
2. The registry searches only the requested kind, view or transition. It tries `Key.Platform.Theme`, `Key.Platform`, `Key.Theme` and finally `Key`. A theme-specific entry needs an explicit theme.
3. On a match, the factory builds an executor and the coordinator runs it on the main thread. The executor handles reduced motion and cancellation.
4. The completion callback runs on success or a missing key. If the executor throws, the coordinator reports the failure or cancellation and rethrows.

## Registering a custom animation

1. Add a key to `AnimationKeys`, in a nested class for your area:

   ```csharp
   /// <summary>
   /// Keys for popup content animations.
   /// </summary>
   public static class Popups
   {
   	/// <summary>
   	/// Bouncy entrance for celebratory popups.
   	/// </summary>
   	public static AnimationKey BounceIn { get; } = new AnimationKey("Popups.BounceIn");
   }
   ```

2. Register a descriptor in `AnimationCatalog`, from a private method that `RegisterDefaults` calls:

   ```csharp
   private static void RegisterPopupContentAnimations(IAnimationRegistry Registry)
   {
   	TimeSpan Duration = TimeSpan.FromMilliseconds(250);
   	Easing SpringEasing = Easing.SpringOut;

   	Registry.Register(new ViewAnimationDescriptor(
   		AnimationKeys.Popups.BounceIn,
   		Duration,
   		SpringEasing,
   		_ => new CompositeViewAnimation(
   			AnimationCompositionMode.Parallel,
   			new List<IViewAnimation>
   			{
   				new FadeAnimation(Duration, SpringEasing, 0, 1),
   				new ScaleAnimation(Duration, SpringEasing, 0.7, 1)
   			})));
   }
   ```

3. Play it with `PlayAsync(AnimationKeys.Popups.BounceIn, Target)`.

Things to know when you register:

- The executor carries the duration and easing that are actually used. The descriptor's `Duration` and `Easing` are not read when the animation plays (the duration must still be positive). Keep both the same so the catalog stays readable.
- The factory runs on every play, so it can use the context. `TranslateAnimation` takes `(Duration, Easing, FromX, FromY, ToX, ToY)`, so an entrance that rises from 40 percent of the viewport height below its place is `Context => new TranslateAnimation(Duration, SpringEasing, null, Context.ViewportHeight * 0.4, 0, 0)`.
- `Register` replaces a descriptor with the same key and scope, so you can also replace a built-in profile.
- The registry is thread-safe, and you can register later through `ServiceHelper.GetService<IAnimationRegistry>()`, but keeping every profile in `AnimationCatalog` makes them easy to find.
- The scope names are joined to the key with dots, so do not end a key with a platform name.

### Scoping by platform or theme

Pass a platform, a theme, or both:

```csharp
Registry.Register(Descriptor, "Android");
Registry.Register(Descriptor, "iOS", "Dark");
```

The platform names are those of `DevicePlatform`: `Android`, `iOS`, `WinUI` and `MacCatalyst`. A theme scope only matches when the caller passes the same `Theme` in `AnimationContextOptions`.

## Writing a custom executor

When the primitives are not enough, write an executor. Follow the built-in ones:

1. Derive from `TimedViewAnimation`, so that `ResolveDurationMilliseconds` applies `DurationOverride` and the duration scale. Implement `IViewAnimation` or `ITransitionAnimation` directly only if you need no duration.
2. When `Context.ReduceMotion` is `true` and `Options?.ForceMotion` is not `true`, set the end state and return.
3. Run the MAUI animation through `AnimationRunner.RunAsync`, so the token can cancel it. Use the `*Async` animation methods, such as `FadeToAsync`. The older methods have been obsolete since .NET 10.
4. Set the end state in a `finally` block on the main thread, so a cancelled animation does not leave the view halfway.
5. Do not use `ConfigureAwait(false)` before you touch the view. The coordinator starts executors on the main thread, and property changes must stay there.

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace NeuroAccessMaui.Animations
{
	/// <summary>
	/// Rotates a view to an angle.
	/// </summary>
	public sealed class RotateAnimation : TimedViewAnimation
	{
		private readonly double? fromRotation;
		private readonly double toRotation;

		/// <summary>
		/// Creates a rotation animation.
		/// </summary>
		/// <param name="Duration">Base duration, scaled by the motion settings.</param>
		/// <param name="Easing">Easing function.</param>
		/// <param name="FromRotation">Start angle in degrees, or null to start from the current angle.</param>
		/// <param name="ToRotation">End angle in degrees.</param>
		public RotateAnimation(TimeSpan Duration, Easing Easing, double? FromRotation, double ToRotation)
			: base(Duration, Easing)
		{
			this.fromRotation = FromRotation;
			this.toRotation = ToRotation;
		}

		/// <inheritdoc/>
		public override async Task RunAsync(VisualElement Target, IAnimationContext Context, AnimationOptions? Options, CancellationToken Token)
		{
			ArgumentNullException.ThrowIfNull(Target);
			ArgumentNullException.ThrowIfNull(Context);

			if (Context.ReduceMotion && Options?.ForceMotion != true)
			{
				Target.Rotation = this.toRotation;
				return;
			}

			if (this.fromRotation.HasValue)
				Target.Rotation = this.fromRotation.Value;

			uint DurationMs = this.ResolveDurationMilliseconds(Context, Options);

			try
			{
				await AnimationRunner.RunAsync(Target, _ => Target.RotateToAsync(this.toRotation, DurationMs, this.Easing), Token);
			}
			finally
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					Target.Rotation = this.toRotation;
				});
			}
		}
	}
}
```

Register it with a descriptor like any other executor.

## Source reference

Callers ask for an animation by key. The registry turns the key into an executor, and the coordinator runs it with a context that carries the screen size and the motion settings.

| Type | Role |
| --- | --- |
| [`AnimationKey`](../../NeuroAccessMaui/Animations/AnimationKey.cs) | A strongly typed animation ID, such as `Shell.PageCrossFade`. A string converts to it implicitly. |
| [`AnimationKeys`](../../NeuroAccessMaui/Animations/AnimationKeys.cs) | The built-in keys, grouped in the nested classes `Shell`, `NavigationBars` and `ViewSwitcher`. |
| [`ViewAnimationDescriptor`, `TransitionAnimationDescriptor`](../../NeuroAccessMaui/Animations/AnimationDescriptor.cs) | A key, a nominal duration and easing, optional metadata, and a factory that creates an executor for a given context. |
| [`IAnimationRegistry`, `AnimationRegistry`](../../NeuroAccessMaui/Animations/AnimationRegistry.cs) | A thread-safe catalog of descriptors, optionally scoped by platform and theme. |
| [`AnimationCatalog`](../../NeuroAccessMaui/Animations/AnimationCatalog.cs) | Registers the built-in descriptors in `RegisterDefaults`. |
| [`IAnimationCoordinator`, `AnimationCoordinator`](../../NeuroAccessMaui/Animations/IAnimationCoordinator.cs) | The entry point. `PlayAsync` and `PlayTransitionAsync` play an animation, and `AnimationEvent` reports what happened. |
| [`IAnimationContext`, `AnimationContextOptions`, `AnimationContextProvider`](../../NeuroAccessMaui/Animations/AnimationContext.cs) | The snapshot an executor sees: platform, theme, safe area, keyboard inset, viewport size, reduce motion and duration scale. |
| [`AnimationOptions`](../../NeuroAccessMaui/Animations/AnimationOptions.cs) | Settings for one play: `DurationOverride`, `ForceMotion` and a `Completed` callback. |
| [`IViewAnimation`, `ITransitionAnimation`](../../NeuroAccessMaui/Animations/IViewAnimation.cs) | The executor contracts. A view animation has one target. A transition has an entering and an exiting view. |
| [`TimedViewAnimation`](../../NeuroAccessMaui/Animations/TimedViewAnimation.cs) | Base class for executors with a duration. Applies the duration override and the duration scale. |
| [`FadeAnimation`](../../NeuroAccessMaui/Animations/FadeAnimation.cs), [`ScaleAnimation`](../../NeuroAccessMaui/Animations/ScaleAnimation.cs), [`TranslateAnimation`](../../NeuroAccessMaui/Animations/TranslateAnimation.cs) | The primitive executors. Each takes an optional start value and an end value. |
| [`CompositeViewAnimation`](../../NeuroAccessMaui/Animations/CompositeViewAnimation.cs) | Runs several view animations on one target, in parallel or in sequence. |
| [`TransitionAnimation`](../../NeuroAccessMaui/Animations/TransitionAnimation.cs) | Runs an enter animation and an exit animation (and an optional one on a shared view) in parallel. |
| [`AnimationRunner`](../../NeuroAccessMaui/Animations/AnimationRunner.cs) | Runs an animation and cancels the target's MAUI animations when the token is cancelled. |
| [`IMotionSettings`, `MotionSettings`](../../NeuroAccessMaui/Animations/IMotionSettings.cs) | The app-wide reduce-motion flag and duration multiplier. |
| [`MotionPreferences`](../../NeuroAccessMaui/Animations/MotionPreferences.cs) | A static helper for views that animate on their own. |
| [`AnimationEvent`](../../NeuroAccessMaui/Animations/AnimationEvent.cs) | Diagnostic event data. |

`RegisterTypes` in [`PageAppExtension`](../../NeuroAccessMaui/UI/PageAppExtension.cs) registers `IMotionSettings`, `IAnimationRegistry` (created with `AnimationCatalog.RegisterDefaults`), `IAnimationContextProvider` and `IAnimationCoordinator`, all as singletons.

Two parts of the app play animations through the coordinator: [`CustomShell`](../../NeuroAccessMaui/Services/UI/CustomShell.cs), for pages, popups and toasts, and [`ViewSwitcher`](../../NeuroAccessMaui/UI/Controls/Tabs/ViewSwitcher.cs), for the tabs on the main page. Other controls, such as `TabNavigationHost`, `BottomSheetView` and `Badge`, animate themselves with the MAUI animation methods and check `MotionPreferences` (see [Motion settings and accessibility](../animations.md#motion-settings-and-accessibility)).

```mermaid
flowchart LR
    Caller[CustomShell, ViewSwitcher or your code] -->|PlayAsync or PlayTransitionAsync| Coord[AnimationCoordinator]
    Coord -->|CreateContext| Ctx[AnimationContextProvider]
    Ctx --> Motion[IMotionSettings]
    Coord -->|look up key| Reg[AnimationRegistry]
    Reg -->|factory| Exec[Executor]
    Coord -->|run on the main thread| Exec
    Coord -->|AnimationEvent| Listeners[Diagnostics]
```

---

[All documentation](../README.md)
