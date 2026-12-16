# Notifications and requests

A contract update can reach the app over a live connection or through a push notification. Both paths can produce the same entry in the notification list. The system banner, the stored entry and the page that opens on a tap each have their own rules.

## Trace a contract update

```mermaid
flowchart TD
    Event["Contract updated"] -->|Connected| Live["XMPP handler"]
    Event -->|Offline and rule matches| Push["Firebase push"]
    Live --> Store["NotificationServiceV2"]
    Push -->|Handled by the app| Store
    Push -->|OS displays alert| Tap["User taps alert"]
    Tap --> Store
    Store -->|Store or merge| List["In-app list"]
    List -->|Tap row| Route["NotificationIntentRouter"]
    Store -->|Open tapped event| Route
    Route -->|Window ready| Contract["Contract or contract list"]
    Route -->|Still starting| Queue["Defer until a page exists"]
```

1. **Delivery.** Check which path handled the update. A background app can still have an XMPP connection. The broker may have no reason to send a push.
2. **Storage.** Compare `CorrelationId`, `Action`, `EntityId` and request kind on both paths. A missing correlation ID prevents merging. An unrelated event needs its own ID.
3. **Opening.** For `OpenContract`, follow `EntityId` or `Extras["contractId"]` to the [router](../NeuroAccessMaui/Services/Notification/NotificationIntentRouter.cs). If the contract cannot be opened, the destination is the contract list.

