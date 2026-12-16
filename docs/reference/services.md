# Service catalog

Look up an interface and follow its link to see the operations it exposes. For registration and startup, see [Working with services](../services.md).

These are the services with a property on `ServiceRef`.

## Profile, storage and security

| `ServiceRef` property | Interface | What it does |
| --- | --- | --- |
| `TagProfile` | [`ITagProfile`](../../NeuroAccessMaui/Services/Tag/ITagProfile.cs) | The user's profile: onboarding progress, account, legal identity, server components and app preferences. See [TagProfile](../services.md#tagprofile). |
| `StorageService` | [`IStorageService`](../../NeuroAccessMaui/Services/Storage/IStorageService.cs) | Starts and stops the encrypted object database, inserts and updates objects (with a flush), exports the database and flags it for repair. See [Local storage](../architecture/storage.md). |
| `SettingsService` | [`ISettingsService`](../../NeuroAccessMaui/Services/Settings/ISettingsService.cs) | Saves and restores key and value pairs for strings, booleans, long integers and dates through Waher `RuntimeSettings`. |
| `CryptoService` | [`ICryptoService`](../../NeuroAccessMaui/Services/Crypto/ICryptoService.cs) | The device ID, the per-file database keys kept in secure storage, random passwords, and creating and validating JWT tokens. |
| `AuthenticationService` | [`IAuthenticationService`](../../NeuroAccessMaui/Services/Authentication/IAuthenticationService.cs) | Asks the user for the app password or biometrics before sensitive actions, and blocks the user after too many wrong passwords. |
| `PermissionService` | [`IPermissionService`](../../NeuroAccessMaui/Services/AppPermissions/IPermissionService.cs) | Checks and requests the camera and notification permissions. |

## Platform and diagnostics

| `ServiceRef` property | Interface | What it does |
| --- | --- | --- |
| `LogService` | [`ILogService`](../../NeuroAccessMaui/Services/EventLog/ILogService.cs) | Logging (`LogDebug`, `LogInformational`, `LogWarning`, `LogException`, `LogAlert`, `LogTelemetryEvent`) through the Waher event log, crash dumps for the next run's crash report, and debug log sessions. |
| `PlatformSpecific` | [`IPlatformSpecific`](../../NeuroAccessMaui/Services/IPlatformSpecific.cs) | Platform functions: device ID, closing the app, blocking screen capture, screenshots, sharing images, biometrics, the push token, hiding the keyboard, insets and the reduce-motion setting. Implemented in `Platforms/<Platform>/PlatformSpecific.cs`. |
| `KeyboardInsetsService` | [`IKeyboardInsetsService`](../../NeuroAccessMaui/Services/UI/IKeyboardInsetsService.cs) | The keyboard's height and visibility, with a change event. See [Keyboard insets](../development/layout.md#keyboard-insets). |
| `Localizer` | [`IReportingStringLocalizer`](../../NeuroAccessMaui/Services/Localization/ReportingStringLocalizer.cs) | Looks up strings in `AppResources`, for example `ServiceRef.Localizer[nameof(AppResources.Ok)]`, and logs keys that are missing. It is created over `LocalizationManager`, not taken from the container. |

## Network and XMPP

| `ServiceRef` property | Interface | What it does |
| --- | --- | --- |
| `NetworkService` | [`INetworkService`](../../NeuroAccessMaui/Services/Network/INetworkService.cs) | Connectivity state and its change event, DNS lookup of a domain's XMPP host and port, the Neuron HTTP proxy, and `TryRequest` helpers that catch, log and optionally show errors from a network call. |
| `XmppService` | [`IXmppService`](../../NeuroAccessMaui/Services/Xmpp/IXmppService.cs) | The XMPP connection to the user's Neuron and everything carried over it: connection state, roster and presence, chat, legal identities and petitions, smart contracts, things, eDaler and tokens. Most of its events are `EventHandlerAsync<T>` and arrive on background threads. |
| `PushNotificationService` | [`IPushNotificationService`](../../NeuroAccessMaui/Services/Push/IPushNotificationService.cs) | Receives push tokens from the platform transport and checks that the current token is registered with the Neuron. See [Notifications](../notifications.md). |

## UI

