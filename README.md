<h1 align="center">
	<picture>
		<source media="(prefers-color-scheme: dark)" srcset="NeuroAccessMaui/Resources/Images/neuro_access_logo_dark.svg">
		<img src="NeuroAccessMaui/Resources/Images/neuro_access_logo_light.svg" width="270" alt="Neuro-Access">
	</picture>
</h1>

<p align="center">
	<strong>Use your digital identity to sign in, sign contracts and make payments.</strong><br>
	Neuro-Access is the app for the Neuro network, built by <a href="https://trustanchorgroup.com/">Trust Anchor Group</a>.
</p>

<p align="center">
	<a href="https://play.google.com/store/apps/details?id=com.tag.NeuroAccess"><img src="https://img.shields.io/badge/Google_Play-181F25?style=for-the-badge&logo=googleplay&logoColor=white" alt="Get Neuro-Access on Google Play"></a>
	<a href="https://apps.apple.com/se/app/trust-anchor-access/id1580610247"><img src="https://img.shields.io/badge/App_Store-181F25?style=for-the-badge&logo=apple&logoColor=white" alt="Download Neuro-Access on the App Store"></a>
</p>

<p align="center">
	<a href="docs/onboarding.md">Get started</a> &nbsp; / &nbsp;
	<a href="#run-it-locally">Run it locally</a> &nbsp; / &nbsp;
	<a href="docs/README.md">Handbook</a> &nbsp; / &nbsp;
	<a href="CHANGELOG.md">What's new</a>
</p>

<p align="center">
	<img src="docs/images/welcome.png" width="26%" alt="Welcome screen with options to start fresh, use an invite code or move from an old phone">
	&nbsp;
	<img src="docs/images/phone-verification.png" width="26%" alt="Phone verification in dark mode with a sample number">
	&nbsp;
	<img src="docs/images/biometrics.png" width="26%" alt="Choice to turn on fingerprint or face unlock or keep using a PIN">
</p>

<p align="center"><sub>Sign-up previews from the <a href="DevTestPlatform/README.md">Android UI catalog</a> using sample data.</sub></p>

## What you can do

When someone invites you to sign an agreement, you can open the request, review the terms and see which role you're signing for. If you choose to sign, you can find the contract again in the app.

- **Prove who you are.** [Apply for a verified identity](docs/kyc.md), scan a supported passport or ID card, and decide who can see your details.
- **Sign in with a QR code.** Scan a participating site's code and review the sign-in request on your phone.
- **Use your wallet.** Send, request and receive eDaler payments. Inspect your Neuro-Feature tokens and their history.
- **Stay connected.** Chat with contacts, claim connected devices, read sensors and choose who can control them.

New here? [Choose how to sign up](docs/onboarding.md#welcome). Changing phones? [Move your existing account](docs/onboarding.md#moving-an-account).

## Run it locally

The app uses **.NET 11 and .NET MAUI** for Android, iOS and Windows. With [the SDK pinned in global.json](global.json), you can run the app's unit tests before installing mobile tools.

```sh
git clone --branch dev https://github.com/Trust-Anchor-Group/NeuroAccessMaui.git
cd NeuroAccessMaui
dotnet test tests/NeuroAccessMaui.UnitTests/NeuroAccessMaui.UnitTests.csproj
```

For Android, start an emulator or connect a device with USB debugging enabled. With the Android SDK and JDK installed, run the following from the repository root.

```sh
dotnet workload restore NeuroAccessMaui/NeuroAccessMaui.csproj
dotnet build NeuroAccessMaui/NeuroAccessMaui.csproj -f net11.0-android -t:Run
```

[Full setup](docs/getting-started.md) / [iOS](docs/getting-started.md#ios) / [Windows](docs/getting-started.md#windows) / [Troubleshooting](docs/getting-started.md#troubleshooting)

## Inside the project

Each provider runs a Neuron server, also called a *broker*. The app talks to it over XMPP and HTTPS. Providers can publish their own identity forms and banner images without shipping a new app version.

| I want to… | Start here |
| --- | --- |
| Understand the code | [Follow a notification tap](docs/architecture.md#follow-a-notification-tap) from a XAML row to its destination |
| Change a screen | [Add a page](docs/navigation.md#adding-a-page) or [preview a UI state](docs/getting-started.md#preview-a-screen) |
| Configure a provider | [Publish an identity form](docs/kyc.md#publish-a-form) or [change a banner](docs/branding.md#publish-banners) |
| Verify a change | [Run the tests](tests/README.md) or [check the automation IDs](tests/contracts/automation-ids.md) |
| Contribute | [Start a branch from dev](docs/contributing.md#start-a-branch) and [prepare a pull request](docs/contributing.md#open-a-pull-request) |

[Browse the handbook](docs/README.md) for all guides and troubleshooting steps.

## Feedback and license

[Report a bug or suggest a feature](https://github.com/Trust-Anchor-Group/NeuroAccessMaui/issues). For security concerns, [contact Trust Anchor Group privately](https://trustanchorgroup.com/). Keep personal details and identity documents out of public reports.

Neuro-Access builds on the [TAG ID App](https://github.com/Trust-Anchor-Group/IdApp). See the [Neuro-Foundation License](LICENSE) for permitted uses, commercial licensing and attribution requirements.
