# Testing Neuro-Access

Use the smallest test that exercises the change. A validation rule can run on your computer. A keyboard fix needs a screen, and a document chip read needs a physical device.

## Run app unit tests

Start with the app suite. It compiles selected production files into a plain .NET test project. You can run it without MAUI, a device or a provider account.

```sh
dotnet test tests/NeuroAccessMaui.UnitTests/NeuroAccessMaui.UnitTests.csproj
```

To run the checks for icon contrast and theme resources, filter the suite by name.

```sh
dotnet test tests/NeuroAccessMaui.UnitTests/NeuroAccessMaui.UnitTests.csproj --filter FullyQualifiedName~Theme
```

## Test the libraries

For document readers and image processing, run the two library suites. Some NFC tests fetch certificate revocation lists from external servers.

```sh
dotnet test NeuroAccess.Nfc.Test/NeuroAccess.Nfc.Test.csproj
dotnet test IdApp.Cv.Test/IdApp.Cv.Test.csproj
```

## Check a screen

The [Android UI catalog](../getting-started.md#preview-a-screen) runs production views with sample data. Try empty, populated and error states. For a change to Home, also test the [provider banner](../branding.md#verify-the-result) in a signed-in profile.

## Exercise a complete flow

For a test that actually taps through the app, use the [Appium setup and smoke test](../../tests/README.md#ui-tests). Use a dedicated test device and account. Some scenarios change account state or clear app data.

Keep automation IDs in the [shared catalog](../../NeuroAccessMaui/UI/Automation/AutomationIds.cs). When you change one, update the page object and validate the [contract](../../tests/contracts/automation-ids.md).

```sh
pwsh -File tests/scripts/validate-automation-contract.ps1
```

## iOS device checks

Record the SDK and Xcode versions. Check launch on a simulator and a phone, status bar contrast in both themes, invitation and `iotid:` links, Firebase delivery on CoreCLR, and NFC document reading on hardware. Check that the chat composer and ordinary forms move only once when the keyboard opens. If removing the CommunityToolkit.Maui trimmer root, repeat the launch check on a trimmed build.

See [the test projects and scenarios](../../tests/README.md) for environment settings and device commands.

---

[All documentation](../README.md)