| `ServiceRef` property | Interface | What it does |
| --- | --- | --- |
| `NavigationService` | [`INavigationService`](../../NeuroAccessMaui/Services/UI/INavigationService.cs) | Route-based navigation on top of `CustomShell`: `GoToAsync`, `GoBackAsync`, `SetRootAsync`, `PopToRootAsync` and navigation arguments. See [Navigation](../navigation.md). |
| `PopupService` | [`IPopupService`](../../NeuroAccessMaui/Services/UI/Popups/IPopupService.cs) | Shows and closes popups, one stack, with `PopupOptions` for placement and dismissal. |
| `ToastService` | [`IToastService`](../../NeuroAccessMaui/Services/UI/Toasts/IToastService.cs) | Shows one toast at a time. The `ShowTextAsync` extension in [`ToastServiceExtensions`](../../NeuroAccessMaui/Services/UI/Toasts/ToastServiceExtensions.cs) shows a plain text toast. |
| `AlertService` | [`IAlertService`](../../NeuroAccessMaui/Services/UI/Alerts/IAlertService.cs) | The app's own alerts: questions, confirms, notices, errors and prompts, one at a time in a sheet above the page and any popup. |
| `ThemeService` | [`IThemeService`](../../NeuroAccessMaui/Services/Theme/IThemeService.cs) | Switches between bundled themes and loads [provider banner URLs](../branding.md). |

## Identity, KYC and contracts

| `ServiceRef` property | Interface | What it does |
| --- | --- | --- |
| `KycService` | [`IKycService`](../../NeuroAccessMaui/Services/Kyc/IKycService.cs) | Loads KYC processes, validates fields, builds identity applications and keeps snapshots of applications in progress. See [Identity applications](../kyc.md). |
| `IdentityApplicationGateService` | [`IIdentityApplicationGateService`](../../NeuroAccessMaui/Services/Identity/IdentityApplicationGateService.cs) | Decides where the user goes next in the identity application flow. |
| `ContractOrchestratorService` | [`IContractOrchestratorService`](../../NeuroAccessMaui/Services/Contracts/IContractOrchestratorService.cs) | Reacts to contract and petition events from XMPP (proposals, signatures, peer review and identity petitions) and starts contract synchronization when the connection comes up. |
| `ContractStore` | [`IContractStore`](../../NeuroAccessMaui/Services/Contracts/IContractStore.cs) | The only writer of stored contract references. Writes for one contract are serialized, and each write raises `ContractChanged`. |
| `ContractSyncService` | [`IContractSyncService`](../../NeuroAccessMaui/Services/Contracts/IContractSyncService.cs) | Reads the user's contracts from the server and stores them through `ContractStore`. |

## Things, wallet and tokens

| `ServiceRef` property | Interface | What it does |
| --- | --- | --- |
| `ThingRegistryOrchestratorService` | [`IThingRegistryOrchestratorService`](../../NeuroAccessMaui/Services/ThingRegistries/IThingRegistryOrchestratorService.cs) | Opens claim and search links for devices in thing registries. |
| `NeuroWalletOrchestratorService` | [`INeuroWalletOrchestratorService`](../../NeuroAccessMaui/Services/Wallet/INeuroWalletOrchestratorService.cs) | Reacts to eDaler and Neuro-Feature token events and turns them into notifications. |
| `TokenUnreadTracker` | [`ITokenUnreadTracker`](../../NeuroAccessMaui/Services/Wallet/Tokens/ITokenUnreadTracker.cs) | Counts unread notifications per token, so token lists can mark tokens with news. |
| `TokenNameCache` | [`TokenNameCache`](../../NeuroAccessMaui/Services/Wallet/Tokens/TokenNameCache.cs) | Remembers token names, so notifications about a token can show its name. It has no interface. |
| `TokenTemplateService` | [`ITokenTemplateService`](../../NeuroAccessMaui/Services/Wallet/Tokens/ITokenTemplateService.cs) | Finds the contract templates for token actions on the user's Neuron and prepares contracts from them. |

## Notifications, links, caches and devices

