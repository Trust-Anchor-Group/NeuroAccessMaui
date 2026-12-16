# Set up push notifications

Use a test account on Android or iOS. The provider's Neuron must support push and use the same Firebase project as the app. Windows receives live XMPP events only.

## Firebase setup

Push uses Firebase Cloud Messaging through Plugin.Firebase. The config files are not in the repository:

| File | Platform | Location |
| --- | --- | --- |
| `google-services.json` | Android | `NeuroAccessMaui/`, next to the `.csproj` |
| `GoogleService-Info.plist` | iOS | `NeuroAccessMaui/`, next to the `.csproj` |

[`NeuroAccessMaui.csproj`](../../NeuroAccessMaui/NeuroAccessMaui.csproj) includes each file only when it exists, as a `GoogleServicesJson` item for Android and a `BundleResource` for iOS. Both are git-ignored and must never be committed (see [AGENTS.md](../../AGENTS.md)). Without them the app builds, but it gets no push token, so it receives no push.

[FirebaseAppExtension](../../NeuroAccessMaui/Services/Push/FirebaseAppExtension.cs) registers the platform hooks at startup.

- **Android** calls `CrossFirebase.Initialize(activity)` when the activity starts.
- **iOS** initializes Firebase and messaging in `WillFinishLaunching`. Set `NotificationDelegate` last because the plugin also assigns the notification center delegate. The plugin handles messaging token changes and remote notification registration.

The broker sends the pushes, so it needs server credentials for the same Firebase project. That is configured on the broker, not in this repository.

## Broker support

`XmppService` checks with service discovery whether the broker supports push (`PushNotificationClient.MessagePushNamespace`), stores the answer in `TagProfile.SupportsPushNotification`, and creates a `PushNotificationClient` only when it does. `IXmppService.SupportsPushNotification` is true when that client exists. Without it, no token is reported and no rules are registered.

## Verify delivery

1. Rebuild with the matching configuration file, sign in and allow notifications.
2. Check for `Push token reported.` and `Push rules registered.` during registration.
3. Test a matching event while the account is disconnected from XMPP and the device still has internet access. Sending the app to the background may leave the session connected.
4. Tap the alert. Check the destination and confirm that the in-app list shows a single entry. If it doesn't, [trace the event](../notifications.md#troubleshooting).

## Permissions

[`NotificationPermission`](../../NeuroAccessMaui/CustomPermissions/NotificationPermission.cs) is a custom MAUI permission:

| Platform | Check | Request |
| --- | --- | --- |
| iOS | `UNUserNotificationCenter` authorization status | Asks for alert, badge and sound. When granted, calls `RegisterForRemoteNotifications`. |
| Android 13 and later | `POST_NOTIFICATIONS` | Requests `Permissions.PostNotifications`. |
| Android 12 and earlier | Always granted | Nothing to ask |
| Windows | Unknown | Nothing to ask |

`PermissionService.CheckNotificationPermissionAsync` in [`PermissionService`](../../NeuroAccessMaui/Services/AppPermissions/PermissionService.cs) requests the permission and, when it is not granted, shows `ShowPermissionPopup` explaining how to turn it on before checking again. `HomeViewModel.OnAppearingAsync` calls it the first time Home appears after installation and then sets `Constants.Settings.PushNotificationAsked`, so the app asks only once. After that the user changes it in the system settings.

The app's own `AndroidManifest.xml` does not list `POST_NOTIFICATIONS`. If the permission check reports that it is not declared, add `<uses-permission android:name="android.permission.POST_NOTIFICATIONS" />` to [`AndroidManifest.xml`](../../NeuroAccessMaui/Platforms/Android/AndroidManifest.xml).

## Push notifications end to end

```mermaid
sequenceDiagram
    participant App as PushNotificationService
    participant FCM as Firebase
    participant Broker as XMPP broker
    participant Device as Platform handler
    App->>FCM: CheckIfValidAsync, GetTokenAsync
    App->>Broker: Report token (first check in the process, or token or account changed)
    App->>Broker: Clear and add push rules (account, version, install or rules changed)
    Broker->>FCM: Payload when a stanza for an offline user matches a rule
    FCM->>Device: Notification and data
    Device->>Device: Shown by the phone, or AddAsync and render while the app is in the foreground
    Device->>Device: Tap: AddAsync (StoreOnly), OpenEventAsync
```

### Token acquisition and reporting

`PushNotificationService` starts during core initialization, even on a push-only launch. It checks the token on load, app activation, XMPP connection, language change and token replacement.

iOS receives token changes through [FirebasePushTransport](../../NeuroAccessMaui/Services/Push/FirebasePushTransport.cs). Android forwards them from `MessagingService.OnNewToken`. The service serializes checks on the main thread.

