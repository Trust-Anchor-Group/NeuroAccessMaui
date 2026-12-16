# Light and dark themes

Use a shared color key for anything that should change with the theme. A [provider banner](../branding.md) can supply separate images for each theme. The palettes ship with the app.

## The app's colors

The app's colors are [`Light.xaml`](../../NeuroAccessMaui/Resources/Styles/Light.xaml) and [`Dark.xaml`](../../NeuroAccessMaui/Resources/Styles/Dark.xaml), each with a small code-behind file that marks it as a theme dictionary. Both define the same set of keys, which a unit test checks. [`App.xaml`](../../NeuroAccessMaui/App.xaml) merges the light dictionary as the base layer, and `ThemeService` merges one theme dictionary on top: nothing extra for the light theme, or `Dark.xaml` for the dark theme. Switching theme swaps the top dictionary, and every `DynamicResource` reference updates at once.

The user picks Light, Dark or the system theme in Settings, and the choice is stored in the profile. When the user follows the system theme, the app switches at once when the phone does.

The `Resources/Styles` folder also holds [`Colors.xaml`](../../NeuroAccessMaui/Resources/Styles/Colors.xaml), [`colors-light.xaml`](../../NeuroAccessMaui/Resources/Styles/colors-light.xaml) and [`colors-dark.xaml`](../../NeuroAccessMaui/Resources/Styles/colors-dark.xaml), older output of the color generator. The app does not merge these files, and they can drift from `Light.xaml` and `Dark.xaml`.

## Use a color in a view

- In XAML, refer to colors with `{DynamicResource Key}`, for example `TextColor="{DynamicResource ContentPrimaryWL}"`. A static reference is resolved once and never follows a theme switch.
- Do not hard-code color values, and do not use `AppThemeBinding` with literal colors. The theme dictionaries already switch between light and dark.
- In C#, bind a property to a key with `SetDynamicResource`, as [`CompositeInputView`](../../NeuroAccessMaui/UI/Controls/Inputs/CompositeInputView.cs) does with `this.hintLabel.SetDynamicResource(Label.TextColorProperty, "ContentSecondaryWL")`.
- [`AppColors`](../../NeuroAccessMaui/UI/AppColors.cs) and `AppStyles.TryGetResource<Color>()` return a color value, not a reference. A control that gets such a value does not update when the theme changes. Prefer dynamic resources; when a binding picks the color, bind its key: `StatusColorKey` on `kit:Avatar`, or `theme:ThemeColor.Text` on a label.
- Code that draws with color values or picks images by theme listens to `ServiceRef.ThemeService.ThemeApplied`, raised on the main thread after another theme's colors are applied.
- To change the theme, call `ServiceRef.ThemeService.SetTheme(AppTheme.Dark)`. It stores the choice in the profile and swaps the theme dictionary. Setting `Application.Current.UserAppTheme` directly does not swap the dictionaries.
- When you add a color key, add it to both `Light.xaml` and `Dark.xaml`.

## Choose an image

For a provider image, follow [HomeViewModel](../../NeuroAccessMaui/UI/Pages/Main/HomeViewModel.cs). Look up the light or dark ID using the effective `RequestedTheme`, then notify the binding when branding loads and when the theme changes. `UserAppTheme` can be `Unspecified` when the user follows the system setting.

In XAML, show the image with `UriImage` and give it a bundled fallback. The control handles caching and SVG conversion.

```xml
<controls:UriImage
	HeightRequest="120"
	WidthRequest="120"
	Aspect="AspectFit"
	ErrorPlaceholder="{AppThemeBinding Light=neuro_access_logo_light.png, Dark=neuro_access_logo_dark.png}"
	Source="{Binding BannerUri}" />
```

Here `controls` maps to `clr-namespace:NeuroAccessMaui.UI.Controls`. For a new image slot, add its ID to `Constants.Branding`, and document where providers can use it.

Check the view in both themes and with no descriptor. Run the [theme tests](../../tests/NeuroAccessMaui.UnitTests/Theme) when changing resource keys.

---

[All documentation](../README.md)
