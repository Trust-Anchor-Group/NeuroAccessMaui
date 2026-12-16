# Invitation formats and transfer handling

[Sign-up](../onboarding.md) receives invitations from providers and from other devices. Treat the full URI and the QR code as private account data.

An invitation is a link of the form:

```text
obinfo:<domain>:<code>:<key>:<iv>
```

`<key>` and `<iv>` are Base64. The key must be 16, 24 or 32 bytes and the IV 16 bytes. Invitations that choose a provider are created by the provider. Invitations that move an identity to a new device are created by the app, as described in [Transferring an identity to another device](#transferring-an-identity-to-another-device).

## Reading an invitation

[`OnboardingLink`](../../NeuroAccessMaui/Links/OnboardingLink.cs) reads an invitation in these stages:

1. Checks the structure. The domain must be a DNS name with a dot that does not end in `.local` or `.localhost`.
2. Posts the code as `text/plain` to `https://<domain>/Onboarding/GetInfo`, with a 15 second timeout and a 2 MB limit on the response.
3. Decodes the Base64 response and decrypts it with AES in CBC mode with PKCS7 padding, using the key and IV from the link.
4. Parses the XML with DTDs prohibited. The root element must be in the onboarding namespace of `ContractsClient`, and the document must contain an `ApiKey` element or an `Account` element with `userName`, `password` and `domain`.

A failure is logged as `OnboardingInvitationReadFailed` with the stage and the exception type only, since the message could reveal the invitation.

The Welcome step then reads the elements of the invitation with `InvitationReader`, without applying them:

| Element | Attributes | Effect |
| --- | --- | --- |
| `ApiKey` | `key`, `secret`, `domain` | Selects the provider with an API key and secret. Without `domain`, the invitation is invalid. |
| `Account` | `userName`, `password`, `passwordMethod`, `domain` | Selects the provider and prepares to sign in to the existing account. Without `domain` or `userName`, the invitation is invalid. |
| `LegalId` | | The exported signing keys, imported when the app signs in |
| `Transfer` | | Contains the other elements, which are processed in turn |
| Any other element | | Ignored, and not logged. This includes the `Pin` element that a transfer contains. |

A sheet, `ProviderConfirmSheet`, then names the provider, and for an `Account` the username, with Continue and Cancel. Only when the user continues does the step select the provider. An invitation with an `Account` then creates an [`OnboardingTransferContext`](../../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingTransferContext.cs), with the account, its password, its provider and its keys, and moves the account as described next.

If the move is done and the invitation contained an identity, onboarding goes to `DefinePassword`. Otherwise it goes on from the `Welcome` step (`OnboardingRules.StepAfterInvitation`), whatever step is on screen, and an invitation with only an `ApiKey` moves to `ValidatePhone`. A link that opens the app on a phone with an account is read while the step it resumes at shows, so going on from that step would pass over `ValidatePhone`. An invitation with neither is rejected as invalid.

## Transfer handling

`OnboardingViewModel.TryFinalizeTransferAsync` runs [`AccountMoveRunner`](../../NeuroAccessMaui/UI/Pages/Onboarding/AccountMoveRunner.cs), plain .NET that unit tests run with fakes, with [`AccountMoveHost`](../../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/AccountMoveHost.cs) and [`AccountMoveSession`](../../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/AccountMoveSession.cs). A move ends with the moved account in the profile, or with everything on this phone as it was:

1. If the profile now holds an approved ID, the move stops before anything changes.
2. [`AccountMoveBackup`](../../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/AccountMoveBackup.cs) saves everything a move can change: the account, its password hash, the ID, the provider, its key and secret, the service addresses, and this phone's keys, the runtime settings under the contracts client's key prefix.
3. The account's provider is selected. When it is another provider, the earlier provider's service addresses are cleared, so service discovery runs on the new provider; otherwise the legal service of the old provider would be asked, which refuses accounts of other servers (`GetLegalIdentitiesHandler` in the broker's `LegalComponent`).
4. It signs in with the transferred credentials, runs service discovery when the provider changed or services are missing, and needs at least the legal service.
5. It reads the account's identities. The broker answers this for any of its own accounts, without a signature, so no key is stored on this phone before it.
6. If the profile now holds an approved ID, the move stops.
7. It imports the keys from `LegalId`, if present. The contracts client writes them into this phone's key settings and stores the account's identity keys.
8. It picks an approved identity, or else a pending one, that is valid today, has a valid client signature, and whose private key the app now holds.
9. If the profile now holds an approved ID, the move stops.
10. It stores the account and the chosen identity in the profile. This is the last step that can fail the move.
11. It obsoletes the account's other approved and pending identities. A failure here doesn't undo the move.

The move counts as done only when the profile holds the moved account. Any other end, also a timeout or a refusal halfway, puts everything saved back, has the app's contracts client load this phone's keys again, and removes the identity and contract keys stored for the moved account. An approved ID of the account on this phone that arrived meanwhile is kept. A request that gets no answer arrives as the XMPP library's made-up recipient-unavailable error, and counts as a timeout; forbidden, not allowed and not authorized answers count as a refusal.

The user is told what happened: `SignUpMoveNotReached`, `SignUpMoveRefused`, `SignUpMoveTimedOut` or `SignUpMoveFailed`, each saying that nothing on this phone was changed and that scanning the code again tries again; `SignUpMoveApprovedKept` when an approved ID stopped the move, after which onboarding goes on to `DefinePassword`; or `SignUpMoveCleanupFailed` when the account was moved but some of its other IDs couldn't be closed. After a failed move the welcome step stays, and the pending code is forgotten.

## Where invitations come from

- The Welcome step, by typing, pasting or scanning a QR code.
- A link that opens the app before onboarding is complete. [`IntentService`](../../NeuroAccessMaui/Services/Intents/IntentService.cs) queues it, `LoadingPage` passes it as `PendingIntentUri`, and the coordinator hands it to the Welcome step when it starts.
- A link that opens while the app runs. `OnboardingLink.PrepareAsync` reads the invitation first and opens onboarding with it as `PreparedInvitation`, so it is not fetched twice. The link can be claimed only while the profile has no account and its registration step is `GetStarted` or `ContactSupport`. Otherwise opening the link shows `ThisCodeCannotBeClaimedAtThisTime`.

## Transferring an identity to another device

Transfer in Settings, handled by `SettingsViewModel.Transfer`, moves the user's account and identity to a new device:

1. After the user confirms and enters the password, the old device writes a `Transfer` element with the exported signing keys, a `Pin` element and an `Account` element with the domain, user name, password hash and hash method.
2. It encrypts the XML with AES-CBC under a random key and IV, and sends it in an `Info` element marked `once="true"` and expiring after one minute to `onboarding.id.tagroot.io`, which returns a code.
3. It builds `obinfo:id.tagroot.io:<code>:<key>:<iv>`, remembers the code, and shows it as a QR code on `TransferIdentityPage`.
4. The new device scans the code within the minute and onboards as described above. It ignores the `Pin`, so the user sets a new password there.
5. When the code has been used, the server sends the old device a `Delivered` message. `XmppService.TransferIdDelivered` checks that the code is one it created, disconnects, clears the profile, and opens onboarding with `FullSetup`.

---

[All documentation](../README.md)