1. Does nothing unless the client is online and the broker supports push. A check that comes before the connection is made does nothing; the check on `Connected` follows.
2. Gets the token from `IPlatformSpecific.GetPushNotificationToken`, unless a new token was handed to it. On Android and iOS this calls `CheckIfValidAsync` and `GetTokenAsync` on `CrossFirebaseCloudMessaging.Current`, logs any error and returns an empty token on failure. An empty token ends the check.
3. Reports the token with [`PushTokenRegistrar`](../../NeuroAccessMaui/Services/Push/PushTokenRegistrar.cs), unless this process already reported the same token for the same account. So the token is reported once in each process (one request), and again when the token or the account changes. The registrar makes up to 3 attempts with exponential back-off.
4. Registers the rules again (clears them on the broker and adds every rule) when any of these differs from what was stored after the last registration: the account's bare JID, the app version and build, the install stamp, or the hash of the rules. The install stamp is `PackageInfo.LastUpdateTime` on Android and the last write time of the app's executable on iOS, so every install, also of the same build, registers the rules. The rules are built on demand in the current language, so a change of language changes their hash.

What was registered is stored in `PUSH.REGISTRATION` (`Constants.Settings.PushNotificationRegistration`), and only after every rule was added, so a registration that stops half way is done again by the next check. The client type reported is `ClientType.Android` or `ClientType.iOS`, with `PushMessagingService.Firebase`.

### Push rules

Each `PushRuleDefinition` names a message type, a stanza element and namespace, a channel and a content script. The broker runs the script on matching stanzas and sends the result as a push. Re-registration clears all rules on the broker and adds every rule `PushRuleDefinitions.Build` returns.

| Stanza element | Channel | Action | Correlation ID |
| --- | --- | --- | --- |
| Any chat message | `Messages` | `OpenChat` | Sender (`from`) |
| `petitionIdentityMsg` | `Petitions` | `OpenPetition` | Petition ID |
| `petitionContractMsg` | `Petitions` | `OpenPetition` | Petition ID |
| `petitionSignatureMsg` | `Petitions` | `OpenProfile` | The element's `petitionId` attribute |
| `identity`, for the states Approved, Obsoleted, Rejected and Compromised | `Identities` | `OpenIdentity` | Identity ID |
| `contractCreated`, `contractSigned`, `contractUpdated`, `contractDeleted`, `contractProposal` | `Contracts` | `OpenContract` | Contract ID |
| `balance` | `EDaler` | `OpenBalance` | Currency |
| `tokenAdded`, `tokenRemoved` | `Tokens` | `OpenToken` | Token ID |
| `isFriend`, `canRead`, `canControl` | `Provisioning` | `OpenPresenceRequest` | None |

A content script returns an object with `payloadKind` set to `PushNotificationPayload`, `payloadVersion`, `visual` (title and body), `action` (type, entity ID, correlation ID, and an optional navigation target), `channel`, `delivery` (priority and an optional `silent` flag), `context` and `data`. Every rule also puts the title and body in `data` as `title` and `body`, because a tap on a notification the phone showed does not carry the notification part. A shortened rule looks like this:

```csharp
Definitions.Add(new PushRuleDefinition(
	MessageType.Normal,
	"balance",
	EDalerClient.NamespaceEDaler,
	Constants.PushChannels.EDaler,
	"Stanza",
	string.Empty,
	Script(
		"E:=GetElement(Stanza,'balance');",
		$"TitleText:='{NotificationBalanceUpdatedTitle}';",
		$"BodyText:='{NotificationBalanceUpdatedBody}';",
		"{",
		"'payloadKind': 'PushNotificationPayload',",
		"'payloadVersion': 1,",
		"'visual': { 'title': TitleText, 'body': BodyText },",
		$"'action': {{ 'type': '{NotificationAction.OpenBalance}', 'entityId': GetAttribute(E,'currency'), 'correlationId': GetAttribute(E,'currency') }},",
		$"'channel': {{ 'channelId': '{Constants.PushChannels.EDaler}' }},",
		"'delivery': { 'priority': 'High' },",
		"'data': { 'title': TitleText, 'body': BodyText, 'currency': GetAttribute(E,'currency') }",
		"}")));
```

Titles and bodies are localized with `ServiceRef.Localizer` and baked into the scripts each time the rules are built. The hash covers the scripts, so after a change of language the next check registers the rules in the new language.

The keys of `context` and `data` become keys of the push's own data, so none of them may be a name Firebase reserves: `from`, `notification`, `message_type`, or a name starting with `google` or `gcm`. Firebase rejects a push that uses one, and the broker then sends nothing. Texts go into the scripts inside single quotes, encoded with `JSON.Encode`, which does not escape a single quote, so a translation with an apostrophe would break the rule it is in.

