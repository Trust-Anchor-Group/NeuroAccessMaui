# Branding

Each broker can give Neuro-Access its own banners and colors. This guide covers how to publish a descriptor and how the app validates, caches and applies it.

App 3.0 reads optional V3 color attributes on the existing V2 descriptor. The app builds its own light and dark palettes and ignores remote XAML. Keep the existing palette links for 2.x clients. The app removes cached palettes and V1 descriptors when it next applies branding.

- [How branding works](#how-branding-works)
- [When the app applies branding](#when-the-app-applies-branding)
- [Finding the descriptor](#finding-the-descriptor)
- [The branding descriptor](#the-branding-descriptor)
- [Branding images](#branding-images)
- [Caching, refresh and rollout](#caching-refresh-and-rollout)
- [Publishing branding](#publishing-branding)
- [The app's colors](#the-apps-colors)
- [Using theme colors and images in app code](#using-theme-colors-and-images-in-app-code)
- [Troubleshooting](#troubleshooting)
- [Known limitations](#known-limitations)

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
| `ManualRefresh` | Ignores the "no branding" marker and is meant to fetch again even when the cache is fresh, but currently still gets unexpired entries from the cache (see [Known limitations](#known-limitations)). | 8 seconds | Nothing in the app yet |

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

The app validates the descriptor offline using the bundled [V2 document schema](../NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessBrandingV2.xsd) and [V3 attribute schema](../NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessBrandingV3.xsd) together. A descriptor that fails validation is removed from the cache.

## The branding descriptor

The root element is `BrandingDescriptor` in the namespace `https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV2.xsd`. Its children must appear in this order: `Version`, then `ColorPalettes`, then `Images`.

| Element or attribute | Schema | What the app does with it |
| --- | --- | --- |
| `Version` with `major`, `minor` and optional `patch` | Required | Nothing. Use it to track your own releases. |
| `ColorPalettes` and its `ColorsUri` elements | Optional | Retained for older clients. App 3.0 ignores remote palettes. |
| `Images` | Optional | Holds the image references. |
| `ImageRef/@id` | Required, an XML ID | The ID that pages look up. Matched without regard to case. |
| `ImageRef/@uri` | Required | The absolute URL of the image. A relative URL is skipped. |
| `ImageRef/@width`, `@height`, `@contentType` | Optional | Validated, but not used by the app. `contentType` must be `image/png`, `image/jpeg` or `image/svg+xml`, in lower case. |

### Optional provider colors

Declare `xmlns:brand="https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV3.xsd"` on the V2 root. The V2 schema permits attributes from other namespaces. This lets older clients keep reading the same item. The color namespace applies only to the attributes. Keep the root namespace and the PubSub item ID unchanged.

| Attribute | Purpose |
| --- | --- |
| `brand:accent` | Enables provider colors and sets the primary action color. Omit it to use the bundled colors. |
| `brand:accentDark` | Overrides the accent in dark mode. |
| `brand:accentTextDark` | Sets dark mode accent text, links and selected tabs. |
| `brand:backgroundDark` | Tints the background and cards. The app ignores backgrounds too bright for the dark theme. |
| `brand:divider`, `brand:dividerDark` | Tint separators in both themes or specifically in dark mode. |

Use six hexadecimal digits prefixed by `#` for every color. A malformed color fails validation of the whole descriptor. The app can adjust colors for contrast and keeps its own status colors.

An `id` must be a valid XML ID: it starts with a letter or underscore and contains no spaces or colons. IDs must be unique in the file. Uniqueness is checked with case, but the app looks IDs up without case, so do not publish two IDs that differ only in case.

### Example

This example combines the two namespaces in one descriptor.

```xml
<?xml version="1.0" encoding="utf-8"?>
<BrandingDescriptor
	xmlns="https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV2.xsd"
	xmlns:brand="https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV3.xsd"
	brand:accent="#0032A0"
	brand:accentDark="#154BC1"
	brand:accentTextDark="#F5F6F7"
	brand:backgroundDark="#001D29"
	brand:divider="#DA291C"
	brand:dividerDark="#EC5045">
	<Version major="1" minor="0" patch="0" />
	<Images>
		<ImageRef id="banner_large_light" uri="https://example.com/branding/v3/banner-large-light.png" contentType="image/png" width="690" height="690" />
		<ImageRef id="banner_large_dark" uri="https://example.com/branding/v3/banner-large-dark.png" contentType="image/png" width="690" height="690" />
		<ImageRef id="banner_small_light" uri="https://example.com/branding/v3/banner-small-light.svg" contentType="image/svg+xml" />
		<ImageRef id="banner_small_dark" uri="https://example.com/branding/v3/banner-small-dark.svg" contentType="image/svg+xml" />
	</Images>
</BrandingDescriptor>
```

The app also accepts the older V2 namespace `urn:neuroaccess:branding:2.0`, but the bundled schema is written for the `https://` namespace, so a descriptor in the old namespace is not really checked. Use the `https://` namespace.

## Branding images

The app looks up these image IDs, defined in [`Constants.Branding`](../NeuroAccessMaui/Constants.cs). The `_light` image is shown when the app uses the light theme and the `_dark` image when it uses the dark theme, so design each for that background.

| ID | Where it shows | Display box (device-independent units) | When the ID is missing |
| --- | --- | --- | --- |
| `banner_large_light`, `banner_large_dark` | End of Home | 120 × 120, aspect fit | The bundled Neuro-Access logo |
| `banner_small_light`, `banner_small_dark` | The "setting up your account" step of sign-up, when branding for the domain is already cached on the phone | 32 high, aspect fit | Nothing |
| `logo_light`, `logo_dark` | Not used yet | | |

Provide images that are sharp on high-density screens: at least 690 × 690 pixels for the large banner, and a wide image of about 4:1 for the small banner (for example 400 × 100 pixels), or SVG files.

How images are loaded:

- Each `ImageRef` with an ID and an absolute URL is added to an ID-to-URL map when the descriptor is applied. The map is replaced on each apply, so an ID removed from the descriptor disappears.
- `ThemeService` does not download images. A page passes the URL to a `UriImage` control, which downloads the image when it is shown and caches it on the device.
- PNG and JPEG work as they are. SVG is converted to a bitmap, but only when the URL ends in `.svg`, with no query string after it. The `contentType` attribute is not consulted, so an SVG at any other URL will not display.
- Use `https://` URLs.
- If the image cannot be loaded, the page shows the fallback listed above.

You can publish extra IDs for future use. App code reads them with `ServiceRef.ThemeService.GetImageUri("your_id")`, which returns an empty string for an unknown ID.

## Caching, refresh and rollout

Everything the app downloads for branding is cached on the device for 7 days (`Constants.Cache.DefaultImageCache`).

| What | Cached under | Lifetime | Removed by |
| --- | --- | --- | --- |
| Descriptor (`BrandingV2`) | Its URL | 7 days | Settings > Security Settings > Clear cache, or `ThemeService.ClearBrandingCacheForCurrentDomain` |
| "No branding" marker for a domain | The domain | 7 days | The same, and a successful apply |
| Images | Their URLs | 7 days | Clear cache in Settings only |

An expired entry is still used until a refresh replaces it. When a refresh of the descriptor cannot reach the server, the app keeps using the cached copy and treats it as fresh for another 7 days. An expired image is downloaded again each time it is shown, until a download succeeds.

What this means for a broker rolling out a change:

| Situation | When devices see the change |
| --- | --- |
| New install or new onboarding | Shortly after the main page first appears, when the background fetch finishes. |
| Branding changed on the broker | At the first app start after the device's cached descriptor has expired, 7 days after it was last fetched. |
| Branding published for a domain that had none | Up to 7 days, because devices that already checked remember that the domain had no branding. |
| User runs Clear cache and restarts the app | At that restart. |
| Image changed in place at the same URL | When the cached copy of that image expires. |
| Image published at a new URL, with a new descriptor | As soon as the new descriptor is applied. |
| Branding removed from the broker | Devices that have it cached keep it until the cache is cleared or the app is reinstalled, because each failed refresh renews the cached copy. To withdraw branding, publish a descriptor that lists no images, rather than deleting the item. |

Give every new version of an image a new URL, for example a versioned folder such as `/branding/v4/`. The descriptor URL itself is fixed, so its 7-day cache cannot be bypassed by renaming.

To force a change onto a test device, open Settings > Security Settings > Clear cache and restart the app. Clear cache removes every cached download on the device, including cached attachments, and also deletes the user's locally saved KYC drafts and application records, so do not suggest it to end users lightly.

## Publishing branding

These steps are for broker operators.

1. Prepare the banner images, a light and a dark variant of each, as described in [Branding images](#branding-images).
2. Host the images at absolute `https://` URLs that anyone can read without signing in. Serve them with a correct `Content-Type` header. Put each release in its own folder, such as `/branding/v4/`.
3. Write the V2 descriptor with those URLs. From the repository root, validate both the document and its optional colors in PowerShell.

   ```powershell
   $Doc = [xml](Get-Content -Raw -LiteralPath BrandingV2.xml)
   foreach ($Version in 2, 3) {
       $Schema = Resolve-Path "NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessBrandingV$Version.xsd"
       [void]$Doc.Schemas.Add("https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV$Version.xsd", $Schema.Path)
   }
   $Doc.Validate($null)
   ```

   Also check by eye that the root element uses exactly the namespace `https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV2.xsd`. A descriptor in another namespace can pass the app's validation and then be ignored without any error.
4. Publish the descriptor as the item `BrandingV2` on the PubSub node `NeuroAccessBranding` of your broker, using the tools you normally use to publish PubSub items on your Neuron. The node must be readable without signing in. A V1 `Branding` item is not read.
5. Check what the app will see. The first request must return the descriptor XML as the response body. The second, for an item that does not exist, must return `404`:

   ```sh
   curl -i https://example.com/PubSub/NeuroAccessBranding/BrandingV2
   curl -I https://example.com/PubSub/NeuroAccessBranding/NoSuchItem
   ```

6. Verify on a device: install the app, or clear the cache and restart it, sign in with a profile on your domain, and check the banner at the end of Home in both themes.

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

## Troubleshooting

The app writes the log entries named below through `ServiceRef.LogService`. Entries that start with `ApplyProviderThemeAsync` are debug entries.

### No branding at all

- Fetch `https://{domain}/PubSub/NeuroAccessBranding/BrandingV2` with `curl -i`. It must return `200`, a `Content-Type` header and the descriptor XML as the body. A V1 `Branding` item alone gives no branding.
- If the device checked the domain before branding was published, it remembers for 7 days that the domain had none. The debug log shows `ApplyProviderThemeAsync: Unsupported cached for {domain}`. Clear the cache and restart.
- Check the root namespace. A descriptor in the wrong namespace passes validation but is then ignored, and the app reports it as applied.
- An error while applying a descriptor fetched in the background is logged as `Background provider theme refresh failed for {domain}`.
- Branding applies only to onboarded profiles.

### My colors don't show

Check the namespace on `brand:accent` and its exact `#RRGGBB` format. A V2 descriptor with only `ColorPalettes` uses the bundled colors in app 3.0. See [Optional provider colors](#optional-provider-colors).

### Validation errors

A descriptor that breaks the schema is logged as `XmlValidationFailed`, with the line, position and message, followed by `BrandingXmlValidationBothFailed`. Common causes are elements in the wrong order, an `id` that starts with a digit, an upper-case `contentType` such as `Image/png`, and a missing `theme` attribute on a `ColorsUri`. Use the validation command in [Publishing branding](#publishing-branding) to check both schemas.

### Images are missing

- The ID must match one the app looks up, such as `banner_large_dark`.
- The `uri` must be an absolute `https://` URL. Relative URLs are skipped.
- An SVG must be at a URL that ends in `.svg`, with no query string.
- `UriImage: Failed to load image from '{url}'` in the log means the download failed or returned no data.

### Changes do not show up

Cached files are used for 7 days, and a failed refresh extends that. Clear the cache and restart the app to check the new version, and publish changed files at new URLs. See [Caching, refresh and rollout](#caching-refresh-and-rollout).

### Devices keep retrying an unbranded domain

Check that the server answers a `HEAD` request for a missing item with `404`. Any other answer, such as `405`, counts as a permanent failure, so the app does not remember that the domain has no branding.

## Known limitations

- A refresh that fails, including one that gets a `404` because the branding was removed, returns the stale cached copy, which is then stored again with a new 7-day expiry. `ManualRefresh` cannot bypass a cache entry that has not expired.
- The schema check passes a document whose root namespace has no matching schema. Such a descriptor is then ignored, but the attempt is reported as `Applied`.
- Only a `404` answer to the `HEAD` check counts as "not found". A `HEAD` request that times out, or any status other than 404, 408, 502, 503 and 504, is a permanent failure.
- Branding loads only after onboarding, so the small banner in the sign-up step shows only when branding for the domain is already cached on the phone.

## Related docs

- [Architecture](architecture.md)
- [Services](services.md)
- [Onboarding](onboarding.md)
- [KYC](kyc.md)
- [Getting started](getting-started.md)
- [Contributing](contributing.md)
- [Docs index](README.md)
- [AGENTS.md](../AGENTS.md), the code style and app patterns
