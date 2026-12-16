# Neuro-Access handbook

[About the app](../README.md) / [Set up a machine](getting-started.md) / [Contribute a change](contributing.md) / [Release history](../CHANGELOG.md)

## Take a first look

- **Using the app?** [Choose how to sign up](onboarding.md#welcome), [move from another phone](onboarding.md#moving-an-account) or [check an identity application](kyc.md#review-and-status).
- **Exploring the code?** [Trace a tap from XAML to a page](architecture.md#follow-a-notification-tap). You can [run the app unit tests](getting-started.md#run-the-tests) with just the .NET SDK.
- **Reviewing a design?** [Open the Android catalog](../DevTestPlatform/README.md#use-the-catalog) to compare real views with sample data, including loading and error states.
- **Running a provider?** A provider runs a Neuron server, also called a *broker*. It supplies the app with [identity forms](kyc.md#publish-a-form) and [banner images](branding.md#publish-banners).

## Change a feature

| Task | Start here | Check your work |
| --- | --- | --- |
| Add a screen | [Register a page](navigation.md#adding-a-page) and [pass arguments](navigation.md#go-to-a-page-with-arguments) | [Back and keyboard tests](../tests/NeuroAccessMaui.UnitTests/Navigation) |
| Change text | [Update the four resource files](contributing.md#translations) | [Localization tests](../tests/NeuroAccessMaui.UnitTests/Localization) |
| Change a transition | [Play an animation](animations.md#playing-an-animation) | [Test reduced motion and cancellation](animations.md#testing) |
| Add a service | [Choose a lifetime](services.md#choose-a-lifetime) and [register the service](services.md#adding-a-service) | [Check startup and resume](architecture.md#startup-and-lifecycle) |
| Change sign-up | [Edit a step](onboarding.md#adding-or-changing-a-step) | [Onboarding tests](../tests/NeuroAccessMaui.UnitTests/Onboarding) |
| Change identity verification | [Follow a draft](kyc.md#the-form-at-run-time) or [extend the form](kyc.md#extending-the-flow) | [KYC tests](../tests/NeuroAccessMaui.UnitTests/Kyc) |
| Handle a new event | [Add a notification](notifications.md#adding-a-notification-type-or-an-action) | [Notification tests](../tests/NeuroAccessMaui.UnitTests/Notifications) and [push tests](../tests/NeuroAccessMaui.UnitTests/Push) |

## Find a fault

| What you see | First thing to check |
| --- | --- |
| The app won't build | [SDK selection, workloads and platform tools](getting-started.md#troubleshooting) |
| The wrong screen opens on launch | [Profile completeness and pending links](architecture.md#choosing-onboarding-or-the-main-page) |
| Sign-up skips a step | [Scenario, starting step and skip rules](onboarding.md#skip-rules) |
| A form is missing or out of date | [Template discovery and saved drafts](kyc.md#troubleshooting) |
| A banner looks right on one phone only | [Descriptor and image caches](branding.md#caching-refresh-and-rollout) |
| A notification is missing, duplicated or opens the wrong page | [Delivery, storage and routing checks](notifications.md#troubleshooting) |
| The keyboard covers a field | [Which view handles the inset](navigation.md#keyboard-insets) |

## Run a device test

Use the [test guide](../tests/README.md#ui-tests) for Appium setup, account requirements and reports. The [automation ID contract](../tests/contracts/automation-ids.md) connects test selectors to production controls. For remote emulators, see the [device host guide](../tests/infrastructure/vm/readme.md).

[Solution projects](architecture.md#solution-projects) / [Service catalog](services.md#service-catalog) / [Code conventions](../AGENTS.md#code-style) / [Report an issue](contributing.md#reporting-issues)