### Payload keys on the device

The broker turns `visual` into the notification part of the FCM message (on Android with the rule's channel as `channel_id`, and the navigation target as `click_action`; on iOS as `aps.alert`), unless the delivery is silent. It sends the action as `actionType`, `entityId`, `correlationId` and `navigationTarget`, the channel as `channelId`, and every `context` and `data` entry as a key of its own. `PushNotificationParser` reads these keys:

| Key | Becomes |
| --- | --- |
| The notification part's title, then `title`, then `myTitle` | `Title`. Empty when there is none. |
| The notification part's body, then `body`, then `myBody` | `Body` |
| `channelId` | `Channel`. Android falls back to `Messages`; iOS ignores a push without it. |
| `actionType` or `action` | `Action`, parsed by enum name without regard to case. An unknown name gives `Unknown`. |
| `entityId` | `EntityId` |
| `correlationId` | `CorrelationId` |
| `silent` or `delivery.silent` | `StoreOnly` presentation when the value is `1`, `true` or `yes` |
| `notificationIntent` | A serialized `NotificationIntent` that replaces all of the above. Set by the app's own renderers; read by `NotificationDelegate` and by `MainActivity`. |

Every other key is copied into `Extras`, except those Firebase, Android and iOS add: `from` (on a tap, the Firebase sender), `collapse_key`, `aps`, and keys starting with `google.` or `gcm.`. The data, without those keys, is stored as the raw payload.

### Android

- [MessagingService](../../NeuroAccessMaui/Platforms/Android/PushNotificationService.cs) receives token updates and foreground or data-only messages. For a background alert, Android displays the notification.
- `OnMessageReceived` builds the intent using `RemoteMessage.GetNotification()` first. It prepares identity updates with `PrepareIdentityPushAsync` before passing the intent to `AddAsync`.
- `AndroidNotificationRenderer` posts to the channel named by the intent (or `default`), with the `ic_stat_appiconfg` icon, high priority and a fresh notification ID each time. Its tap intent opens `MainActivity` with the serialized intent in the `notificationIntent` extra.
- `MainActivity.CreateNotificationChannels` creates the `Messages`, `Petitions`, `Identities`, `Contracts`, `eDaler` and `Tokens` channels on Android 8 and later. The renderer creates any other channel, such as `Provisioning`, the first time it is used, with the channel ID as its name.
- `MainActivity.HandleIntent` handles taps before deep links and NFC in `OnCreate` and `OnNewIntent`. It skips launches from Recents.
- An app-rendered alert includes `notificationIntent`. An Android-rendered alert supplies data extras such as `actionType` and `entityId`. Read `title` and `body` from the data because Android has stripped the notification part.
- Prepare identity pushes first, store the event with `StoreOnly` and [open the matching record](../reference/notification-routing.md#taps-on-os-notifications).

### iOS

- `Info.plist` enables the `remote-notification` and `fetch` background modes and sets `FirebaseAppDelegateProxyEnabled` to false, and `Entitlements.plist` sets `aps-environment`.
- Because the proxy is off, [`AppDelegate`](../../NeuroAccessMaui/Platforms/iOS/AppDelegate.cs) passes the APNs device token to Firebase in `RegisteredForRemoteNotifications`, and logs a failed registration in `FailedToRegisterForRemoteNotifications`. These and `DidReceiveRemoteNotification` are instance methods with `[Export]`: iOS calls the delegate object, and `MauiUIApplicationDelegate` does not declare these selectors.
- `AppDelegate.DidReceiveRemoteNotification` passes the push to `NotificationDelegate.ProcessSilentNotificationAsync` and calls the completion handler once that has finished or failed. iOS calls it for every push while the app is in the foreground, and for a push without an alert also in the background. Only a push without an alert is stored there, as `StoreOnly`; one with an alert is stored by `WillPresentNotification` or by the tap.
- [`NotificationDelegate`](../../NeuroAccessMaui/Platforms/iOS/NotificationDelegate.cs) stores foreground notifications in `WillPresentNotification` as `StoreOnly`, without showing a banner, and handles taps in `DidReceiveNotificationResponse` by storing (as `StoreOnly`) and then opening the notification. A push's text comes from `aps.alert`.
- `IosNotificationRenderer` schedules an immediate local notification with the default sound. Its `UserInfo` holds the same flat keys as a push plus `notificationIntent`.

### Windows

There is no push on Windows. `GetPushNotificationToken` returns an empty token, so the token check stops there, `FirebasePushTransport` subscribes to nothing, and the renderer does nothing. Notifications from XMPP events are still stored and listed.

---

[All documentation](../README.md)
