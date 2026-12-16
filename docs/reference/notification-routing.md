# Notification records and delivery

For the destination of a tap, see the [routing table](../notifications.md#routing-table). For device delivery, see [push configuration](../configuration/push-notifications.md).

## The notification model

### Intents

A producer describes an event as a `NotificationIntent`:

| Property | Meaning |
| --- | --- |
| `Channel` | One of the constants in `Constants.PushChannels` in [`Constants.cs`](../../NeuroAccessMaui/Constants.cs). Groups notifications, picks the Android channel and the list icon. |
| `Title`, `Body` | Localized, user-facing text. |
| `Action` | A [`NotificationAction`](../../NeuroAccessMaui/Services/Notification/NotificationAction.cs) that says what a tap opens. Defaults to `Unknown`, which opens nothing. |
| `EntityId` | The main routing value, such as a JID, a contract ID or a token ID. |
| `CorrelationId` | A stable ID for the logical event. Records are merged by it, so the XMPP producer and the push rule for the same event must set the same value. |
| `Extras` | String key/value pairs with any further routing or display data. |
| `Presentation` | Whether to store, render, both or neither. Defaults to `StoreOnly`. |
| `Version` | Schema version, stored as `SchemaVersion`. Currently always 1. |
| `DeepLink` | Defined but not used anywhere. |

### Channels

| Constant | Value | Used for |
| --- | --- | --- |
| `Messages` | `Messages` | Chat messages |
| `Petitions` | `Petitions` | Requests to see an identity, sign data or see a contract |
| `Identities` | `Identities` | Changes to the user's legal identity |
| `Contracts` | `Contracts` | Contract invitations, signatures, updates, deletions and access answers |
| `EDaler` | `eDaler` | Wallet balance changes |
| `Tokens` | `Tokens` | Neuro-Feature tokens added, removed or changing state |
| `Provisioning` | `Provisioning` | Requests for presence, read or control access to things |

### Presentation

| Value | Stored | Rendered as an OS notification |
| --- | --- | --- |
| `StoreOnly` (default) | Yes | No |
| `RenderAndStore` | Yes | Yes |
| `RenderOnly` | No | Yes |
| `Transient` | No | No |

`AddAsync` calls the renderer itself when the presentation allows it, so a producer never calls `INotificationRenderer` directly. Every XMPP producer in the app uses `StoreOnly`. The push handlers use `RenderAndStore`, or `StoreOnly` when the payload is marked silent.

### States

[`NotificationState`](../../NeuroAccessMaui/Services/Notification/NotificationState.cs) has four values:

| State | Set when |
| --- | --- |
| `New` | A repeated event is merged into an existing record. |
| `Delivered` | A new record is inserted. |
| `Read` | `MarkReadAsync` is called, a request is opened, or the user removes a request from the list, unless the record is already `Read` or `Consumed`. |
| `Consumed` | A notice is opened, a request is answered (`MarkAnsweredAsync`), a request expires, or `MarkConsumedAsync` is called. This also resets `OccurrenceCount` to 1. |

The UI treats `New` and `Delivered` alike as unread. Because a merge sets the state back to `New` and clears `ReadAt`, `ConsumedAt` and `DismissedAt`, a repeated event makes a handled notice unread again. A repeated copy of an answered petition or invitation, or of a request the user removed that still waits, from the same sender, is ignored instead; see [Requests: waiting, answered and expired](../notifications.md#requests-waiting-answered-and-expired).

`DismissedAt` is set when the user removes a request from the notification list. The record stays, with its state, so the request can still be answered where it lives; it is only left out of the list and of Needs you on Home.

### Sources

[`NotificationSource`](../../NeuroAccessMaui/Services/Notification/NotificationSource.cs) is `Xmpp`, `Push` or `Local`. It is stored on the record, shown nowhere in the UI, and is part of the record ID. Nothing uses `Local` today.

## How notifications enter the app

Notifications reach `AddAsync` from three places: XMPP event handlers while the app is connected, push messages handled by the platform code, and taps on OS notifications. Taps in the in-app list go straight to `OpenAsync`.

```mermaid
flowchart TD
    X[XMPP event handler] --> A[AddAsync]
    P[Push data message] --> A
    O[Tap on OS notification] --> A
    O --> C[OpenAsync]
    L[Tap in notifications list] --> C
    A --> S[(NotificationsV2)]
    A --> R[INotificationRenderer]
    C --> S
    C --> RT[NotificationIntentRouter]
```

### XMPP events

These handlers build intents from live XMPP events:

| Event | Producer | Channel | Action | `EntityId` | `CorrelationId` |
| --- | --- | --- | --- | --- | --- |
| Chat message, unless that chat is open | [`XmppService`](../../NeuroAccessMaui/Services/Xmpp/XmppService.cs) | `Messages` | `OpenChat` | Sender's bare JID | Sender's bare JID |
| One of the user's identities becomes approved, obsoleted, rejected or compromised | `XmppService` | `Identities` | `OpenIdentity` | Identity ID | Identity ID |
| Request to see an identity | `XmppService` | `Petitions` | `OpenPetition` | Requestor's full JID | Petition ID |
| Request to sign data | `XmppService` | `Petitions` | `OpenPetition` | Requestor's full JID | Petition ID |
| Balance changed | `XmppService` | `EDaler` | `OpenBalance` | Currency | Currency |
| Token added or removed | `XmppService` | `Tokens` | `OpenToken` | Token ID | Token ID |
| Token state changed | `XmppService` | `Tokens` | `OpenToken` | Token ID | Token ID plus `/state` |
| Presence, read or control access request | `XmppService` | `Provisioning` | `OpenPresenceRequest` | Requestor's JID | Request key |
| Contract invitation, signed, updated, deleted, access granted | [`ContractOrchestratorService`](../../NeuroAccessMaui/Services/Contracts/ContractOrchestratorService.cs) | `Contracts` | `OpenContract` | Contract ID | Contract ID |
| Request to see a contract | `ContractOrchestratorService` | `Petitions` | `OpenPetition` | Requestor's full JID | Petition ID |

Petition producers put the details the petition pages need into `Extras` (`petitionId`, `requestedIdentityId`, `signatoryId`, `contentToSign`, `contractId`, `requestorIdentityId`, `purpose`). Identity and contract petitions also keep the requestor's identity XML as the raw payload.

### Push messages

A push arrives as an FCM message with a notification part (the title and body) and data. When the app is not in the foreground, Android and iOS show the notification part themselves and the app only sees the push when the user taps it. Otherwise the Android and iOS handlers turn the push into an intent with [`PushNotificationParser`](../../NeuroAccessMaui/Services/Push/PushNotificationParser.cs) and call `AddAsync` with `NotificationSource.Push`. See [Push notifications end to end](../configuration/push-notifications.md#push-notifications-end-to-end) for the keys they read.

`AddAsync` waits for `App.WaitForCoreAsync` before it touches the database, and so does `OpenAsync`. A push or a tap that starts the process is therefore stored once local storage is ready instead of being lost. A process that Android or iOS start only to deliver a push runs core initialization and nothing more: the session (network, XMPP) starts only when a window is created or resumed, see the `App` constructor. The broker therefore still sees the user as offline and keeps sending pushes. The messages themselves wait on the broker and reach the app over XMPP when it next connects.

### Taps on OS notifications

Both renderers attach the serialized intent to the OS notification. A notification that Android or iOS showed for a push carries the push's data instead. When the user taps a notification, the platform code rebuilds the intent (from that attachment, or from the push's data with `PushNotificationParser`), sets its presentation to `StoreOnly` so it is not shown again, and calls `AddAsync` so a record exists. It then opens the event with `OpenEventAsync` (channel, action, correlation ID and entity), which also finds a record the tap was merged into, and falls back to `OpenAsync` with `Intent.ComputeId(NotificationSource.Push)` for an intent without a correlation ID.

## Storing, merging and pruning

`AddAsync(Intent, Source, RawPayload, CancellationToken)` does the following:

1. Asks the filter registry for a decision, then works out whether to store and whether to render from `Presentation`. `IgnoreStore` turns off storing and `IgnoreRender` turns off rendering.
2. If nothing is to be stored, it renders when allowed, logs "Notification ignored" and returns. Rendering still happens when only `IgnoreStore` was set.
3. Looks for a stored record with the same `CorrelationId`, action, entity and kind of request, in any channel. A record with a conflicting correlation ID stays in the database.
4. If a match exists and is an answered petition or invitation, or a request the user removed that still waits and the copy comes from the same sender, the new copy is ignored ("Notification already answered" or "Notification already removed").
5. Otherwise, if a match exists, it merges: title, body, extras, source and presentation are replaced by the new values, the raw payload is replaced when the new one is not null, `TimestampCreated` is set to now, the state goes back to `New` and `OccurrenceCount` goes up by one. The record keeps its ID. It logs "Notification merged".
6. Otherwise it inserts a new record in the `Delivered` state, logs "Notification stored" and prunes.
7. Raises `OnNotificationAdded`, then renders if allowed. A request that expires by itself (a website's sign-in) is marked answered when it expires, while the app runs.

An intent without a `CorrelationId` never merges. Each one becomes a new record.

### Record IDs

The ID is the hex SHA-256 hash of the channel, action, entity ID, correlation ID, title, body, the extras sorted by key, and the source. `NotificationIntent.ComputeId` returns this hash, so code that built the same intent can find the record again.

Two cases break that. When a record with the same correlation ID exists but is not merge-compatible, the new record's ID gets a random salt. When an intent is merged, the record keeps the ID of the event that created it, which may have a different source, title or extras. Code that needs to find records for an event after merges should query by channel, action and correlation ID, as `MarkNotificationsConsumedAsync` in `ContractOrchestratorService` does.

### Retention

After each insert, `PruneAsync` keeps at most 100 records per channel and 1000 in total, deleting the oldest by `TimestampCreated`. A request that still waits for the user's answer is never pruned, unless the user removed it from the list and it can't be answered anywhere else (`NotificationRequests.IsPrunable`). Merges do not prune.

### Filters

A filter is a function from `NotificationIntent` to [`NotificationFilterDecision`](../../NeuroAccessMaui/Services/Notification/NotificationFilterDecision.cs), with three flags: `IgnoreRender`, `IgnoreStore` and `IgnoreRoute`. The decisions of all filters are combined with OR. `AddAsync` uses the first two, and the router turns `IgnoreRoute` into `NotificationRouteResult.Ignored`.

Register a filter with `AddIgnoreFilter` and dispose the handle to remove it. Filters run for every intent, so keep them cheap.

```csharp
INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();

this.identityFilter = NotificationService.AddIgnoreFilter((NotificationIntent Intent) =>
{
	if (!string.Equals(Intent.Channel, Constants.PushChannels.Identities, StringComparison.OrdinalIgnoreCase))
		return NotificationFilterDecision.None;

	if (!string.Equals(Intent.EntityId, this.identityId, StringComparison.OrdinalIgnoreCase))
		return NotificationFilterDecision.None;

	return new NotificationFilterDecision(true, true, true);
});
```

The app registers two filters today, both for the life of the process. `XmppService` ignores notifications about the old identity once a new one is approved, and the account creation step in onboarding ignores those about the identity it is replacing. The check that skips chat notifications while that chat is open is done in `XmppService` itself, not with a filter.

## The notifications page and other readers

[`NotificationsPage`](../../NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml) is opened from the bell on Home (`OpenNotificationsCommand` in [`HomeViewModel`](../../NeuroAccessMaui/UI/Pages/Main/HomeViewModel.cs)). Home shows the number of unread records and refreshes it on `OnNotificationAdded`.

The page, with [`NotificationsViewModel`](../../NeuroAccessMaui/UI/Pages/Notifications/NotificationsViewModel.cs):

- Lists the requests that wait for the user under Needs you, then the notices of today and of earlier days, newest first, 50 notices at a time with Show more.
- Searches the loaded rows by title and subtitle.
- Shows an icon and tint per kind of request or channel, and a dot on unread rows.
- Opens a row with `OpenAsync`.
- Has Clear all and Edit (Done while the list is edited) as plain text actions on a line between the header and the list, and removes rows as described in [Removing notifications](../notifications.md#removing-notifications).
- Reloads on `OnNotificationAdded` while it is visible.

Other features read notification records as data, so a change to a producer's channel, action, correlation ID or extras can break them:

- [`TokenUnreadTracker`](../../NeuroAccessMaui/Services/Wallet/Tokens/TokenUnreadTracker.cs) counts unread `Tokens` records per token ID and marks them read when the token's details are opened.
- `MyContractsViewModel` lists unanswered requests to see a contract from `Petitions` records that have a `contractId` extra.
- `ContractsNeedingYou` lists the requests to see a contract under Needs you in Contracts, also those the user removed from the notification list.
- `ThingAccessNotifications` reads the requests for access to things, also those the user removed from the notification list.
- Home lists the newest requests under Needs you and counts unread records for the bell.

Reading records looks like this:

```csharp
INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
IReadOnlyList<NotificationRecord> Unread = await NotificationService.GetAsync(new NotificationQuery()
{
	Channels = [Constants.PushChannels.Tokens],
	States = [NotificationState.New, NotificationState.Delivered]
}, CancellationToken.None);
```

`OnNotificationAdded` is the only event. It is raised when a record is inserted, merged, marked read, consumed, removed or deleted, and the arguments do not say which. Marking expired requests inside `GetAsync` raises no event.

## Known limitations

- There is no push on Windows.
- Old `NotificationEvent` records were not migrated. The legacy service loads the first four categories. Wallet has category number 4, outside that range, so old wallet events remain in storage even after the one-time token cleanup runs.
- Identical intents without a correlation ID are inserted with the same ID, and are collapsed into one the next time that ID is looked up.
- Some push rules do not match their XMPP producers: the provisioning rules set no correlation ID, and the signature petition rule uses `OpenProfile` instead of `OpenPetition`. Their push and XMPP records do not merge.
- The `OpenPresenceRequest` and `OpenProfile` routes navigate and then return `Deferred`, so the intent is queued and `MyContactsPage` is opened a second time.
- A push shown by Android or iOS while the app was closed or in the background is stored only when the user taps it. One the user dismisses is not stored; the message itself still reaches the app over XMPP when it connects, and is stored then.
- When the app is closed, Android shows an identity push itself, so `PrepareIdentityPushAsync` cannot hide one that is news of nothing. It only keeps the tap from storing it.
- The Android channel names are not localized.
- On iOS, delivered OS notifications stay in Notification Center after the request is answered; Android removes all of the app's OS notifications when the app is opened.
- A contact request answered on another phone, or withdrawn, stays under Needs you until the user taps it while connected.
- `DeepLink`, `NotificationSource.Local`, `RenderOnly` and `Transient` are not used by the app.

## Source reference

| Type | Role |
| --- | --- |
| [`INotificationServiceV2`](../../NeuroAccessMaui/Services/Notification/INotificationServiceV2.cs), implemented by [`NotificationServiceV2`](../../NeuroAccessMaui/Services/Notification/NotificationServiceV2.cs) | Stores, merges, prunes and consumes notifications. The single entry point for every producer. |
| [`NotificationIntent`](../../NeuroAccessMaui/Services/Notification/NotificationIntent.cs) | What a producer hands to the service: text, channel, action and routing data. |
| [`NotificationRecord`](../../NeuroAccessMaui/Services/Notification/NotificationRecord.cs) | The stored form, in the `NotificationsV2` collection of the local Waher database. |
| [`INotificationRenderer`](../../NeuroAccessMaui/Services/Push/INotificationRenderer.cs) | Shows an OS notification. One implementation per platform. |
| [`NotificationIntentRouter`](../../NeuroAccessMaui/Services/Notification/NotificationIntentRouter.cs) | Maps an intent's action to a page and navigates there. |
| [`NotificationFilterRegistry`](../../NeuroAccessMaui/Services/Notification/NotificationFilterRegistry.cs) | Runtime ignore rules that can skip storing, rendering or routing. |
| [`PushNotificationService`](../../NeuroAccessMaui/Services/Push/PushNotificationService.cs) | Gets the Firebase token, reports it to the broker and registers the push rules. |
| [`PushRuleDefinitions`](../../NeuroAccessMaui/Services/Push/PushRuleDefinition.cs) | The rules the broker uses to turn XMPP stanzas into push payloads. |
| [`PushNotificationParser`](../../NeuroAccessMaui/Services/Push/PushNotificationParser.cs) | Turns the key/value data of a push into an intent, the same way on Android and iOS. |

All of these are singletons registered in `RegisterTypes` in [`PageAppExtension`](../../NeuroAccessMaui/UI/PageAppExtension.cs). `INotificationServiceV2` has no `ServiceRef` property. Inject it in the constructor, as [`NotificationsViewModel`](../../NeuroAccessMaui/UI/Pages/Notifications/NotificationsViewModel.cs) does, or resolve it with `ServiceRef.Provider.GetRequiredService<INotificationServiceV2>()`.

`ServiceRef.NotificationService` is a different, older service ([`NotificationService`](../../NeuroAccessMaui/Services/Notification/NotificationService.cs) with `NotificationEvent` classes). It reads and deletes events stored by earlier versions. Contact and thing views still read them, and provisioning requests can still be opened. Keep the concrete event types and their full names for Waher deserialization.

---

[All documentation](../README.md)
