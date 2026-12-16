<h1 align="center">
	<picture>
		<source media="(prefers-color-scheme: dark)" srcset="NeuroAccessMaui/Resources/Images/neuro_access_logo_dark.svg">
		<img src="NeuroAccessMaui/Resources/Images/neuro_access_logo_light.svg" width="270" alt="Neuro-Access">
	</picture>
</h1>

<p align="center">
	<strong>Use your digital identity to sign in, sign contracts and make payments.</strong><br>
	Built by <a href="https://trustanchorgroup.com/">Trust Anchor Group</a> for Android, iOS and Windows.
</p>

<p align="center">
	<a href="https://play.google.com/store/apps/details?id=com.tag.NeuroAccess"><img src="https://img.shields.io/badge/Google_Play-181F25?style=for-the-badge&logo=googleplay&logoColor=white" alt="Get Neuro-Access on Google Play"></a>
	<a href="https://apps.apple.com/se/app/trust-anchor-access/id1580610247"><img src="https://img.shields.io/badge/App_Store-181F25?style=for-the-badge&logo=apple&logoColor=white" alt="Download Neuro-Access on the App Store"></a>
</p>

<p align="center">
	<a href="docs/guides/registration.md">Get started</a> &nbsp; / &nbsp;
	<a href="#development">Run it locally</a> &nbsp; / &nbsp;
	<a href="docs/README.md">Docs</a> &nbsp; / &nbsp;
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

## About Neuro-Access

Neuro-Access brings your digital ID, contracts and wallet together in one app. Once you [verify your identity](docs/guides/identity-verification.md), you can choose which details to share, sign in to websites with a QR code and sign smart contracts.

Your wallet lets you send and request eDaler payments and manage Neuro-Feature tokens. You can chat with your contacts, too. The [Smart things preview](docs/features/devices.md) lets you choose who can access your connected devices.

## How Neuro works

[Neuro](https://neuro-foundation.io/Overview.md) provides the infrastructure that connects people, organizations and devices. Organizations can run their own servers, called **Neurons**, to provide services such as identity verification and payments.

Neuro-Access connects you to your provider's Neuron. Neurons can exchange requests with each other, so you and someone who uses a different provider can review and sign the same contract in the app.

## Development

This repository contains the Neuro-Access client, written in C# using [.NET MAUI](https://dotnet.microsoft.com/apps/maui) and .NET 11.

The [getting started guide](docs/getting-started.md) covers the tools you need for [Android](docs/getting-started.md#android), [iOS](docs/getting-started.md#ios) and [Windows](docs/getting-started.md#windows).

### Run on Android

With the [.NET SDK](global.json), Android SDK and JDK installed, start an emulator or connect a device with USB debugging enabled.

```sh
git clone --branch dev https://github.com/Trust-Anchor-Group/NeuroAccessMaui.git
cd NeuroAccessMaui

dotnet workload restore NeuroAccessMaui/NeuroAccessMaui.csproj
dotnet build NeuroAccessMaui/NeuroAccessMaui.csproj -f net11.0-android -t:Run
```

You can also [run the app's unit tests](docs/getting-started.md#run-the-tests) with just the .NET SDK.

## Documentation

- [All documentation](docs/README.md)
- [App architecture](docs/architecture.md)
- [Testing](docs/development/testing.md)
- [Android UI catalog](DevTestPlatform/README.md)

If you run a Neuron, you can [publish identity verification forms](docs/configuration/identity-templates.md) and [display your organization's banner on Home](docs/branding.md#publish-banners).

## Contributing

We welcome contributions to the code and documentation. To report a bug or suggest a feature, [open an issue](https://github.com/Trust-Anchor-Group/NeuroAccessMaui/issues).

We develop on the `dev` branch. See the [contributing guide](docs/contributing.md) for coding conventions, checks and pull requests.

## Security

Please [contact Trust Anchor Group privately](https://trustanchorgroup.com/) to report a security vulnerability. Keep personal details, identity documents and invitation codes out of public issues.

## License

Neuro-Access builds on the original [TAG ID App](https://github.com/Trust-Anchor-Group/IdApp) and is distributed under the [Neuro-Foundation License](LICENSE).
