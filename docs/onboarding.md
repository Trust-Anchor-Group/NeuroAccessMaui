# How sign-up works

For instructions in the app, see [Get started](guides/registration.md) or [Move your account](guides/account-transfer.md).

The same steps handle a new account, a PIN change and identity reverification. The saved profile determines where each flow starts. A step can disappear as soon as the preceding step supplies the information it needs.

## Scenarios

| Scenario | Trigger | Normal path |
| --- | --- | --- |
| `FullSetup` | Fresh or incomplete profile, invitation or transfer | Welcome → phone → email → username → basic identity → PIN → optional biometrics → Home |
| `ChangePin` | Authenticated password change in Settings | PIN → optional biometrics → finish |
| `ReverifyIdentity` | Revoked or compromised identity | Phone → email → basic identity → finish |

## Resuming setup

| Observation | First place to look |
| --- | --- |
| Phone verification opens immediately | An account exists but setup still needs an identity. |
| The PIN screen opens first | The profile already has an approved or pending identity. |
| Email verification never opens | Check whether the phone service issued a [temporary code](#temporary-otps-and-test-numbers). |
| The phone field is read-only | Reverification and an existing account can require the stored number. |
| Sign-up opens again after finishing | Check for both a legal identity and a local password in [TagProfile](services.md#tagprofile). |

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

## Test a change

Start with the [onboarding tests](../tests/NeuroAccessMaui.UnitTests/Onboarding). Preview the phone and error states in the [Android UI catalog](getting-started.md#preview-a-screen). On a test account, close the app after verification, then reopen it and check which step appears.

Welcome always uses the built-in logo. The [provider image](branding.md) on the account creation step depends on a URL already in memory.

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

An invitation can choose a provider or move an existing account. See [Invitation formats and transfer handling](reference/invitations.md) for parsing, rollback and delivery.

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

---

[All documentation](README.md)
