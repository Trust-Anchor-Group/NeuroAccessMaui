[Neuro-Access](../README.md) / [Handbook](README.md)

# Run Neuro-Access from source

Choose the smallest setup that answers your question. The [unit tests](#run-the-tests) exercise app rules on a desktop. The [UI catalog](#preview-a-screen) shows individual screens with sample data. The [app](#build-and-run) connects to a provider for real sign-up, contracts and payments.

## Get the code

Install Git and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). Run the version check **inside the checkout** so the SDK resolver reads [global.json](../global.json).

```sh
git clone --branch dev https://github.com/Trust-Anchor-Group/NeuroAccessMaui.git
cd NeuroAccessMaui
dotnet --version
```

Expect `11.0.100` or a later stable patch in the `11.0.1xx` band. A newer feature band alone won't satisfy `latestPatch`. Run the remaining commands from this directory.

## Run the tests

Start with the app suite. It compiles selected production files into a plain .NET test project. You can run it without MAUI, a device or a provider account.

```sh
dotnet test tests/NeuroAccessMaui.UnitTests/NeuroAccessMaui.UnitTests.csproj
```

For document readers and image processing, run the two library suites. Some NFC tests fetch certificate revocation lists from external servers.

```sh
dotnet test NeuroAccess.Nfc.Test/NeuroAccess.Nfc.Test.csproj
dotnet test IdApp.Cv.Test/IdApp.Cv.Test.csproj
```

For a test that actually taps through the app, use the [Appium setup and smoke test](../tests/README.md#ui-tests). Use a dedicated test device and account. Some scenarios change account state or clear app data.

## Build and run

Install the tools for your target, then restore the workloads required by the [app project](../NeuroAccessMaui/NeuroAccessMaui.csproj).

| Target | Development setup | Minimum OS on the device |
| --- | --- | --- |
| [Android](#android) | Android SDK, JDK and a running emulator or USB debugging device | Android 7.0 (API 24) |
| [iOS](#ios) | Mac with compatible Xcode, locally or paired with Visual Studio on Windows | iOS 15 |
| [Windows](#windows) | Windows host with the MAUI tools | Windows 10 version 1809 |

```sh
dotnet workload restore NeuroAccessMaui/NeuroAccessMaui.csproj
```

Use `-f` to select one framework. Omit `-t:Run` for a compile check. A full multi-target build can also try to build iOS.

### Android

Start the emulator or connect a device. Check that `adb devices -l` shows it as `device`, then run the app.

```sh
dotnet build NeuroAccessMaui/NeuroAccessMaui.csproj -f net11.0-android -t:Run
```

If you have several devices, append `-p:AdbTarget="-s emulator-5554"` with the serial from `adb`. The standard package ID is `com.tag.NeuroAccess`. Use a separate emulator if you already use the store app.

### iOS

Start a simulator on the Mac and run the following command there.

```sh
dotnet build NeuroAccessMaui/NeuroAccessMaui.csproj -f net11.0-ios -t:Run
```

For a physical device, the project defaults to Trust Anchor Group's development signing settings for `com.trustanchorgroup.NeuroAccess`. Supply your own matching certificate and profile with `-p:CodesignKey="…" -p:CodesignProvision="…"` on the command line.

<details>
<summary>Checks still needed on a Mac and iPhone</summary>

Record the SDK and Xcode versions. Check launch on a simulator and a phone, status bar contrast in both themes, invitation and `iotid:` links, Firebase delivery on CoreCLR, and NFC document reading on hardware. Check that the chat composer and ordinary forms move only once when the keyboard opens. If removing the CommunityToolkit.Maui trimmer root, repeat the launch check on a trimmed build.

</details>

### Windows

```sh
dotnet build NeuroAccessMaui/NeuroAccessMaui.csproj -f net11.0-windows10.0.19041.0 -t:Run
```

Windows builds run unpackaged. To test both sides of a chat or contract, launch **Windows Machine** and **Windows Machine 2** in Debug. The [second profile](../NeuroAccessMaui/Properties/launchSettings.json) sets `NEUROACCESS_DATA_PROFILE` to `Profile2`, which gives it a separate database. A new profile also lets you revisit sign-up without deleting any data.

### Use an IDE

In Visual Studio, open [NeuroAccessMaui.sln](../NeuroAccessMaui.sln), select **NeuroAccessMaui** as the startup project, choose the device and press **F5**. In VS Code, open the repository folder and choose the [launch configuration](../.vscode/launch.json) for your extension, **.NET MAUI** or **.NET Meteor Debugger**.

## Check the first launch

On a fresh profile, the welcome screen asks **How do you want to start?**. Reaching it is enough to confirm the app launched. You can stop here without requesting a code. A returning profile can [resume sign-up or go straight to Home](architecture.md#choosing-onboarding-or-the-main-page).

### Preview a screen

On Android, run the catalog alongside the app. It has a separate package ID.

```sh
dotnet build DevTestPlatform/DevTestPlatform.csproj -f net11.0-android -t:Run
```

Open **Screens**, search for `onboarding.phone` and compare `empty`, `valid` and `backend-error`. The catalog uses production views with fixed data. [See the available scenarios and limits](../DevTestPlatform/README.md#current-catalog).

### Enable push notifications

Firebase configuration is optional for building. For push tests, place the matching file beside the app's project file and rebuild. Keep both files out of Git.

| Platform | File |
| --- | --- |
| Android | `NeuroAccessMaui/google-services.json` |
| iOS | `NeuroAccessMaui/GoogleService-Info.plist` |

Check that the [broker supports push](notifications.md#broker-support) and uses the same Firebase project. Windows has no Firebase push delivery.

## Troubleshooting

| Symptom | Next check |
| --- | --- |
| No compatible SDK | Run `dotnet --list-sdks` and compare the feature band with [global.json](../global.json). |
| `NETSDK1147` | Run `dotnet workload list` from the checkout, then repeat the workload restore for this SDK. |
| `NU1301` names a missing local directory | Run `dotnet nuget list source`. Check that each enabled local feed exists on this machine. |
| `XA5207` reports a missing `android.jar` | Check the exact SDK path and platform in the error. API 24 is the minimum runtime. The compiler needs the platform requested by the Android workload. If you have two SDKs, pass `-p:AndroidSdkDirectory="…"` for the complete one. |
| An Android build asks for a Mac | Check that the command includes `-f net11.0-android`. |
| A notification appears only in the app | Check [OS permissions and display rules](notifications.md#troubleshooting). |

[Explore the code](architecture.md) / [Prepare a change](contributing.md) / [Handbook](README.md)
