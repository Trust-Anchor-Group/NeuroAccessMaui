# Run Neuro-Access locally

To try the app, [get the code](#get-the-code), then choose [Android](#android), [iOS](#ios) or [Windows](#windows). To work on app logic, you can [run the unit tests](#run-the-tests) with just the .NET SDK.

## Get the code

Install Git and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). Run the version check **inside the checkout** so the SDK resolver reads [global.json](../global.json).

```sh
git clone --branch dev https://github.com/Trust-Anchor-Group/NeuroAccessMaui.git
cd NeuroAccessMaui
dotnet --version
```

Expect `11.0.100` or a later stable patch in the `11.0.1xx` band. A newer feature band alone won't satisfy `latestPatch`. Run the remaining commands from this directory.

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

### Windows

```sh
dotnet build NeuroAccessMaui/NeuroAccessMaui.csproj -f net11.0-windows10.0.19041.0 -t:Run
```

Windows builds run unpackaged. To test both sides of a chat or contract, launch **Windows Machine** and **Windows Machine 2** in Debug. The [second profile](../NeuroAccessMaui/Properties/launchSettings.json) sets `NEUROACCESS_DATA_PROFILE` to `Profile2`, which gives it a separate database. A new profile also lets you revisit sign-up without deleting any data.

### Use an IDE

In Visual Studio, open [NeuroAccessMaui.sln](../NeuroAccessMaui.sln), select **NeuroAccessMaui** as the startup project, choose the device and press **F5**. In VS Code, open the repository folder and choose the [launch configuration](../.vscode/launch.json) for your extension, **.NET MAUI** or **.NET Meteor Debugger**.

## Check the first launch

On a fresh profile, the welcome screen asks **How do you want to start?** Reaching it is enough to confirm the app launched. You can stop here without requesting a code. A returning profile can [resume sign-up or go straight to Home](architecture/application-lifecycle.md#choosing-onboarding-or-the-main-page).

## Run the tests

Start with the app suite. It compiles selected production files into a plain .NET test project. You can run it without MAUI, a device or a provider account.

```sh
dotnet test tests/NeuroAccessMaui.UnitTests/NeuroAccessMaui.UnitTests.csproj
```

See [Testing](development/testing.md) for library tests, device tests and the Android UI catalog.

## Preview a screen

On Android, run the catalog alongside the app. It has a separate package ID.

```sh
dotnet build DevTestPlatform/DevTestPlatform.csproj -f net11.0-android -t:Run
```

Open **Screens**, search for `onboarding.phone` and compare `empty`, `valid` and `backend-error`. The catalog uses production views with fixed data. [See the available scenarios and limits](../DevTestPlatform/README.md#current-catalog).

## Enable push notifications

You can build the app without Firebase credentials. For push tests on Android and iOS, follow [Set up push notifications](configuration/push-notifications.md).

## Troubleshooting

| Symptom | Next check |
| --- | --- |
| No compatible SDK | Run `dotnet --list-sdks` and compare the feature band with [global.json](../global.json). |
| `NETSDK1147` | Run `dotnet workload list` from the checkout, then repeat the workload restore for this SDK. |
| `NU1301` names a missing local directory | Run `dotnet nuget list source`. Check that each enabled local feed exists on this machine. |
| `XA5207` reports a missing `android.jar` | Check the exact SDK path and platform in the error. API 24 is the minimum runtime. The compiler needs the platform requested by the Android workload. If you have two SDKs, pass `-p:AndroidSdkDirectory="…"` for the complete one. |
| An Android build asks for a Mac | Check that the command includes `-f net11.0-android`. |
| A notification appears only in the app | Check [OS permissions and display rules](notifications.md#troubleshooting). |

Next, [follow a tap through the app](architecture.md#follow-a-notification-tap) or [prepare a contribution](contributing.md).

---

[All documentation](README.md)
