[Neuro-Access](../README.md) / [Handbook](README.md)

# Sign up or move to a new phone

[Choose a starting point](#welcome) / [Transfer an account](#moving-an-account) / [Debug sign-up](#debugging) / [Change a step](#adding-or-changing-a-step)

## Welcome

On a fresh install, **How do you want to start?** has three answers. Pick the one that matches what you already have.

| Choose | What happens next |
| --- | --- |
| **I'm new** | Verify your phone number. The verification service selects a provider if you haven't chosen one. |
| **I have an invite code** | Paste or scan the code. Review the provider name before continuing. Cancel to leave the invitation unused. |
| **From my old phone** | Use the transfer code shown on the old phone. [Follow the transfer steps](#moving-an-account). |

For a new account, follow the phone and email prompts, choose a username, then set a PIN. On supported devices you can also turn on face or fingerprint unlock. Sign-up applies for a basic identity. A provider can ask for more details through a separate [identity application](kyc.md).

## Moving an account

1. On the old phone, open **Settings** and choose the transfer option. Confirm the move and authenticate.
2. On the new phone, choose **From my old phone** and scan the QR code within one minute.
3. Check the provider and account before continuing. The transfer code is for one use. Keep it private.
4. Follow the remaining prompts and set a PIN on the new phone. After delivery, the old phone returns to sign-up.

If the receiving phone already has an approved identity, the app stops the move. If sign-up on that phone is incomplete, check the replacement message before proceeding. [Transfer handling](#transfer-handling) explains what the app restores on failure.

## Why did sign-up start in the middle?

The app chooses a starting step from the saved profile and reevaluates the [skip rules](#skip-rules) as the user moves. Check the [scenario](#scenarios) before treating a missing step as a bug.

| Observation | First place to look |
| --- | --- |
| Phone verification opens immediately | An account exists but setup still needs an identity. |
| The PIN screen opens first | The profile already has an approved or pending identity. |
| Email verification never opens | Check whether the phone service issued a [temporary code](#temporary-otps-and-test-numbers). |
| The phone field is read-only | Reverification and an existing account can require the stored number. |
| Sign-up opens again after finishing | Check for both a legal identity and a local password in [TagProfile](services.md#tagprofile). |

## Scenarios

| Scenario | Trigger | Normal path |
| --- | --- | --- |
| `FullSetup` | Fresh or incomplete profile, invitation or transfer | Welcome → phone → email → username → basic identity → PIN → optional biometrics → Home |
| `ChangePin` | Authenticated password change in Settings | PIN → optional biometrics → finish |
| `ReverifyIdentity` | Revoked or compromised identity | Phone → email → basic identity → finish |

## How the flow is built

[OnboardingPage](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml) hosts a `ViewSwitcher`. Moving between steps changes the selected view on that page. [OnboardingViewModel](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingViewModel.cs) coordinates the flow.

1. [OnboardingRules](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingRules.cs) selects a base sequence and starting step. The coordinator rebuilds the active sequence in descriptor order before each move.
2. `ResolveStepWithSkipping` walks in the requested direction until it finds an eligible step. Back is restricted at PIN setup, biometrics and finalization.
3. `CurrentStep` selects the matching `StateKey` and updates the header. Each step initializes once and receives `OnActivatedAsync` when selected. `OnNextAsync` can return `false` to keep the user there.
4. `CompleteOnboardingAsync` returns to [LoadingPage](../NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.cs), which checks the profile again. Full setup skips the separate finish screen.

## Skip rules

`OnboardingRules.TryGetSkipReason` decides whether a step is passed over. The coordinator evaluates it on every move, so a step that becomes unnecessary during the flow is skipped from then on.

| Step | Skipped when | Reason in the log |
| --- | --- | --- |
| Any step | The step has been marked as completed with `MarkStepCompleted`. Only `Biometrics` does this. | `StepCompleted` |
| `Welcome` | Never | |
| `ValidatePhone` | The scenario is not `ReverifyIdentity`, and a pending transfer includes a legal identity or the profile has an approved or pending identity | `IdentityAlreadyEstablished` |
| `ValidateEmail` | A temporary OTP was used on the phone step | `TemporaryOtpUsed` |
| `ValidateEmail` | The same condition as `ValidatePhone` | `IdentityAlreadyEstablished` |
| `NameEntry` | The scenario is not `ReverifyIdentity`, and the profile has an account or a transfer is pending | `AccountAlreadySelected` or `AccountTransferred` |
| `CreateAccount` | The scenario is not `ReverifyIdentity`, and a pending transfer includes a legal identity or the profile has an approved identity | `AccountTransferred` or `IdentityAlreadyPresent` |
| `DefinePassword` | The scenario is not `ChangePin` and the profile has a local password | `PasswordAlreadyDefined` |
| `Biometrics` | Biometric authentication is already on | `BiometricsAlreadyEnabled` |
| `Biometrics` | The device does not support it | `BiometricsUnavailable` |
| `Finalize` | Never | |

## Adding or changing a step

- **Order.** Update [OnboardingStep](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingStep.cs), `BaseSequence` and `InitializeDescriptors` together. The descriptor order controls movement.
- **Decisions.** Check `InitialStep`, `TryGetSkipReason`, `IsBackRestricted` and [SignUpPosition](../NeuroAccessMaui/UI/Pages/Onboarding/SignUpPosition.cs). Test forward, back and resume with a partly completed profile.
- **View.** Derive from [BaseOnboardingView](../NeuroAccessMaui/UI/Pages/Onboarding/BaseOnboardingView.cs) and [BaseOnboardingStepViewModel](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/BaseOnboardingStepViewModel.cs). Register the pair in [PageAppExtension](../NeuroAccessMaui/UI/PageAppExtension.cs) and the step with the coordinator. The XAML `StateKey` must match the enum name. Use `x:FactoryMethod="Create"` as the other steps do.
- **Checks.** [Localize the text](contributing.md#translations), add [automation IDs](../tests/contracts/automation-ids.md) and cover the decision in [Onboarding tests](../tests/NeuroAccessMaui.UnitTests/Onboarding). Preview the [catalog scenarios](../DevTestPlatform/README.md#current-catalog) before exercising a real account.

## Step reference

### ValidatePhone and ValidateEmail

[CodeStepViewModel](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/CodeStepViewModel.cs) shows [CodeEntryView](../NeuroAccessMaui/UI/Pages/Onboarding/Views/CodeEntryView.xaml) on the same step. Sending uses `/ID/SendVerificationMessage.ws`. The sixth digit triggers verification through `/ID/VerifyNumber.ws`. [CodeEntryRules](../NeuroAccessMaui/UI/Pages/Onboarding/CodeEntryRules.cs) controls the retry state.

| Case | Expected behavior |
| --- | --- |
| New number | The app suggests a country code. It requires at least four digits and drops the leading zero for Swedish numbers. |
| No invitation | Successful phone verification supplies the provider settings. |
| Wrong code | The attempt consumes that code. Wait for the countdown before requesting a fresh one. |
| Resend before verification | The app requests the waiting code. The usual wait is 60 seconds for phone, 10 in Debug, or 30 seconds for email. |
| Expired code or HTTP 400 for no pending code | Request a new code. |
| HTTP 429 | The step shows when sending can resume or offers support if blocked. |

### Temporary OTPs and test numbers

The verification service on `id.tagroot.io` decides whether a phone number gets a temporary code. It says so in the `IsTemporary` field of the send response and the `Temporary` field of the verify response. The app has no list of test numbers, so ask the team that runs the service which numbers are set up for testing.

After a temporary code:

- The app stores the time in `TagProfile.TestOtpTimestamp`.
- `ValidateEmail` is skipped.
- `DefinePassword` shows the `TestOtpUsed` warning when the PIN is saved, which tells the user that the app will stop working in about a week. The app itself does not enforce this.
- If the profile already has a phone number that was not verified with a temporary code, the phone step refuses a number that would get one, with `SwitchingToTestPhoneNumberNotAllowed`.

### NameEntry and CreateAccount

[NameEntry](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/NameEntryOnboardingStepViewModel.cs) creates the XMPP account. [UsernameRules](../NeuroAccessMaui/UI/Pages/Onboarding/UsernameRules.cs) checks the name locally. If the server reports a conflict, the user can choose an available alternative.

[CreateAccount](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/CreateAccountOnboardingStepViewModel.cs) applies for the **basic identity** on that account. [IdentitySetupRunner](../NeuroAccessMaui/UI/Pages/Onboarding/IdentitySetupRunner.cs) submits the verified phone, email and country, remembers the application ID and marks the application ready for approval.

If the reply is lost, the provider may already have approved the ID. [IdentityContinuationRules](../NeuroAccessMaui/UI/Pages/Onboarding/IdentityContinuationRules.cs) checks the remembered ID, verified details and [adoption rules](../NeuroAccessMaui/UI/Pages/Kyc/KycAdoptionRules.cs) before reusing it. An approved match can be adopted immediately. A pending match can be marked ready again outside reverification. Replacing the keys prematurely could make an approved identity unusable.

[AccountSetupRules](../NeuroAccessMaui/UI/Pages/Onboarding/AccountSetupRules.cs) controls the waiting, offline, timeout and failure states. A timeout preserves the profile. Rejection, obsolescence or compromise takes the user back to phone verification.

### PIN and biometrics

[PIN entry rules](../NeuroAccessMaui/UI/Pages/Onboarding/PinEntryRules.cs) control when to show a mismatch. The profile checks strength and stores the local password. The biometric option becomes active only after a successful device check.

## Debugging

Use the log to reconstruct the scenario, the chosen sequence and the first unexpected decision. Remove account and invitation details before sharing traces.

| Message | Tags | Meaning |
| --- | --- | --- |
| `Onboarding scenario selected.` | `Scenario` | The page opened |
| `Onboarding navigation arguments missing. Using defaults.` | | The page was opened without arguments |
| `Built onboarding sequence.` | `Scenario`, `Steps` | The active sequence was built or changed |
| `Runtime skipped onboarding step.` | `Step`, `Reason` | A skip rule held. Logged once per step. |
| `Onboarding step marked as completed.` | `Step`, `Scenario` | A step called `MarkStepCompleted` |
| `Resuming FullSetup with existing account. Restarting 2FA.` | `Account` | `FullSetup` started at `ValidatePhone` |
| `Transfer context applied.` | `HasLegalIdentity` | An invitation contained an account |
| `XMPP connect result: ...` | | The result of signing in to a transferred account |
| `Invitation accepted.` | `Transfer`, `ReplacesAccount` | The user continued on the sheet that names the provider |
| `Invitation declined.` | | The user cancelled that sheet; nothing was applied |
| `Transfer context cleared.` | | A pending account transfer was forgotten |
| `Deferred transfer connection attempt finished.` | `Success`, `HasLegalId` | The Welcome step finished a transfer |
| `Identity application can't be continued; applying again with new keys.` | | `CreateAccount` found that the application it sent can't be used again |
| `Legal identity application failed during onboarding.` | | `CreateAccount` gave up after 30 seconds |
| `Removing the application of the replaced account from the profile.` | | A move from an old phone replaced the account of an unfinished sign-up |
| `Account move finished.` | `Outcome`, `Error` | A move from an old phone ended; `Error` is the error's type and message |
| `Account move undone; the earlier state is put back.` | | A move didn't end with the moved account in the profile |
| `Unfinished sign-up set aside to start over with another provider.` | | The user started over with the provider a code chose |
| `Onboarding completion triggered.` | `Scenario`, `Path` | The flow is about to return to `LoadingPage` |
| `OnboardingInvitationReadFailed` | `Stage`, `ExceptionType` | An invitation could not be read |

## Invitations and transfers

An invitation is a link of the form:

```text
obinfo:<domain>:<code>:<key>:<iv>
```

`<key>` and `<iv>` are Base64. The key must be 16, 24 or 32 bytes and the IV 16 bytes. Invitations that choose a provider are created by the provider. Invitations that move an identity to a new device are created by the app, as described in [Transferring an identity to another device](#transferring-an-identity-to-another-device).

### Reading an invitation

[`OnboardingLink`](../NeuroAccessMaui/Links/OnboardingLink.cs) reads an invitation in these stages:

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

A sheet, `ProviderConfirmSheet`, then names the provider, and for an `Account` the username, with Continue and Cancel. Only when the user continues does the step select the provider. An invitation with an `Account` then creates an [`OnboardingTransferContext`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingTransferContext.cs), with the account, its password, its provider and its keys, and moves the account as described next.

If the move is done and the invitation contained an identity, onboarding goes to `DefinePassword`. Otherwise it goes on from the `Welcome` step (`OnboardingRules.StepAfterInvitation`), whatever step is on screen, and an invitation with only an `ApiKey` moves to `ValidatePhone`. A link that opens the app on a phone with an account is read while the step it resumes at shows, so going on from that step would pass over `ValidatePhone`. An invitation with neither is rejected as invalid.

### Transfer handling

`OnboardingViewModel.TryFinalizeTransferAsync` runs [`AccountMoveRunner`](../NeuroAccessMaui/UI/Pages/Onboarding/AccountMoveRunner.cs), plain .NET that unit tests run with fakes, with [`AccountMoveHost`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/AccountMoveHost.cs) and [`AccountMoveSession`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/AccountMoveSession.cs). A move ends with the moved account in the profile, or with everything on this phone as it was:

1. If the profile now holds an approved ID, the move stops before anything changes.
2. [`AccountMoveBackup`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/AccountMoveBackup.cs) saves everything a move can change: the account, its password hash, the ID, the provider, its key and secret, the service addresses, and this phone's keys, the runtime settings under the contracts client's key prefix.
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

### Where invitations come from

- The Welcome step, by typing, pasting or scanning a QR code.
- A link that opens the app before onboarding is complete. [`IntentService`](../NeuroAccessMaui/Services/Intents/IntentService.cs) queues it, `LoadingPage` passes it as `PendingIntentUri`, and the coordinator hands it to the Welcome step when it starts.
- A link that opens while the app runs. `OnboardingLink.PrepareAsync` reads the invitation first and opens onboarding with it as `PreparedInvitation`, so it is not fetched twice. The link can be claimed only while the profile has no account and its registration step is `GetStarted` or `ContactSupport`. Otherwise opening the link shows `ThisCodeCannotBeClaimedAtThisTime`.

### Transferring an identity to another device

Transfer in Settings, handled by `SettingsViewModel.Transfer`, moves the user's account and identity to a new device:

1. After the user confirms and enters the password, the old device writes a `Transfer` element with the exported signing keys, a `Pin` element and an `Account` element with the domain, user name, password hash and hash method.
2. It encrypts the XML with AES-CBC under a random key and IV, and sends it in an `Info` element marked `once="true"` and expiring after one minute to `onboarding.id.tagroot.io`, which returns a code.
3. It builds `obinfo:id.tagroot.io:<code>:<key>:<iv>`, remembers the code, and shows it as a QR code on `TransferIdentityPage`.
4. The new device scans the code within the minute and onboards as described above. It ignores the `Pin`, so the user sets a new password there.
5. When the code has been used, the server sends the old device a `Delivered` message. `XmppService.TransferIdDelivered` checks that the code is one it created, disconnects, clears the profile, and opens onboarding with `FullSetup`.

## Source reference

| File | Role |
| --- | --- |
| [`OnboardingPage.xaml`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml) and [`OnboardingPage.xaml.cs`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml.cs) | The page, the step views and their registration |
| [`OnboardingViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingViewModel.cs) | The coordinator: navigation, the page header and account transfer |
| [`OnboardingRules`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingRules.cs) | Scenarios, sequences, skip rules, where a scenario starts and ends |
| [`CodeStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/CodeStepViewModel.cs) and [`CodeEntryView`](../NeuroAccessMaui/UI/Pages/Onboarding/Views/CodeEntryView.xaml) | Sending and checking a code on the phone and email steps |
| [`ProviderConfirmSheet`](../NeuroAccessMaui/UI/Pages/Onboarding/Views/ProviderConfirmSheet.cs) | The sheet that names the provider of an invitation before it is applied |
| [`OnboardingStep`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingStep.cs) | The step enumeration |
| [`OnboardingNavigationArgs`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingNavigationArgs.cs) and [`OnboardingScenario`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingScenario.cs) | The navigation arguments and the scenarios |
| [`OnboardingTransferContext`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingTransferContext.cs) | The account details of a pending transfer |
| [`RegisterIdentityModel`](../NeuroAccessMaui/UI/Pages/Onboarding/RegisterIdentityModel.cs) | The properties of the onboarding identity application |
| [`OnboardingLink`](../NeuroAccessMaui/Links/OnboardingLink.cs) | Reading `obinfo:` invitations |
| [`LoadingPage.xaml.cs`](../NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.cs) | Starts onboarding when the profile is not complete |
| [`SettingsViewModel`](../NeuroAccessMaui/UI/Pages/Main/Settings/SettingsViewModel.cs) | Change password, revoke, report as compromised and transfer |
| [`XmppService`](../NeuroAccessMaui/Services/Xmpp/XmppService.cs) | Account creation, identity applications and the transfer `Delivered` message |
| [`TagProfile`](../NeuroAccessMaui/Services/Tag/TagProfile.cs) | The stored profile, including `IsComplete`, `TestOtpTimestamp` and the password checks |
| [`PageAppExtension`](../NeuroAccessMaui/UI/PageAppExtension.cs) | Registration of the page, the step views and their view models |
| [`Constants`](../NeuroAccessMaui/Constants.cs) | `UriSchemes.Onboarding` (`obinfo`), `Domains.IdDomain` and `Domains.OnboardingDomain` |

[Back to the handbook](README.md)
