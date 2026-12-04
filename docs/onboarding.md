# Onboarding

Onboarding is the flow that takes a new user from a fresh install to a working app, called sign-up in the interface: it picks a provider, verifies a phone number and an email address, creates an XMPP account with a username the user picks, applies for a basic legal identity, and sets a local password (the PIN) and biometrics. The same flow, with fewer steps, changes the password and verifies the user again after the identity has been revoked or reported as compromised. This guide explains how the flow is built, what each step does, and how to change it.

- [How the flow is built](#how-the-flow-is-built)
- [Scenarios](#scenarios)
- [Steps](#steps)
- [Skip rules](#skip-rules)
- [Invitations and transfers](#invitations-and-transfers)
- [Temporary OTPs and test numbers](#temporary-otps-and-test-numbers)
- [Adding or changing a step](#adding-or-changing-a-step)
- [Debugging](#debugging)
- [Related files](#related-files)

## How the flow is built

[`OnboardingPage`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml) is one page with a `ViewSwitcher` that holds one view per step. Each `ViewSwitcherStateView` has a `StateKey` equal to the name of an [`OnboardingStep`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingStep.cs) value, and creates its view with `x:FactoryMethod="Create"`, which resolves the view and its view model from dependency injection.

[`OnboardingViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingViewModel.cs) is the coordinator. The page's constructor registers every step view model with it through `RegisterStep`, which also gives each step a reference to the coordinator. Step view models derive from [`BaseOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/BaseOnboardingStepViewModel.cs) and step views from [`BaseOnboardingView`](../NeuroAccessMaui/UI/Pages/Onboarding/BaseOnboardingView.cs).

The coordinator reads [`OnboardingNavigationArgs`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingNavigationArgs.cs), which carry the `Scenario`, an optional `PendingIntentUri` with an invitation link, and an optional `PreparedInvitation` that has already been read. Without arguments it logs a warning and uses `FullSetup`.

```mermaid
flowchart LR
    A[OnboardingNavigationArgs] --> B[OnboardingViewModel]
    B --> C[Base sequence for the scenario]
    C --> D[Active sequence]
    D --> E{Move to a step}
    E -->|skip rule holds| E
    E -->|step shown| F[ViewSwitcher shows the step view]
    F --> G[Step view model: OnActivatedAsync]
    G -->|Next or the step's own command| E
    E -->|past the last step| H[LoadingPage]
```

How the coordinator moves:

1. Each scenario has a fixed base sequence (`OnboardingRules.BaseSequence`). The decisions of the flow are in plain classes without MAUI, so the unit tests in `tests/NeuroAccessMaui.UnitTests/Onboarding` cover them: [`OnboardingRules`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingRules.cs) for the steps, [`SignUpProgress`](../NeuroAccessMaui/UI/Pages/Onboarding/SignUpProgress.cs) for the bar of steps, [`CodeEntryRules`](../NeuroAccessMaui/UI/Pages/Onboarding/CodeEntryRules.cs) for the codes, [`UsernameRules`](../NeuroAccessMaui/UI/Pages/Onboarding/UsernameRules.cs), [`PinEntryRules`](../NeuroAccessMaui/UI/Pages/Onboarding/PinEntryRules.cs), [`AccountSetupRules`](../NeuroAccessMaui/UI/Pages/Onboarding/AccountSetupRules.cs), [`IdentityContinuationRules`](../NeuroAccessMaui/UI/Pages/Onboarding/IdentityContinuationRules.cs) and [`IdentitySetupRunner`](../NeuroAccessMaui/UI/Pages/Onboarding/IdentitySetupRunner.cs) for setting up the basic ID, and [`InvitationReader`](../NeuroAccessMaui/UI/Pages/Onboarding/InvitationReader.cs) and [`InvitationRules`](../NeuroAccessMaui/UI/Pages/Onboarding/InvitationRules.cs) for invitations, and [`AccountMoveRunner`](../NeuroAccessMaui/UI/Pages/Onboarding/AccountMoveRunner.cs) for moving an account from an old phone. `InitializeDescriptors` registers a descriptor per step that says whether the step belongs to the scenario and whether it should be skipped now.
2. `BuildActiveSequence` lists the steps that belong to the scenario, in the order the descriptors were registered. Skipped steps stay in the list. The coordinator rebuilds the list before every move, so it reflects the current profile.
3. `MoveToStepAsync` asks `ResolveStepWithSkipping` for the target. If the target should be skipped, the coordinator walks on in the direction of travel until it finds a step that should not. `Finalize` is never skipped.
4. The coordinator sets `CurrentStep`, which switches the view through `SelectedStateKey`, updates the kit `PageHeader` (the back button, the bar of steps with "Sign up, step 2 of 4" under it, and for the PIN step the title in the compact style), and calls the step's `OnActivatedAsync`. The `ViewSwitcher` calls the step's `OnInitializeAsync` the first time it shows the view.
5. The shared Next command calls the current step's `OnNextAsync`, which can return `false` to stay. Many steps instead move on their own with `GoToStepCommand` when their work is done, such as after a code has been verified.
6. When there is no step after the current one, `CompleteOnboardingAsync` shows `Finalize`, waits 300 ms, and sets [`LoadingPage`](../NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.cs) as the root. Sign-up (`FullSetup`) leaves out the `Finalize` page and goes straight on, since Home says what the basic ID is (`OnboardingRules.ShowsFinishPage`). `LoadingPage` opens the main page when `TagProfile.IsComplete()` is true, that is when the profile has a legal identity and a local password, and opens onboarding again otherwise.

If every step of the scenario except `Finalize` should be skipped when the page opens, the coordinator goes straight to `Finalize` and completes.

The back button is disabled on `DefinePassword`, `Biometrics` and `Finalize`, so a user cannot go back once the password step has started. On other steps, back goes to the previous step that is not skipped.

## Scenarios

| Scenario | Started from | Base sequence | First step |
| --- | --- | --- | --- |
| `FullSetup` | `LoadingPage` when the profile is not complete. An `obinfo:` link. The home page when the identity gate says onboarding is needed. `ContractOrchestratorService` when the stored identity belongs to another account. `XmppService` after this device's identity has been transferred to another device. | `Welcome`, `ValidatePhone`, `ValidateEmail`, `NameEntry`, `CreateAccount`, `DefinePassword`, `Biometrics`, `Finalize` | `DefinePassword` if the profile has an approved or pending identity, `ValidatePhone` if it has an account but no identity, `Welcome` otherwise |
| `ChangePin` | Settings, change password, after the user has authenticated and the app has changed the XMPP account password | `DefinePassword`, `Biometrics`, `Finalize` | `DefinePassword` |
| `ReverifyIdentity` | Settings, after the user revokes the identity or reports it as compromised | `ValidatePhone`, `ValidateEmail`, `CreateAccount`, `Finalize` | `ValidatePhone` |

## Steps

The view models are in [`UI/Pages/Onboarding/ViewModels`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels) and the views in [`UI/Pages/Onboarding/Views`](../NeuroAccessMaui/UI/Pages/Onboarding/Views). The views use the kit and share their styles through `SignUpStyles`. The enum also has a `ContactSupport` value with a descriptor, but no scenario includes it and it has no view.

### Welcome

[`WelcomeOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/WelcomeOnboardingStepViewModel.cs) shows "Welcome to" over the app's name, the logo with "Access" beside it, and asks "How do you want to start?" with three rows. It doesn't describe the app, and it names no provider: until an invite code, a scanned code or the phone step chooses one, nothing of any provider is shown. Help and the language stay in the header.

- **I'm new.** `SelectForMe` clears any provider domain, API key and secret, and goes to `ValidatePhone`. The phone verification service then assigns a provider.
- **I have an invite code.** Shows, in place of the rows, a field where the user types or pastes an invitation code, and a button that scans one. A typed code is checked for the `obinfo:` format as the user types, and processed half a second after the last change.
- **From my old phone.** Shows, in place of the rows, how to move the account from the old phone, and the button that scans the code the old phone shows.

Back, the button under the field or the steps, or the system back key, returns to the rows and empties the field. Coming back to this step from a later one also starts from the rows.

Whatever brings an invitation, it is read first, and a sheet names the provider, and for a move from an old phone the account, with Continue and Cancel. Nothing is applied before the user continues; Cancel forgets the invitation and shows the welcome page again. A link opened from another app shows the same sheet and never moves on by itself. See [Invitations and transfers](#invitations-and-transfers).

When the user comes back to this step after an unfinished sign-up made an account, [`InvitationRules`](../NeuroAccessMaui/UI/Pages/Onboarding/InvitationRules.cs) decides what a code does, and decides again on the profile as it is once the user agrees on a sheet, so an ID approved while the sheet was open is never replaced or set aside.

- I'm new keeps the provider, since the account is there, and goes on to `ValidatePhone`.
- A code that only chooses a provider shows [`StartOverSheet`](../NeuroAccessMaui/UI/Pages/Onboarding/Views/StartOverSheet.cs), which says that the unfinished sign-up is discarded, with its account, and offers "Start over with this provider". On yes, a waiting application is removed from the profile, the account and the earlier provider's service addresses are cleared, the new provider is selected, and sign-up goes on to `ValidatePhone`.
- A code from an old phone is still used: `ProviderConfirmSheet` says, with `SignUpTransferReplaceBody`, that its account replaces the account on this phone, and names that account. The move is described under [Moving an account](#moving-an-account). Once it is done, an application the unfinished sign-up sent is removed from the profile, if the profile's identity is still that application and not approved, and the phone number that sign-up confirmed is forgotten (`InvitationRules.ForgetsPhoneAfterMove`), so the phone step starts empty instead of locking that number for the moved account. A move onto a phone where a sign-up had only confirmed a number, without making an account yet, forgets that number too.
- Once the profile holds an approved ID, no code is used here, and `SignUpInviteNotNow` says so.

The question mark button at the start of the page header, shown only on this step, opens [`OnboardingHelpPopup`](../NeuroAccessMaui/UI/Popups/OnboardingHelp/OnboardingHelpViewModel.cs), which explains how to move an existing account from another device and offers to email support. The language button at the end of the header changes the app's language.

### ValidatePhone and ValidateEmail

[`ValidatePhoneOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/ValidatePhoneOnboardingStepViewModel.cs) and [`ValidateEmailOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/ValidateEmailOnboardingStepViewModel.cs) derive from [`CodeStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/CodeStepViewModel.cs). Each first asks for the number or address, then shows the code entry, [`CodeEntryView`](../NeuroAccessMaui/UI/Pages/Onboarding/Views/CodeEntryView.xaml), on the same step. `VerifyCodePage` is no longer used by onboarding.

1. When the profile has no phone number, the phone step asks `https://id.tagroot.io/ID/CountryCode.ws` for the user's country and preselects its dialing code. Otherwise it shows the stored number. Once an invite code or a code from an old phone has chosen a provider, the step says "Signing up with" and the provider.
2. The number must be digits only, at least four of them. For Swedish numbers (+46), a leading zero is dropped. The address must match `^[^@\s]+@[^@\s]+\.[^@\s]+$`.
3. Send code posts the number (`Nr`) or the address (`EMail`), the app name and the language to `/ID/SendVerificationMessage.ws`. For a number, the response says whether the code is temporary (see [Temporary OTPs and test numbers](#temporary-otps-and-test-numbers)).
4. The code entry says where the code went, in bold, with a phone number's dialing code apart. Screen readers get the six boxes as one button that says the code typed so far and opens the keyboard, both in the app's language. The code is checked with `/ID/VerifyNumber.ws` as soon as its sixth digit is typed, and with Verify. The phone request marks the attempt as a test when the profile's purpose is educational or experimental.
5. On success the phone step stores the number and its country in the profile, and if no provider has been chosen yet, the provider domain, API key and secret from the response. The email step stores the address; if an account transfer is waiting it connects to it and goes to `DefinePassword`, otherwise it goes to `NameEntry`.

What the service does, and what the app does about it (`CodeEntryRules`):

- The service removes a code before it compares it, so every code can be checked once, right or wrong, and a wrong code counts as a failed login. The app never sends a code again: a wrong code shows a message and a short wait (20 seconds, shown as a countdown) before a new code can be asked for.
- A code waits an hour. Checking when none is waiting is answered with 400, which the app shows as a code that has run out; a new one can be asked for at once.
- Sending again while a code waits makes a new code and counts as a failed login, unless the request says `Resend`, which sends the waiting code again. The app says `Resend` whenever the user hasn't tried the code.
- After too many failed logins from a network the service refuses to send (429) with a text that says until when, in the server's local time, or that the network is blocked. The app never shows that text: the step says the codes are paused, with "later today", "tomorrow" or the date (the exact time when the app knows the server's time zone), and holds back Send code until the pause is over or the phone changes network; for a block it hides Send code and offers Email support and Copy details for support. Attempts during a pause or a block are not counted. See `ServerRefusalText` and `ServerRefusal`.
- A new code to the same number or address waits 300 seconds (10 in debug builds) for a phone and 30 for an email. "Change it" goes back to the number or address: a different one can have a code at once, and while the wait runs for the old one, a button goes back to its code entry.

The number is read-only in `ReverifyIdentity`, and in `FullSetup` when the profile already has an account, so that the user verifies the number already on file. With no number on file, as after an account was moved from an old phone, the user types one (`OnboardingRules.KeepsStoredPhoneNumber`).

### NameEntry

[`NameEntryOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/NameEntryOnboardingStepViewModel.cs) creates the XMPP account with a username the user picks. `UsernameRules` refuses spaces, control characters and the signs `" & ' / : < > @ | * ? \`, and suggests a username without them. The step generates a random password, calls `XmppService.TryConnectAndCreateAccount` with the provider's API key and secret, stores the account in the profile when it connects, and goes to `CreateAccount`. If the name is taken, the step offers one of the free alternatives the server returns. After each attempt the button waits three seconds. When the provider pauses or blocks the network after too many failed attempts, the step shows the same kind of banner as the code steps (`XmppService.LatestSignUpRefusal`), and Continue waits until the pause is over or the phone changes network. Moving an account from an old phone says the same in a message.

If the profile already has an account when the step first appears, it goes straight to `CreateAccount`.

### CreateAccount

Despite its name, [`CreateAccountOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/CreateAccountOnboardingStepViewModel.cs) applies for a legal identity on the account the previous step created:

1. In `ReverifyIdentity`, it first clears an approved identity from the profile.
2. It waits up to 10 seconds for the XMPP connection, and runs service discovery if the profile needs it.
3. It builds a [`RegisterIdentityModel`](../NeuroAccessMaui/UI/Pages/Onboarding/RegisterIdentityModel.cs) with the verified phone number, email address and country. [`IdentitySetupRunner`](../NeuroAccessMaui/UI/Pages/Onboarding/IdentitySetupRunner.cs) applies with `XmppService.ApplyLegalIdentity`, with no attachments, remembers the application's identifier, and marks it ready with `XmppService.ReadyLegalIdentityForApproval`. It retries every 5 seconds for up to 30 seconds. Every round first stops if the profile already holds an identity, as when the provider's approval arrived another way, or if the step no longer shows. An application is kept in the profile only while the profile holds none, so an approved identity is never moved back to waiting.
4. When the application is sent, the step stores the identity in the profile and adds a notification filter so the user is not notified about this identity.
5. It then follows the identity's state. `Approved` moves to `DefinePassword`. `Created` shows that the provider is checking the application, and waits. `Rejected`, `Obsoleted` and `Compromised` show what happened, clear the identity and go back to `ValidatePhone`. When the time runs out, the step shows the problem and removes nothing from the profile.

New keys are made for the first new application of each visit to the step and after the provider turned an application down. A retry within the visit uses the same keys. An application sent and not yet in the profile is remembered across visits for the same account, and forgotten when a move from an old phone replaced the account.

When the answer to marking the application ready is lost, the provider may have got the request, and may even have approved the application. The next attempt therefore reads the remembered application first, and [`IdentityContinuationRules`](../NeuroAccessMaui/UI/Pages/Onboarding/IdentityContinuationRules.cs) decides what to do with it. It is used again only when it is the remembered application, it carries the phone number, email address and country just confirmed, and the check ID applications use for adopting an application, [`KycAdoptionRules.Decide`](../NeuroAccessMaui/UI/Pages/Kyc/KycAdoptionRules.cs), would take it in: the phone's keys can sign for it, and no ID application follows it and it links to no preview. Then an approved application is taken in as it is, without marking it ready again, in any scenario, since new keys would make an approved ID unusable; and a waiting application is marked ready again, except in `ReverifyIdentity`. Anything else is not used: the step says so with `SignUpSetupRestarted` and applies again with new keys. An application of another phone is never used. The note clears once an application is sent, and on a problem.

`AccountSetupRules` decides what the step shows: the app at work, with the operator's logo when its branding is already on the phone; the provider checking the application; offline, which goes on by itself once the phone is back online; taking longer than usual after 30 seconds; or a problem. The last three offer Try again. A problem shows a card with details for support, the step and the error text, never keys, codes or the PIN, and a button that copies them; the details follow a language change. An attempt that starts by itself, after a reconnection or an identity change, starts the time limit, the slow state and the details again. Screen readers hear each state as it shows.

The provider decides whether and when to approve this identity. The full identity application with personal details is a separate flow, described in [kyc.md](kyc.md).

### DefinePassword

[`DefinePasswordOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/DefinePasswordOnboardingStepViewModel.cs) sets the local password, called a PIN in the interface. Its title is in the page header, and Save PIN sits in a bar at the bottom of the screen. It starts with a numeric keyboard, and the user can switch to letters and digits; for a PIN with letters, a chip says how strong it is, using `TagProfile.CalculatePasswordScore`. Of the results of `TagProfile.ValidatePasswordStrength`, too few character classes is a warning, while too short, repeated or sequenced characters, and a password that contains the user's name, address, personal number, phone number or email address block Save PIN. The user types the password twice; a difference is shown once the repeat is as long as the PIN, or the user leaves the field (`PinEntryRules`). Save PIN stores the password as `TagProfile.LocalPassword`, shows the `TestOtpUsed` warning if a temporary OTP was used, and moves on.

### Biometrics

[`BiometricsOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/BiometricsOnboardingStepViewModel.cs) offers to unlock the app with the fingerprint or face, worded by the kind of check the phone has. Turn on sets `TagProfile.AuthenticationMethod` to `Fingerprint`, and keeps it only once the user has passed the check. Not now leaves the method as it is. Both mark the step as completed and go on.

### Finalize

[`FinalizeOnboardingStepViewModel`](../NeuroAccessMaui/UI/Pages/Onboarding/ViewModels/FinalizeOnboardingStepViewModel.cs) says that everything is set, in `ChangePin` and `ReverifyIdentity`. Continue completes onboarding and returns to `LoadingPage`. Sign-up goes straight on instead.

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

### Moving an account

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

## Temporary OTPs and test numbers

The verification service on `id.tagroot.io` decides whether a phone number gets a temporary code. It says so in the `IsTemporary` field of the send response and the `Temporary` field of the verify response. The app has no list of test numbers, so ask the team that runs the service which numbers are set up for testing.

After a temporary code:

- The app stores the time in `TagProfile.TestOtpTimestamp`.
- `ValidateEmail` is skipped.
- `DefinePassword` shows the `TestOtpUsed` warning when the PIN is saved, which tells the user that the app will stop working in about a week. The app itself does not enforce this.
- If the profile already has a phone number that was not verified with a temporary code, the phone step refuses a number that would get one, with `SwitchingToTestPhoneNumberNotAllowed`.

## Adding or changing a step

1. Add a value to [`OnboardingStep`](../NeuroAccessMaui/UI/Pages/Onboarding/OnboardingStep.cs). The numbers are spaced by ten to leave room, but the order of steps comes from the descriptors, not from the numbers.
2. Add the step to `OnboardingRules.BaseSequence` for each scenario that should include it.
3. Call `AddDescriptor` for it in `InitializeDescriptors`, at the position where it belongs. Keep this order and the base sequences in the same order, since the coordinator uses both to tell forward from backward.
4. Add a case to `OnboardingRules.TryGetSkipReason` if the step can be skipped, to `OnboardingRules.InitialStep` if a scenario should start there, to `OnboardingRules.IsBackRestricted` if the user must not go back from it, and to `SignUpProgress.PartOf` if it belongs in the bar of steps. Add unit tests for the rules you change.
5. Write the view model. Derive from `BaseOnboardingStepViewModel`, pass the step to the base constructor, and override `Title`, `OnActivatedAsync`, `OnNextAsync` or `OnBackAsync` as needed.
6. Write the view. Derive from `BaseOnboardingView`, add a static `Create` method, and take the view model in the constructor.
7. Add a `ViewSwitcherStateView` to `OnboardingPage.xaml` whose `StateKey` is exactly the enum name, with the view created by `x:FactoryMethod="Create"`.
8. Register the view and view model in [`PageAppExtension`](../NeuroAccessMaui/UI/PageAppExtension.cs). Without this, `Create` fails when the page is built.
9. Add the texts to `AppResources.resx` and the other languages, as described in [contributing.md](contributing.md).

The examples below add a step where the user accepts terms of use. `OnboardingStep.Terms` and the `OnboardingTermsPageTitle` text do not exist yet; they are the values that steps 1 and 9 add. A view model for a step that must be confirmed before Next works:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// Onboarding step where the user accepts the terms of use.
	/// </summary>
	public partial class TermsOnboardingStepViewModel : BaseOnboardingStepViewModel
	{
		/// <summary>
		/// Whether the user has accepted the terms.
		/// </summary>
		[ObservableProperty]
		private bool hasAccepted;

		/// <summary>
		/// Creates the view model for the terms step.
		/// </summary>
		public TermsOnboardingStepViewModel()
			: base(OnboardingStep.Terms)
		{
		}

		/// <inheritdoc/>
		public override string Title => ServiceRef.Localizer[nameof(AppResources.OnboardingTermsPageTitle)];

		/// <inheritdoc/>
		internal override Task<bool> OnNextAsync()
		{
			return Task.FromResult(this.HasAccepted);
		}
	}
}
```

The matching view:

```csharp
using NeuroAccessMaui.UI.Pages.Onboarding.ViewModels;

namespace NeuroAccessMaui.UI.Pages.Onboarding.Views
{
	/// <summary>
	/// View for the terms step.
	/// </summary>
	public partial class TermsStepView : BaseOnboardingView
	{
		/// <summary>
		/// Creates the view and its view model through dependency injection.
		/// </summary>
		/// <returns>The new view.</returns>
		public static TermsStepView Create()
		{
			return Create<TermsStepView>();
		}

		/// <summary>
		/// Creates the view.
		/// </summary>
		/// <param name="ViewModel">The view model of the step.</param>
		public TermsStepView(TermsOnboardingStepViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentViewModel = ViewModel;
		}
	}
}
```

And the registration in `PageAppExtension`:

```csharp
Builder.Services.AddTransient<TermsStepView, TermsOnboardingStepViewModel>();
```

## Debugging

The coordinator and the steps log what they decide. Filter the log for these messages:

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

Tips:

- If the app returns to onboarding after the last step, the profile is not complete. Check that it has both a legal identity and a local password.
- To test a fresh install, clear the app's data or reinstall it.
- In debug builds, the phone code can be sent again after 10 seconds instead of five minutes.
- `OnboardingRules.InitialStep` chooses where `FullSetup` starts from the profile, so a profile left halfway through a previous attempt starts at `ValidatePhone` or `DefinePassword` rather than `Welcome`.

## Related files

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

## Related docs

- [Getting started](getting-started.md)
- [Architecture](architecture.md)
- [Services](services.md)
- [Navigation](navigation.md)
- [Animations](animations.md)
- [Notifications](notifications.md)
- [KYC](kyc.md)
- [Branding](branding.md)
- [Contributing](contributing.md)
- [AGENTS.md](../AGENTS.md), the code style and app patterns
