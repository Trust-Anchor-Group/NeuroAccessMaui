[Neuro-Access](../README.md) / [Handbook](README.md)

# Publish a provider banner

Neuro-Access shows your banner at the bottom of Home. Supply light and dark images in a `BrandingV2` XML descriptor. The app keeps its own colors, ignores `ColorPalettes` and skips the old `Branding` item.

[Publish banners](#publish-banners) / [Plan a rollout](#caching-refresh-and-rollout) / [Diagnose a missing image](#troubleshooting) / [Use a banner in code](#using-theme-colors-and-images-in-app-code)

## Publish banners

1. Prepare the [image variants](#branding-images). Host them at public HTTPS URLs. Use a new path for each release, such as `/branding/v3/`. SVG URLs must end in `.svg`.
2. Save this example as `BrandingV2.xml` and replace the example URLs. You can omit the small banners if you only need Home.

```xml
<?xml version="1.0" encoding="utf-8"?>
<BrandingDescriptor xmlns="https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV2.xsd">
	<Version major="1" minor="0" patch="0" />
	<Images>
		<ImageRef id="banner_large_light" uri="https://example.com/branding/v3/banner-large-light.png" contentType="image/png" width="690" height="690" />
		<ImageRef id="banner_large_dark" uri="https://example.com/branding/v3/banner-large-dark.png" contentType="image/png" width="690" height="690" />
		<ImageRef id="banner_small_light" uri="https://example.com/branding/v3/banner-small-light.svg" contentType="image/svg+xml" />
		<ImageRef id="banner_small_dark" uri="https://example.com/branding/v3/banner-small-dark.svg" contentType="image/svg+xml" />
	</Images>
</BrandingDescriptor>
```

3. From the repository root, validate the file with `xmllint`. Keep the exact root namespace shown above.

```sh
xmllint --noout --schema NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessBrandingV2.xsd BrandingV2.xml
```

4. Using your Neuron's PubSub tools, publish the XML as item **BrandingV2** on node **NeuroAccessBranding**. Allow anonymous reads. Substitute your domain in both checks below.

```sh
curl -i https://example.com/PubSub/NeuroAccessBranding/BrandingV2
curl -I https://example.com/PubSub/NeuroAccessBranding/NoSuchItem
```

The first response should be `200` with a content type and the XML body. The second should be `404`. An HTML login page or a server that rejects `HEAD` requests will break discovery.

5. Sign in on a fresh test profile for this domain. Check Home in both themes after the background refresh. The small banner can appear during account setup only if the device has already cached branding for the domain.

## Branding images

The app looks up these image IDs, defined in [`Constants.Branding`](../NeuroAccessMaui/Constants.cs). The `_light` image is shown when the app uses the light theme and the `_dark` image when it uses the dark theme, so design each for that background.

| ID | Where it shows | Display box (device-independent units) | When the ID is missing |
| --- | --- | --- | --- |
| `banner_large_light`, `banner_large_dark` | End of Home | 120 × 120, aspect fit | The bundled Neuro-Access logo |
| `banner_small_light`, `banner_small_dark` | The "setting up your account" step of sign-up, when branding for the domain is already cached on the phone | 32 high, aspect fit | Nothing |
| `logo_light`, `logo_dark` | Not used yet | | |

Provide images that are sharp on high-density screens: at least 690 × 690 pixels for the large banner, and a wide image of about 4:1 for the small banner (for example 400 × 100 pixels), or SVG files.

## Caching, refresh and rollout

The device caches the descriptor, each image and even the absence of branding. Each cache lasts seven days. The descriptor URL stays fixed. A versioned image URL ensures that a device which receives the new descriptor also fetches the new image.

| Change | What to expect |
| --- | --- |
| First publication | A device that already checked the domain can remember the earlier absence for seven days. |
| Replace images | The next successful descriptor refresh picks up new URLs. Reusing an image URL leaves a second cache to expire. |
| Refresh fails | The previous descriptor can remain in use for another seven days. |
| Withdraw branding | Publish a valid descriptor without images. Removing the item alone can leave stale branding in place. |

> [!WARNING]
> **Clear cache** in Security Settings also deletes local KYC drafts, application records and cached attachments. Use a fresh test profile to check a rollout. Only clear a disposable test profile, then restart the app.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| No change on an existing phone | Look for `Unsupported cached` in the log. Check expiry before republishing. |
| XML downloads but nothing changes | Compare the namespace exactly. An unknown namespace can pass validation yet yield no images. Check for `XmlValidationFailed` and `BrandingXmlValidationBothFailed`. |
| One theme falls back to the app logo | Check the matching `_dark` or `_light` ID, the absolute URL and the image response. A query string after `.svg` prevents SVG conversion. |
| Colors stay the same | This is expected. Providers control images. The app controls the palette. |
| Discovery repeats on an unbranded domain | Verify the missing-item `HEAD` response. A `405` does not establish that the descriptor is absent. |

## The branding descriptor

The root element is `BrandingDescriptor` in the namespace `https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV2.xsd`. Its children must appear in this order: `Version`, then `ColorPalettes`, then `Images`.

| Element or attribute | Schema | What the app does with it |
| --- | --- | --- |
| `Version` with `major`, `minor` and optional `patch` | Required | Nothing. Use it to track your own releases. |
| `ColorPalettes` and its `ColorsUri` elements | Optional | Ignored: the app always uses its own colors. Existing descriptors that still list palettes remain valid. |
| `Images` | Optional | Holds the image references. |
| `ImageRef/@id` | Required, an XML ID | The ID that pages look up. Matched without regard to case. |
| `ImageRef/@uri` | Required | The absolute URL of the image. A relative URL is skipped. |
| `ImageRef/@width`, `@height`, `@contentType` | Optional | Validated, but not used by the app. `contentType` must be `image/png`, `image/jpeg` or `image/svg+xml`, in lower case. |

The root and `ImageRef` elements also accept attributes from other namespaces, which the app ignores.

An `id` must be a valid XML ID: it starts with a letter or underscore and contains no spaces or colons. IDs must be unique in the file. Uniqueness is checked with case, but the app looks IDs up without case, so do not publish two IDs that differ only in case.

## How branding works

A broker publishes a small XML file, the branding descriptor, on its Neuron. The descriptor lists a set of images, each with an ID. [`ThemeService`](../NeuroAccessMaui/Services/Theme/ThemeService.cs) downloads the descriptor, validates it and remembers the image URLs. Pages then ask the service for an image by ID.

| Type | Role |
| --- | --- |
| [`IThemeService`](../NeuroAccessMaui/Services/Theme/IThemeService.cs), implemented by [`ThemeService`](../NeuroAccessMaui/Services/Theme/ThemeService.cs) | Applies the bundled light and dark themes, reads the broker's descriptor and maps image IDs to URLs. Reached through `ServiceRef.ThemeService`. |
| [`ThemeFetchPolicy`](../NeuroAccessMaui/Services/Theme/ThemeFetchPolicy.cs) | How the descriptor is fetched: from cache first, blocking, or forced. |
| [`ThemeApplyOutcome`](../NeuroAccessMaui/Services/Theme/ThemeApplyOutcome.cs) | The result of one attempt to apply the broker's branding. |
| [`XmlSchemaValidationService`](../NeuroAccessMaui/Services/Xml/XmlSchemaValidationService.cs) | Validates descriptors against the schema bundled in [`Resources/Raw/Schemas`](../NeuroAccessMaui/Resources/Raw/Schemas). |
| [`InternetCacheService`](../NeuroAccessMaui/Services/Cache/InternetCache/InternetCacheService.cs) and [`FileCacheManager`](../NeuroAccessMaui/Services/Cache/FileCacheManager.cs) | Download and cache descriptors and images on the device. |
| [`UriImage`](../NeuroAccessMaui/UI/Controls/Images/UriImage.cs) | The control that shows a branding image from its URL, with caching, SVG support and a fallback image. |
| [`Constants.Branding`](../NeuroAccessMaui/Constants.cs) | The image IDs the app looks up. |

## When the app applies branding

Branding is looked up for the broker domain in the user's profile (`TagProfile.Domain`), and only once the profile has finished onboarding.

The deferred startup work in [`App.xaml.cs`](../NeuroAccessMaui/App.xaml.cs) calls `ApplyProviderThemeAsync(ThemeFetchPolicy.BackgroundRefresh)` shortly after the main page has appeared. If that attempt ends in a transient failure, typically a start without network and without a cached descriptor, it runs again at the next foreground activation. With the background refresh policy, one attempt goes like this:

```mermaid
flowchart TD
	Start["ApplyProviderThemeAsync"] --> Marker{"Domain remembered as<br/>having no branding?"}
	Marker -- Yes --> Done["No branding images"]
	Marker -- No --> Cached{"Descriptor in the cache?"}
	Cached -- Yes --> ApplyCached["Use the cached image IDs"]
	ApplyCached --> Expired{"Cache expired?"}
	Expired -- No --> End["Done"]
	Expired -- Yes --> Refresh["Fetch again in the background"]
	Cached -- No --> First["Fetch in the background"]
	Refresh --> Swap["Use the new image IDs<br/>when the fetch succeeds"]
	First --> Swap
```

Once branding has been applied for the domain, or the domain is known to have no branding, later calls in the same process return at once. A new process, or a new domain in the profile, starts over.

`ThemeLoaded` is a `TaskCompletionSource` that completes when the first attempt in the process has finished, including the background fetch on a first start. The home page shows a spinner in place of its banner until then. It completes only once per process, so a later background refresh does not signal it again.

### Fetch policies and outcomes

| Policy | Behavior | Request timeout | Used by |
| --- | --- | --- | --- |
| `BackgroundRefresh` | Uses the cached descriptor at once and fetches in the background when the cache is missing or expired. | 2 seconds when refreshing an expired cache, 6 seconds for a first fetch with nothing cached | The deferred startup work |
| `BlockingFirstRun` | Fetches and waits for the result before returning. | 6 seconds | Only internally, to time the first background fetch |
| `ManualRefresh` | Ignores the "no branding" marker and is meant to fetch again even when the cache is fresh, but currently still gets unexpired entries from the cache (see [cache behavior](#caching-refresh-and-rollout)). | 8 seconds | Nothing in the app yet |

The timeout applies to each download. A follow-up `HEAD` request (see [Finding the descriptor](#finding-the-descriptor)) is capped at 2 seconds.

| Outcome | Meaning |
| --- | --- |
| `SkippedNoDomain` | The profile has no domain, so nothing was fetched. |
| `Applied` | The descriptor was fetched and applied. |
| `AppliedFromCache` | The cached descriptor was applied, or branding was already applied earlier in this process. |
| `NotSupported` | The domain publishes no V2 descriptor. |
| `FailedTransient` | The attempt failed in a way worth retrying soon, for example no network. A background fetch that is still running also reports this. |
| `FailedPermanent` | The attempt failed in a way that a quick retry will not fix, for example a descriptor that fails validation. |

## Finding the descriptor

The app reads branding over HTTP, not over XMPP. It builds the descriptor URL from the profile's domain:

```text
https://{domain}/PubSub/NeuroAccessBranding/BrandingV2
```

`NeuroAccessBranding` is the PubSub node and `BrandingV2` is the item ID on it. When the domain is `localhost` or an IP address, for example a local development Neuron, the app uses `http://` instead of `https://`. The older V1 item, `Branding`, is not read.

```mermaid
flowchart TD
	V2["GET BrandingV2"] -- "valid descriptor" --> Apply["Apply the descriptor's images"]
	V2 -- "fails validation" --> Permanent["Permanent failure"]
	V2 -- "request failed" --> Probe{"HEAD BrandingV2"}
	Probe -- "404" --> NoBranding["Remember the domain as<br/>having no branding for 7 days"]
	Probe -- "408, 502, 503 or 504" --> Transient["Transient failure"]
	Probe -- "any other result" --> Permanent
```

Some details matter when you run the broker:

- When a `GET` fails, the app sends a `HEAD` request to the same URL to tell "not found" from other errors. Only a `404` answer to that `HEAD` request counts as "not found". A server that answers `HEAD` with `405`, or a `HEAD` request that times out, counts as a permanent failure, and the app then does not remember the domain as unbranded.
- Successfully applying a descriptor clears the "no branding" marker for the domain.
- `ThemeService` does not retry a failed request itself. When nothing is cached, any failure leaves the app without branding images, and the deferred startup work tries again at the next foreground activation.

Before applying a descriptor, the app validates it against [`NeuroAccessBrandingV2.xsd`](../NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessBrandingV2.xsd). A descriptor that fails validation is removed from the cache.

## The app's colors

The app's colors are [`Light.xaml`](../NeuroAccessMaui/Resources/Styles/Light.xaml) and [`Dark.xaml`](../NeuroAccessMaui/Resources/Styles/Dark.xaml), each with a small code-behind file that marks it as a theme dictionary. Both define the same set of keys, which a unit test checks. [`App.xaml`](../NeuroAccessMaui/App.xaml) merges the light dictionary as the base layer, and `ThemeService` merges one theme dictionary on top: nothing extra for the light theme, or `Dark.xaml` for the dark theme. Switching theme swaps the top dictionary, and every `DynamicResource` reference updates at once.

The user picks Light, Dark or the system theme in Settings, and the choice is stored in the profile. When the user follows the system theme, the app switches at once when the phone does.

The `Resources/Styles` folder also holds [`Colors.xaml`](../NeuroAccessMaui/Resources/Styles/Colors.xaml), [`colors-light.xaml`](../NeuroAccessMaui/Resources/Styles/colors-light.xaml) and [`colors-dark.xaml`](../NeuroAccessMaui/Resources/Styles/colors-dark.xaml), older output of the color generator. The app does not merge these files, and they can drift from `Light.xaml` and `Dark.xaml`.

## Using theme colors and images in app code

This section is for developers.

### Colors

- In XAML, refer to colors with `{DynamicResource Key}`, for example `TextColor="{DynamicResource ContentPrimaryWL}"`. A static reference is resolved once and never follows a theme switch.
- Do not hard-code color values, and do not use `AppThemeBinding` with literal colors. The theme dictionaries already switch between light and dark.
- In C#, bind a property to a key with `SetDynamicResource`, as [`CompositeInputView`](../NeuroAccessMaui/UI/Controls/Inputs/CompositeInputView.cs) does with `this.hintLabel.SetDynamicResource(Label.TextColorProperty, "ContentSecondaryWL")`.
- [`AppColors`](../NeuroAccessMaui/UI/AppColors.cs) and `AppStyles.TryGetResource<Color>()` return a color value, not a reference. A control that gets such a value does not update when the theme changes. Prefer dynamic resources; when a binding picks the color, bind its key: `StatusColorKey` on `kit:Avatar`, or `theme:ThemeColor.Text` on a label.
- Code that draws with color values or picks images by theme listens to `ServiceRef.ThemeService.ThemeApplied`, raised on the main thread after another theme's colors are applied.
- To change the theme, call `ServiceRef.ThemeService.SetTheme(AppTheme.Dark)`. It stores the choice in the profile and swaps the theme dictionary. Setting `Application.Current.UserAppTheme` directly does not swap the dictionaries.
- When you add a color key, add it to both `Light.xaml` and `Dark.xaml`.

### Images

A view model looks the image up by ID, picks the variant for the effective theme, and raises a property change when the theme changes and when branding has loaded. Use `Application.Current.RequestedTheme`, which is the effective theme, rather than `UserAppTheme`, which is `Unspecified` when the user follows the system theme.

```csharp
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Example
{
	/// <summary>
	/// View model for a page that shows the provider's small banner.
	/// </summary>
	public partial class ExampleViewModel : BaseViewModel
	{
		/// <summary>
		/// URI of the provider banner for the current theme, or an empty string if the provider has none.
		/// </summary>
		public string BannerUri
		{
			get
			{
				bool IsDark = Application.Current?.RequestedTheme == AppTheme.Dark;
				string Id = IsDark ? Constants.Branding.BannerSmallDark : Constants.Branding.BannerSmallLight;
				return ServiceRef.ThemeService.GetImageUri(Id);
			}
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			if (Application.Current is not null)
				Application.Current.RequestedThemeChanged += this.Application_RequestedThemeChanged;

			_ = this.RefreshBannerWhenThemeLoadedAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			if (Application.Current is not null)
				Application.Current.RequestedThemeChanged -= this.Application_RequestedThemeChanged;

			await base.OnDisappearingAsync();
		}

		/// <summary>
		/// Raises a change of <see cref="BannerUri"/> once provider branding has loaded.
		/// </summary>
		private async Task RefreshBannerWhenThemeLoadedAsync()
		{
			try
			{
				await ServiceRef.ThemeService.ThemeLoaded.Task;
				MainThread.BeginInvokeOnMainThread(() => this.OnPropertyChanged(nameof(this.BannerUri)));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private void Application_RequestedThemeChanged(object? Sender, AppThemeChangedEventArgs Args)
		{
			MainThread.BeginInvokeOnMainThread(() => this.OnPropertyChanged(nameof(this.BannerUri)));
		}
	}
}
```

In XAML, show the image with `UriImage` and give it a bundled fallback. The control handles caching, SVG conversion and the fallback:

```xml
<controls:UriImage
	HeightRequest="24"
	WidthRequest="100"
	Aspect="AspectFit"
	ErrorPlaceholder="neuro_b"
	Source="{Binding BannerUri}" />
```

Here `controls` maps to `clr-namespace:NeuroAccessMaui.UI.Controls`. For a new image slot, add its ID to `Constants.Branding`, and tell brokers about it.

[Back to the handbook](README.md)