| `ServiceRef` property | Interface | What it does |
| --- | --- | --- |
| `NotificationService` | [`INotificationService`](../../NeuroAccessMaui/Services/Notification/INotificationService.cs) | The older notification store: events per type (contacts, things, contracts, identities, wallet) and category, used for badges and "new" markers. The current notification pipeline is `INotificationServiceV2`, described in [Notifications](../notifications.md). |
| `IntentService` | [`IIntentService`](../../NeuroAccessMaui/Services/Intents/IIntentService.cs) | Queues intents from platform code (deep links, notification taps) until the app is ready, processes them, and holds an onboarding link for the onboarding flow. |
| `AttachmentCacheService` | [`IAttachmentCacheService`](../../NeuroAccessMaui/Services/Cache/AttachmentCache/IAttachmentCacheService.cs) | Caches attachment content such as identity photos by URL, as temporary or permanent entries grouped by a parent ID. |
| `InternetCacheService` | [`IInternetCacheService`](../../NeuroAccessMaui/Services/Cache/InternetCache/IInternetCacheService.cs) | Caches content fetched from the internet, for example branding files. |
| `XmlSchemaValidationService` | [`IXmlSchemaValidationService`](../../NeuroAccessMaui/Services/Xml/IXmlSchemaValidationService.cs) | Validates XML against registered schemas. Core initialization registers the branding and KYC process schemas from `Resources/Raw/Schemas`. |
| `NfcService` | [`INfcService`](../../NeuroAccessMaui/Services/Nfc/INfcService.cs) | Handles an NFC tag found by the platform code: hands it to an active ISO-DEP session, reads a travel document, or reads or programs NDEF content. |

## Other registered services

`RegisterTypes` and `RegisterOcrServices` register more services than `ServiceRef` exposes. Inject them or resolve them with `ServiceRef.Provider.GetRequiredService<T>()`.

| Service | What it does |
| --- | --- |
| [`INotificationServiceV2`](../../NeuroAccessMaui/Services/Notification/INotificationServiceV2.cs) | The notification pipeline: stores, merges, renders and routes notifications from XMPP, push and taps. See [Notifications](../notifications.md). |
| [`INotificationIntentRouter`](../../NeuroAccessMaui/Services/Notification/INotificationIntentRouter.cs), [`INotificationFilterRegistry`](../../NeuroAccessMaui/Services/Notification/INotificationFilterRegistry.cs), [`INotificationRenderer`](../../NeuroAccessMaui/Services/Push/INotificationRenderer.cs) | Routing of notification taps to pages, runtime ignore rules, and the platform renderer for local notifications. |
| [`IPushTransport`](../../NeuroAccessMaui/Services/Push/IPushTransport.cs), [`IPushTokenRegistrar`](../../NeuroAccessMaui/Services/Push/IPushTokenRegistrar.cs) | The Firebase push transport, and storing and reporting push tokens. |
| [`ILinkService`](../../NeuroAccessMaui/Links/ILinkService.cs) | Routes a link to the `ILinkOpener` that handles it, prepares it and opens it. |
| [`IQrService`](../../NeuroAccessMaui/Services/UI/QR/IQrService.cs) | Scans codes, preparing their content before the scanner closes, and generates QR code images. |
| [`IKycPreviewPromotionService`](../../NeuroAccessMaui/Services/Kyc/KycPreviewPromotionService.cs), [`KycEvidenceValidationService`](../../NeuroAccessMaui/Services/Kyc/KycEvidenceValidationService.cs), [`KycActionRegistry`](../../NeuroAccessMaui/Services/Kyc/Actions/KycActionRegistry.cs), [`IKycPageAction`](../../NeuroAccessMaui/Services/Kyc/Actions/IKycPageAction.cs) | KYC helpers: promoting a preview identity to a real application, checking evidence requirements before submission, and the built-in page actions such as reading a travel document chip. |
| [`ITravelDocumentReadoutService`](../../NeuroAccessMaui/Services/TravelDocuments/TravelDocumentReadoutService.cs), [`ITravelDocumentEvidenceService`](../../NeuroAccessMaui/Services/TravelDocuments/TravelDocumentEvidenceService.cs), [`INfcIsoDepSessionService`](../../NeuroAccessMaui/Services/Nfc/NfcIsoDepSessionService.cs) | Reading ICAO travel document chips over ISO-DEP, storing the evidence for the KYC flow, and the platform NFC session. |
| [`IOcrScanService`](../../NeuroAccessMaui.OCR/Services/IOcrScanService.cs), [`IMrzPreviewAnalysisService`](../../NeuroAccessMaui.OCR/Services/IMrzPreviewAnalysisService.cs), [`IOcrArtifactExportService`](../../NeuroAccessMaui.OCR/Services/IOcrArtifactExportService.cs) | OCR from `NeuroAccessMaui.OCR`: scanning, reading the MRZ in live camera frames, and sharing debug artifacts. |
| [`IAnimationCoordinator`](../../NeuroAccessMaui/Animations/IAnimationCoordinator.cs), [`IMotionSettings`](../../NeuroAccessMaui/Animations/IMotionSettings.cs), `IAnimationRegistry`, `IAnimationContextProvider` | The animation system. See [Animations](../animations.md). |

---

[All documentation](../README.md)
