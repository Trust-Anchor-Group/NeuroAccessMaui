# Provider banners

You can display your organization's banner at the bottom of **Home**. Publish a light and a dark image on your Neuron. The app keeps its own colors, name and welcome screen.

## Where images appear

| Screen | Image IDs | What to expect |
| --- | --- | --- |
| [Home](../NeuroAccessMaui/UI/Pages/Main/HomePage.xaml) | `banner_large_light`, `banner_large_dark` | The image fits inside a 120 × 120 square. If it is missing or fails to load, the Neuro-Access logo appears. |
| [Welcome](../NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml) | None | The app always shows its own logo and the word Access. |
| [Account setup](../NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml) | `banner_small_light`, `banner_small_dark` | The step can show an image 32 units high while creating the basic ID. It needs the URL in memory when the step starts. |

On a new installation, the app normally loads provider images **after sign-up**. Use Home to check your deployment. No current screen uses `logo_light` or `logo_dark`.

## Publish banners

Prepare two square images with enough contrast for their respective backgrounds. Host them over HTTPS at versioned paths. For SVG files, make sure the URL ends in `.svg`.

Save this as `BrandingV2.xml` and replace both URLs.

```xml
<?xml version="1.0" encoding="utf-8"?>
<BrandingDescriptor xmlns="https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV2.xsd">
	<Version major="1" minor="0" patch="0" />
	<Images>
		<ImageRef id="banner_large_light" uri="https://example.com/branding/v3/banner-large-light.png" contentType="image/png" width="690" height="690" />
		<ImageRef id="banner_large_dark" uri="https://example.com/branding/v3/banner-large-dark.png" contentType="image/png" width="690" height="690" />
	</Images>
</BrandingDescriptor>
```

From the repository root, validate the file with `xmllint`. Keep the exact root namespace shown above.

```sh
xmllint --noout --schema NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessBrandingV2.xsd BrandingV2.xml
```

Use your Neuron's PubSub tools to publish the XML as item **BrandingV2** on node **NeuroAccessBranding**. Allow anonymous reads. Substitute your domain in both checks below.

```sh
curl -i https://example.com/PubSub/NeuroAccessBranding/BrandingV2
curl -I https://example.com/PubSub/NeuroAccessBranding/NoSuchItem
```

Expect `200` with the XML body and a content type for the first check. The second check simulates a missing item. After a failed download, the app uses a `HEAD` request to the actual descriptor URL. Only a `404` tells it the item is absent.

## Verify the result

1. Finish sign-up with a fresh test profile on the provider's domain. On Windows you can use a [second data profile](getting-started.md#windows).
2. Scroll to the bottom of Home. Wait for the loading indicator to disappear, then compare the banner with the published image.
3. Switch between light and dark mode. Check each image separately. If a background refresh finished after Home opened, restart the app to check what the next launch loads.

## Updating a banner

The app can remember a descriptor, an image or a missing descriptor for seven days. Keep the descriptor address fixed and change the image paths with each release. Changing `Version` alone won't refresh a cached image.

| Change | What to expect |
| --- | --- |
| First publication | A device that already checked the domain can remember the earlier absence for seven days. |
| Replace images | The next successful descriptor refresh picks up new URLs. Reusing an image URL leaves a second cache to expire. |
| Refresh fails | The app can keep using the last cached descriptor. |
| Withdraw branding | Publish a valid descriptor without images. Removing the item alone can leave stale branding in place. |

**Free up space** can remove downloaded image files while keeping the provider's settings. It also keeps identity drafts. Use a separate test profile to check a first download. See the [cleanup rules](../NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpaceRules.cs).

## Troubleshooting

| Symptom | Check |
| --- | --- |
| No change on an existing phone | Check expiry before republishing. |
| XML downloads but nothing changes | Compare the namespace exactly. An unknown namespace can pass validation yet yield no images. Check for `XmlValidationFailed` and `BrandingXmlValidationBothFailed`. |
| One theme falls back to the app logo | Check the matching `_dark` or `_light` ID, the absolute URL and the image response. A query string after `.svg` prevents SVG conversion. |
| Colors stay the same | This is expected. Providers control images. The app controls the palette. |
| Discovery repeats on an unbranded domain | Verify the missing-item `HEAD` response. A `405` does not establish that the descriptor is absent. |

The app only reads the `BrandingV2` item. An older `Branding` item has no effect. The [descriptor reference](reference/branding.md) covers optional fields, fetch policies and diagnostics. For app colors, see [Light and dark themes](development/themes.md).

---

[All documentation](README.md)
