# BrandingV2 reference

[Publish a Home banner](../branding.md) to test the complete flow. The [schema](../../NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessBrandingV2.xsd) defines the XML format. The app reads only image references from it.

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

A provider publishes the descriptor on its Neuron. The descriptor lists a set of images, each with an ID. [`ThemeService`](../../NeuroAccessMaui/Services/Theme/ThemeService.cs) downloads the descriptor, validates it and remembers the image URLs. Pages then ask the service for an image by ID.

| Type | Role |
| --- | --- |
| [`IThemeService`](../../NeuroAccessMaui/Services/Theme/IThemeService.cs), implemented by [`ThemeService`](../../NeuroAccessMaui/Services/Theme/ThemeService.cs) | Applies the bundled light and dark themes, reads the broker's descriptor and maps image IDs to URLs. Reached through `ServiceRef.ThemeService`. |
| [`ThemeFetchPolicy`](../../NeuroAccessMaui/Services/Theme/ThemeFetchPolicy.cs) | How the descriptor is fetched: from cache first, blocking, or forced. |
| [`ThemeApplyOutcome`](../../NeuroAccessMaui/Services/Theme/ThemeApplyOutcome.cs) | The result of one attempt to apply the broker's branding. |
| [`XmlSchemaValidationService`](../../NeuroAccessMaui/Services/Xml/XmlSchemaValidationService.cs) | Validates descriptors against the schema bundled in [`Resources/Raw/Schemas`](../../NeuroAccessMaui/Resources/Raw/Schemas). |
| [`InternetCacheService`](../../NeuroAccessMaui/Services/Cache/InternetCache/InternetCacheService.cs) and [`FileCacheManager`](../../NeuroAccessMaui/Services/Cache/FileCacheManager.cs) | Download and cache descriptors and images on the device. |
| [`UriImage`](../../NeuroAccessMaui/UI/Controls/Images/UriImage.cs) | The control that shows a branding image from its URL, with caching, SVG support and a fallback image. |
| [`Constants.Branding`](../../NeuroAccessMaui/Constants.cs) | The image IDs the app looks up. |

## When the app applies branding

Branding is looked up for the broker domain in the user's profile (`TagProfile.Domain`), and only once the profile has finished onboarding.

[LoadingPage](../../NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.cs) first tries the cached descriptor for a complete profile. The deferred startup work in [`App.xaml.cs`](../../NeuroAccessMaui/App.xaml.cs) calls `ApplyProviderThemeAsync(ThemeFetchPolicy.BackgroundRefresh)` shortly after the main page has appeared. If that attempt ends in a transient failure, typically a start without network and without a cached descriptor, it runs again at the next foreground activation. The diagram shows a background refresh.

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
| `BackgroundRefresh` | Uses the cached descriptor at once and fetches in the background when the cache is missing or expired. | 2 seconds when refreshing an expired cache, 6 seconds for a first fetch with nothing cached | `LoadingPage` and deferred startup work in `App` |
| `BlockingFirstRun` | Fetches and waits for the result before returning. | 6 seconds | Only internally, to time the first background fetch |
| `ManualRefresh` | Ignores the "no branding" marker and is meant to fetch again even when the cache is fresh, but currently still gets unexpired entries from the cache (see [cache behavior](../branding.md#updating-a-banner)). | 8 seconds | Nothing in the app yet |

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

The app uses the profile's domain to build the descriptor URL.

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

### How the app handles a failed download

- When a `GET` fails, the app sends a `HEAD` request to the same URL to tell "not found" from other errors. Only a `404` answer to that `HEAD` request counts as "not found". A server that answers `HEAD` with `405`, or a `HEAD` request that times out, counts as a permanent failure, and the app then does not remember the domain as unbranded.
- Successfully applying a descriptor clears the "no branding" marker for the domain.
- With no cached descriptor the app falls back to its own artwork. If deferred startup reports `FailedTransient`, the next foreground activation schedules another attempt.

Before applying a descriptor, the app validates it against [`NeuroAccessBrandingV2.xsd`](../../NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessBrandingV2.xsd). A descriptor that fails validation is removed from the cache.

## Screens that read the image URLs

[HomeViewModel](../../NeuroAccessMaui/UI/Pages/Main/HomeViewModel.cs) waits for `ThemeLoaded` and updates `BannerUri` when the theme changes. [CreateAccountOnboardingStepViewModel](../../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/CreateAccountOnboardingStepViewModel.cs) checks `CurrentLogoUri()` when the step starts. A file on disk alone cannot supply that value.

The `ControlOnboardingProviderBanner` automation ID on [Welcome](../../NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml) identifies the built-in artwork. To check a provider image in a UI test, inspect `ImageMainHomeBanner` on Home and compare the rendered image in both themes.

---

[All documentation](../README.md)