For the user interface side, [follow the row command through the view model](architecture.md#follow-a-notification-tap).

## Troubleshooting

| Symptom | Check first | Follow up |
| --- | --- | --- |
| No push arrives | Confirm the device is offline from XMPP, the broker supports push and the correct Firebase file is in the build. | Look for `Push token reported.` and `Push rules registered.`. Check [registration](configuration/push-notifications.md#token-acquisition-and-reporting) and [OS permissions](configuration/push-notifications.md#permissions). |
| The row appears without a banner | Check `StoreOnly`, silent payloads and `IgnoreRender`. | See [platform behavior](#who-shows-what). iOS suppresses foreground banners. |
| Two rows appear | Compare both sources' event IDs, action, entity and request kind. | Inspect [record IDs](reference/notification-routing.md#record-ids) and the log for `Notification stored` versus `Notification merged`. |
| Unrelated events merge | Check whether the producer reuses a correlation ID. | Give each logical event a distinct ID on both paths. |
| A tap does nothing | Check `actionType`, required extras and `IgnoreRoute`. | Inspect [the route result](#taps-actions-and-routing). A cold start can defer navigation until the user finishes sign-up. |
| A request stays under Needs you | Opening a request marks it read. Answering or expiry ends it. | Check [request state](#requests-waiting-answered-and-expired) and [its tests](../tests/NeuroAccessMaui.UnitTests/Notifications). |

## Who shows what

| Situation | OS notification | In the app |
| --- | --- | --- |
| XMPP event while the app runs | None, because producers use `StoreOnly`. | The record appears in the list and the Home badge. Contract invitations, requests to see a contract and granted access also show a [`NotificationToastView`](../NeuroAccessMaui/UI/Controls/Toasts/NotificationToastView.xaml.cs) toast for six seconds. Tapping the toast marks the matching records consumed and routes the intent. Requests to see an identity or sign data open their petition page directly when the requestor's identity is known. |
| Push on Android, app closed or in the background | Yes, shown by Android itself from the push's notification part, in the channel the rule names. | Nothing until the user taps it. The tap stores the record and opens it. |
| Push on Android, app in the foreground, or a push without a notification part | Yes, from [`AndroidNotificationRenderer`](../NeuroAccessMaui/Platforms/Android/Services/Push/AndroidNotificationRenderer.cs), unless the push is silent. | The record is stored. |
| Push on iOS, app closed or in the background | Yes, shown by iOS itself from `aps.alert`. | Nothing until the user taps it. The tap stores the record and opens it. |
| Push on iOS, app in the foreground | No banner. `NotificationDelegate.WillPresentNotification` stores the push as `StoreOnly` and answers with no presentation options. | The record is stored. |
| Push without an alert on iOS, delivered to `DidReceiveRemoteNotification` | None. Such a push is silent. | The record is stored. A push with an alert is left to `WillPresentNotification` and to the tap, which iOS also call. |
| Windows | None. [`DefaultNotificationRenderer`](../NeuroAccessMaui/Services/Push/DefaultNotificationRenderer.cs) does nothing and there is no push. | XMPP records appear as on the other platforms. |

On Android, `MainActivity.OnResume` cancels all of the app's OS notifications, so opening the app clears its entries in the notification shade.

## Taps, actions and routing

`OpenAsync(Id, CancellationToken)` marks a notice `Consumed` and a request `Read`, rebuilds an intent from the record and calls `INotificationIntentRouter.RouteAsync` with `FromUserInteraction` set to true. A request that has expired opens no page: it is marked answered, and the router's `ShowNoLongerAvailableAsync` says it is no longer available. On a tap that starts the app, that message waits for the first page and is shown by `ProcessPendingAsync`. `MarkConsumedAsync` marks a record consumed without routing, for code that has already opened the page.

The router returns a [`NotificationRouteResult`](../NeuroAccessMaui/Services/Notification/NotificationRouteResult.cs):

| Result | Meaning |
| --- | --- |
| `Success` | Navigation happened. |
| `NoHandler` | The action is `Unknown`, or required data such as the entity ID is missing. |
| `Failed` | An exception was logged, or the petition is no longer available (the user sees an alert). |
| `Deferred` | No page is showing yet. `OpenAsync` queues the intent. |
| `Ignored` | A filter set `IgnoreRoute`. |

A tap that starts the app arrives before any page exists, so it is deferred. [`LoadingPage`](../NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.cs) calls `ProcessPendingAsync` after it has shown `MainPage` for an onboarded user, and `OpenAsync` drains the queue itself if a page appeared in the meantime. Routing goes through `ServiceRef.NavigationService`, see [Navigation](navigation.md).

### Routing table

| Action | Opens | Reads |
| --- | --- | --- |
| `OpenChat` | `ChatPage` | `EntityId` as the JID. Looks up the contact for its name and legal ID. |
| `OpenIdentity` | `KycApplicationStatusPage` when a KYC application exists for the identity and is not approved, otherwise `ViewIdentityPage` | `EntityId` as the identity ID, extra `state` |
| `OpenContract` | The contract, through `ContractOrchestratorService.OpenContractAsync`. `MyContractsPage` when there is no ID or the contract cannot be opened. | `EntityId` or extra `contractId`. Extras `kind` set to `invitation`, `role`, `fromJid` and `message` for invitations. |
| `OpenToken` | Token details through `NeuroWalletOrchestratorService.OpenTokenFromNotificationAsync`, or the token list with a message when the token is gone | `EntityId` or extra `tokenId` |
| `OpenBalance` | `MainPage` on the wallet tab. While the tab is shown, it marks balance notices `Consumed` each time it shows a balance from the server. | Nothing |
| `OpenPetition` | `PetitionIdentityPage` (extra `requestedIdentityId`), `PetitionSignaturePage` (extras `signatoryId` and `contentToSign`) or `PetitionContractPage` (extra `contractId`). `MyContactsPage` otherwise. | Extras, completed from stored `Petitions` records with the same petition ID, and their raw payload as the requestor's identity |
| `OpenPresenceRequest` | `MyContactsPage` | Nothing |
| `OpenProfile` | `MyContactsPage`, the same as `OpenPresenceRequest` | Nothing |
| `OpenSettings` | `SettingsPage` | Nothing |

A push carries less data than the XMPP stanza, which is why the petition route first looks for a stored XMPP record of the same petition.

## Requests: waiting, answered and expired

[`NotificationRequests`](../NeuroAccessMaui/Services/Notification/NotificationRequests.cs) is the one set of rules for requests. It is plain .NET, and the unit tests in `tests/NeuroAccessMaui.UnitTests/Notifications` cover it. A request waits under Needs you, in the list and on Home, from when it comes until it is answered, declined or expires, or the user removes it. Opening it only marks it read. Once it is answered, declined or expired it is marked `Consumed` and is no longer listed (`IsListed`). Its record is kept, so a later copy of it, and the pages that show requests where they live, still find it.

| Kind | Stored by | Answered where | Marked answered by |
| --- | --- | --- | --- |
| ID request | `XmppService` | `PetitionIdentityPage`, opened on arrival or from the notification | The page's answer, or the automatic no for a compromised or rejected ID in `ContractOrchestratorService` |
| Signature | `XmppService` | `PetitionSignaturePage`, or a website sign-in confirmed on `SignInPage` | `PetitionSignatureAnswer`, the automatic no for a compromised or rejected ID, or expiry for a website sign-in |
| Peer review | `XmppService` | `PetitionPeerReviewPage` | The page's answer, or the automatic no in `PeerReviewRequests` |
| Contract access | `ContractOrchestratorService` | `PetitionContractPage`, from the notification or from Needs you in Contracts | `RespondToContractPetitionAsync` |
| Contract invitation | `ContractOrchestratorService` | The contract, from the notification or from Contracts | Signing it, in the app or on another phone; the contract being deleted, obsoleted, rejected or failed; declining it deletes its records |
| Contact request | `ContactRequests` | The contact request sheet, Contacts, Chats, the contact card | `ContactRequests.RemoveAsync` deletes its records; a tap on one that no longer waits, while connected, marks it answered |
| Thing access | `ThingAccessNotifications` | `ThingAccessPage`, from the notification or My things | `ThingAccessNotifications.MarkAnsweredAsync` and `MarkAnsweredForThingAsync` |

`MarkAnsweredAsync(Kind, Sender, CorrelationId)` marks only records with the same correlation ID, kind of request and sender, because whoever sends a petition chooses its ID. An invitation is matched by its contract instead.

### Expiry

A website's sign-in request is a signature request in the form a server's quick login gives: its petition ID is what it asks to sign, in Base64 for URLs (`IsWebsiteSignIn`). The server forgets a sign-in five minutes after it made the code, so the app marks such a request answered `SignInLifetime` (five minutes) after it came (`ExpiresAt`, `HasExpired`). `GetAsync` marks expired requests before it returns records, so every reader agrees, and a timer started when the request is stored marks it while the app runs. Every other request waits until it is answered.

### Removing notifications

The user removes one notification with a swipe to the left, or with the remove button each row shows while the list is edited. That button is the way without a swipe, for example with a screen reader. Clear all, at the top of the list, removes every notice. `DismissAsync` does the removing:

- A notice is deleted (`DismissalOf` gives `Delete`).
- A request is hidden (`Hide`): `DismissedAt` is set and it is marked read. It is not answered and whoever asked is not told. A later copy of it does not bring it back while it still waits, if the copy comes from the same sender (`StaysHiddenWhenRepeated`). Once the request is answered, the same person asking again is a new request and shows again; so does a copy from another sender, such as a real invitation to a contract after a forged one to the same contract was removed.
- Removing a request that still waits asks first (`AsksBeforeDismissing`), and says where it can still be answered (`PlaceOf`): invitations and requests to see a contract in Contracts, contact requests in Contacts, access to things in My things. ID, signature and peer review requests live only in their notification, so the message says they can't be answered later.

The page hides what was removed at once and offers Undo in a banner at the top. Nothing is changed on the phone until the user removes something else or leaves the page.

## Adding a notification type or an action

### A new notification type

1. Pick a channel in `Constants.PushChannels`. For a new channel, add the constant, an Android channel in `MainActivity.CreateNotificationChannels`, and an icon case in `NotificationChannelToSvgConverter`.
2. Pick an action. If none fits, add one (see the next list).
3. Choose the `CorrelationId` that identifies the logical event, and the `EntityId` and extras the route needs. The push rule must produce the same action, entity ID and correlation ID, or the two records will not merge.
4. [Localize the title and body](contributing.md#translations) in English, Swedish, Spanish and Portuguese and update the designer properties.
5. Build the intent in the XMPP event handler and call `AddAsync` with `NotificationSource.Xmpp`. Use `StoreOnly`, like the other XMPP producers, unless you mean to show an OS notification while the app runs. Catch and log errors so a notification failure never breaks the event handler:

	```csharp
	NotificationIntent Intent = new()
	{
		Channel = Constants.PushChannels.Contracts,
		Title = ServiceRef.Localizer[nameof(AppResources.NotificationContractWasUpdatedTitle), Name],
		Body = ServiceRef.Localizer[nameof(AppResources.NotificationContractUpdatedBody)],
		Action = NotificationAction.OpenContract,
		EntityId = ContractId,
		CorrelationId = ContractId,
		Presentation = NotificationPresentation.StoreOnly
	};

	Intent.Extras["contractId"] = ContractId;

	try
	{
		INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
		await NotificationService.AddAsync(Intent, NotificationSource.Xmpp, null, CancellationToken.None);
	}
	catch (Exception Ex)
	{
		ServiceRef.LogService.LogException(Ex);
	}
	```

6. If the event should reach the user while the app is closed, add a `PushRuleDefinition` in `PushRuleDefinitions.Build`, with localized strings encoded with `JSON.Encode`. The rule-set hash changes, so every installed app registers the new rules on its next token check.
7. Test the event live over XMPP, as a push with the app closed, as a tap on the OS notification and as a tap in the list. Check that the XMPP and push copies end up as one record.

### A new action

1. Add a member to `NotificationAction` with the next unused number. Never rename or renumber existing members: stored records keep the action by name, push rules send it by name, and serialized intents on Android and iOS carry it as a number.
2. Add a case to the switch in `NotificationIntentRouter.RouteAsync` and a handler that navigates with `ServiceRef.NavigationService` and returns a `NotificationRouteResult`. The settings handler is the simplest model:

	```csharp
	private async Task<NotificationRouteResult> RouteSettingsAsync(CancellationToken CancellationToken)
	{
		await ServiceRef.NavigationService.GoToAsync(nameof(SettingsPage));
		return NotificationRouteResult.Success;
	}
	```

3. Return `NoHandler` when required data is missing, and only return `Deferred` when nothing was opened, since a deferred intent is routed again later.
4. Set the action in every producer and push rule for the event.

### Verify both delivery paths

Use a test account and a second device or session to create the event. Keep the action and IDs available for comparison.

| Run | Expected result |
| --- | --- |
| Connected over XMPP | One list row. Open it and verify the destination and read state. |
| Disconnected with a matching push rule | Tap the platform alert and verify the same destination after startup. |
| Both copies delivered | A compatible update keeps the existing record ID and increments `OccurrenceCount`. An answered request stays answered. |
| Destination unavailable | Check the fallback in the routing table. An expired request should explain why it can no longer open. |

## Related documentation

- [Set up push notifications](configuration/push-notifications.md) covers Firebase, broker support, payloads and device permissions.
- [Notification records](reference/notification-routing.md) covers readers, filters, deduplication and retention.

---

[All documentation](README.md)
