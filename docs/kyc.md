# How identity applications work

A provider publishes a form, the app saves a copy with the user's draft, and the provider reviews the submitted identity. In the code this process is called KYC, short for Know Your Customer.

- [Apply for an ID and check its status](guides/identity-verification.md)
- [Publish a form on a Neuron](configuration/identity-templates.md)
- [Look up fields and policies in the XML reference](reference/identity-schema.md)

## Application flow

```mermaid
flowchart TD
    List["Applications fetches PubSub items"] -->|No usable first page| Local["Bundled PersonalId.xml"]
    List -->|Choose a form| Draft["Local draft with XML snapshot"]
    Local --> Draft
    Draft --> Form["Optional document scan and form entry"]
    Form --> Summary["Optional chip read, then summary"]
    Summary -->|Direct| Review["Provider review"]
    Summary -->|Preview| Preview["Review preview and promote retained data"]
    Preview --> Review
    Review -->|Corrections| Form
    Review -->|Approval| ID["Identity"]
```

## Finding templates

`KycService.LoadKycApplicationsPageAsync` reads the items of the PubSub node `NeuroAccessKyc` on the broker's PubSub service. The service address is `TagProfile.PubSubJid`, which the app sets during XMPP service discovery to the component that supports PubSub. If that request returns nothing, the app tries once more without an address. The Applications page asks for 10 templates at a time and offers "load more" while the broker has more items.

For each item the app:

1. Takes the item payload. A payload wrapped in a PubSub `<item>` element is unwrapped.
2. Validates the XML against [`NeuroAccessKycProcess.xsd`](../NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessKycProcess.xsd). The schema is registered under two keys in `App.xaml.cs`, `https://paiwise.tagroot.io/Schema/NeuroAccessKycProcess.xsd` and the legacy `urn:neuroaccess:kyc:1.0`, and both point to the same file. An item that fails validation is skipped, and the log gets `XmlValidationFailed` with the line, position and message, followed by `KycXmlValidationBothFailed`.
3. Parses the template with `KycProcessParser`. An item that throws while parsing is skipped and the exception is logged.
4. Picks a display name: the first text of the template's `<Name>`, then the PubSub item ID, then "KYC Application".

If the first request fails, returns no items, or returns no valid template, the app shows the bundled [`PersonalId.xml`](../NeuroAccessMaui/Resources/Raw/Schemas/PersonalId.xml) instead. Later pages never fall back. Because a broker whose templates are all invalid still sees a template in the app, check the log before you conclude that yours loaded.

When the user starts an application, `LoadKycReferenceAsync` creates the draft, a [`KycReference`](../NeuroAccessMaui/Services/Kyc/KycReference.cs) stored in the `KycReferences` collection of the local database. It copies the template XML into the draft and records the PubSub item ID as `KycTemplateId`. The app keeps one draft only: loading the draft deletes any others, and starting a new application deletes the old draft after it has obsoleted a pending identity application or adopted an approved one.

## The form at run time

This section is for developers.

### Loading and resuming

`KycProcessPage` gets the draft in [`KycProcessNavigationArgs`](../NeuroAccessMaui/UI/Pages/Kyc/KycProcessNavigationArgs.cs). `KycReference.GetProcess` parses the stored template XML with the current UI language, restores the saved field values and applies the evidence state: it sets `evidence.travelDocument.nfc.completed` and locks the fields filled from the scanned document and from the chip. [`KycDocumentRules`](../NeuroAccessMaui/Services/Kyc/Models/KycDocumentRules.cs) makes both decisions. See [Locked details](reference/document-scanning.md#locked-details).

Unless the application is pending or rejected, or a chip read's reserved preview identity is held, empty editable fields with a mapping are filled from the properties of the user's current legal identity (`KycDocumentRules.MayPrefillFromProfile`). Photo fields, and fields that map to an optional `Keep` entry that is left out by default, are not filled.

The view model then picks where to resume:

- A rejected application opens the summary with the review issues.
- A draft last left on the summary opens the summary, or the first invalid page if any page is invalid, or its last page when the chip read still comes before the summary.
- A draft with a chip readout, or one where the user went on without the chip, opens the first invalid page, or the summary, or its last page when the chip has to be read again.
- Otherwise the draft opens the page the user last visited.

`ForceFormResume` in the navigation arguments opens the form instead of the summary. `AbandonTravelDocumentAttempt` discards the scanned MRZ, the chip readout and the reserved preview identity. The travel document page sets `ForceFormResume` when the user leaves it without a completed chip read, and sets `AbandonTravelDocumentAttempt` too when it keeps no scan (see [Going on without the chip](reference/document-scanning.md#going-on-without-the-chip)).

### Flow states

[KycDomain](../NeuroAccessMaui/Services/Kyc/Domain/KycDomain.cs) defines the form and summary states. [KycTransitions](../NeuroAccessMaui/Services/Kyc/Domain/KycTransitions.cs) decides which screen to show next.

1. Next validates the page, saves the answers and moves to the next visible page.
2. After the last page, the app builds the property list and shows the optional ID contents step or the summary.
3. Selecting a summary value returns to its source page. Leaving before the summary asks for confirmation.

### Autosave

Field changes are saved half a second after the last edit, and the page list is refreshed a quarter of a second after a change. `ScheduleSnapshotAsync` queues a snapshot on a background channel that keeps only the latest snapshot per draft, and `FlushSnapshotAsync` writes at once. The view model flushes on Next, when it moves to the summary, when the user changes a choice in the ID contents step, and on exit.

A form snapshot writes only the field values, the progress, the last page, the mode and a version number. Identity and review state in the draft are left alone, so an autosave never overwrites a submission. A snapshot with an older version than the stored draft is skipped and logged as `KycSnapshotStaleSkipped`, and a written snapshot is logged as `KycSnapshotPersisted`.

## Travel document steps

The camera can fill fields from the printed document. A later NFC read can reserve a preview identity before submission. The [document scanning reference](reference/document-scanning.md) explains when details lock, what survives a retry and when a user can skip the chip.

## Submitting the application

### Sending

`ExecuteApplyAsync` in [`KycProcessViewModel`](../NeuroAccessMaui/UI/Pages/Kyc/KycProcessViewModel.cs) sends the application:

1. Checks that the chip read can be sent. The chip was read before the summary, so this normally passes. When the reserved preview identity can't be fetched or no longer holds what the form holds, or a draft reached the summary with its chip unread (`KycDocumentRules.MustReadChipBeforeSending`), the chip read is opened instead.
2. Checks the evidence policy with [`KycEvidenceValidationService`](../NeuroAccessMaui/Services/Kyc/KycEvidenceValidationService.cs). Only `Nfc enabled="true" required="true"` without a readout blocks sending.
3. Asks the user to confirm and to authenticate.
4. Adds the chip readout attachment and applies the content policy for the first application.
5. Sends the application:
   - In Direct mode, with `XmppService.AddLegalIdentity`.
   - In Preview mode without a reservation, with `XmppService.AddPreviewLegalIdentity`, which applies for a preview, uploads the attachments and marks it ready for approval.
   - In Preview mode with a reserved preview, with `XmppService.CompletePreviewLegalIdentity`, which uploads the attachments to the reserved identity and marks it ready for approval. The properties of the reserved identity are the ones sent when it was reserved.
6. Records the submission in the draft, applies an automatic result that came before it was recorded (see [Review and status](#how-the-app-handles-a-review)), caches the attachments, and opens the status page, where the user follows the application.

### Building properties and attachments

`KycService.PreparePropertiesAndAttachmentsAsync` walks the visible pages and their visible fields, including fields in sections. For each field with a value it applies the mappings and transforms, and image fields become attachments. The result is sorted in template order.

### App-added properties

The app always adds `DEVICE_ID`. It adds `JID`, `PHONE` and `EMAIL` from the profile when no field maps them, and `COUNTRY` from the onboarding country when no field maps it. The content policy always lets these through.

### Preview promotion

```mermaid
stateDiagram-v2
    [*] --> None
    None --> ReservedPreview: chip step reserves a preview
    None --> PreviewPendingReview: user sends the application
    ReservedPreview --> PreviewPendingReview: user sends the application
    PreviewPendingReview --> FinalizationInProgress: broker approves the preview
    FinalizationInProgress --> FinalPendingApproval: app applies for the final identity
    FinalPendingApproval --> Completed: broker approves the final identity
```

[KycReference](../NeuroAccessMaui/Services/Kyc/KycReference.cs) records the current `KycIdentityApplicationStage`. [KycPreviewPromotionService](../NeuroAccessMaui/Services/Kyc/KycPreviewPromotionService.cs) reacts to approval and retries unfinished promotions on reconnect.

The service calls `AddLegalIdentity` with the existing keys. The final payload contains the selected `Keep` properties, app-added properties, `KeepAttachment` files, the preview's `AGEABOVE` value and a `PREVIEW` link to its ID.

## How the app handles a review

### Review messages

The broker sends the result of its automatic check as an XMPP client message from the legal component, `ContractsClient.ComponentAddress`. A review service the user asked answers from the address that holds the service's legal ID. `XmppService` drops a message that names no application, turns the rest into an application review, and passes it to `KycService.ReceiveApplicationReviewAsync` with the sender. [`KycReviewFacts`](../NeuroAccessMaui/Services/Kyc/KycReviewFacts.cs) decides what the message is taken for:

| Message | Taken for |
| --- | --- |
| From the legal component, about a recorded application, with no review stored, no review service answered or cancelled, and a code other than `UnableReview` | The automatic result. It is stored in the draft with `ApplyApplicationReviewAsync`, and the open KYC page is updated when it shows that application. |
| The same, about an application the app has not recorded as sent yet | Held, see below |
| From the address recorded for the review service that works on the application, once an automatic result is stored | The service's answer. The request is marked failed, and the automatic result stays. A service never turns the application down. |
| Anything else, including any later message and any message from another address | Ignored and logged |

The automatic result can arrive before the app has recorded the application as sent. [`KycHeldReviews`](../NeuroAccessMaui/Services/Kyc/KycHeldReviews.cs) then holds it until the submission is recorded, and one lock covers both the check-and-hold and the record-then-take, so the result is applied whatever the order. At most 8 results are held, each for at most 10 minutes, and only in memory.

The review decides what the user sees:

- A review that lists details or photos as wrong asks for changes. The summary lists the issues, and the user can correct the fields and send again.
- A review that leaves details or photos unconfirmed, and lists nothing as wrong, waits for confirmation. `JID` and `DEVICE_ID` (`IdCardStateMapper.TechnicalClaims`) are never counted as open. Only then does the status page offer optional ways to confirm the user: people who know the user, when the provider has peer review on and asks for reviewers, and the review services the provider lists.
- A review that leaves nothing open keeps the application in checking.

`IdApplicationRowMapper` applies the same rules to the application's row under the ID card on Home, so the row and the status page agree.

### Asking people and services

[KycReviewRequestStore](../NeuroAccessMaui/Services/Kyc/KycReviewRequestStore.cs) keeps the latest 20 requests for the pending application. The store clears when the application ends or disappears from the profile.

| Request state | Meaning |
| --- | --- |
| Waiting | The invitation has been sent. |
| Accepted | The reviewer agreed to help. |
| Confirmed | The server recorded the review. This counts toward the total. |
| Declined or failed | A person declined or a service failed. |

The app records the address associated with the service's legal ID before sending a request. It accepts a link only from that address for the active review. [KycServiceUrlRules](../NeuroAccessMaui/Services/Kyc/KycServiceUrlRules.cs) checks the scheme, host, credentials, characters and length.

The first link can open automatically for two minutes after **Continue**, while the status page is visible. After that, use **Open again**.

### Questions in the app

For HTTPS links, [ServiceFormClient](../NeuroAccessMaui/Services/Forms/ServiceFormClient.cs) requests an XMPP data form. [ServiceFormRules](../NeuroAccessMaui/Services/Forms/ServiceFormRules.cs) checks the response and [KycServiceForm](../NeuroAccessMaui/Services/Kyc/KycServiceForm.cs) handles display and submission. A plain HTTP link goes directly to the browser.

| Step | Client behavior |
| --- | --- |
| Fetch | GET with `Accept: application/xmpp+xml`, the app language and `User-Agent: NeuroAccess`. The 15-second budget includes checking the response. |
| Validate | Expect a 2xx UTF-8 response with media type `application/xmpp+xml` and root `<x xmlns='jabber:x:data' type='form'>`. Field names must be unique. Unsupported content falls back to the browser. |
| Open | Recheck the application, request, address, visible page and automatic-open deadline. The form names the service and host. |
| Submit | Recheck the active request. POST the entire `type='submit'` form to the same URL with `Content-Type: application/xmpp+xml; charset=utf-8` and a 30-second timeout. [ServiceFormSubmitBody](../NeuroAccessMaui/Services/Forms/ServiceFormSubmitBody.cs) preserves hidden values and filters invalid XML characters from typed answers. |

Neither request follows redirects or uses cookies. The client asks intermediaries to avoid caching. Configure both responses with `Cache-Control: no-store`.

<details>
<summary>Form limits and browser fallback</summary>

See [ServiceFormLimits](../NeuroAccessMaui/Services/Forms/ServiceFormLimits.cs) for the enforced values and [form tests](../tests/NeuroAccessMaui.UnitTests/Forms) for boundary cases.

- **XML.** Up to 256 KiB, depth 16, 4,000 elements, 16,384 text characters per element and 4,096 per attribute. No document type or invalid XML 1.0 characters.
- **Fields.** Up to 200 fields, 50 values and 500 options per field, 2,000 options overall. Records, post-back fields and multiple validation or list-range elements on one field require the browser.
- **Images.** Up to eight inline PNG, JPEG, GIF or WebP images. Each data URL can contain up to 60,000 characters. Remote media requires the browser.
- **Patterns.** Up to 20 patterns of 1,024 characters each. Checks include the first three field values truncated to 1,024 characters. Each check gets up to 25 ms within a shared two-second budget. Invalid or slow patterns trigger browser fallback.

</details>

| The service answers | The form page |
| --- | --- |
| 2xx with another form the app can show | Shows it, up to 5 forms in all |
| 2xx with any other form to fill in: one the app doesn't show, one it can't read, or a sixth form | Stays with "{service} has more questions" and Continue in the browser. The service took the answers, so Try again isn't offered. |
| Any other 2xx, including 204 | Closes with "Sent to {service}". The status page still says it checks with the service, whose own answer decides if it confirmed the user. The answers never change the request. |
| 4xx with a form that marks errors (`xdd:error`) on answers the page shows | Stays, with the texts on those answers |
| Any other status, including 3xx, and a 4xx whose errors name only hidden fields or fields the page doesn't show | Stays with the answers, "{service} couldn't take your answers", Try again and Continue in the browser |
| No answer in time, or no connection | Stays with the answers, "Couldn't reach {service}", Try again and Continue in the browser |

**Continue in the browser** checks that the service still handles this application and the link is current. The app drops the form and answers on close. Diagnostics include status codes, sizes and validation outcomes.

**Before deploying a review service**, verify that the initial GET leaves a one-time link usable by the browser. Test content negotiation, cache headers, field errors and the final POST response against the table above. A redirect after POST counts as a refusal.

### The status page and the Applications page

[The resolver](../NeuroAccessMaui/Services/Kyc/KycApplicationStatus.cs) combines the draft, legal identity and identity application. [KycStatusRules](../NeuroAccessMaui/UI/Pages/Kyc/KycStatusRules.cs) turns that state into a display choice. A draft opens the form, an approved application opens the identity, and pending or rejected applications open the [status page](../NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusViewModel.cs).

[Progress](../NeuroAccessMaui/Services/Kyc/KycApplicationProgress.cs) runs from sent through automatic check and review to ready. During manual review the screen separates outstanding details from confirmed ones. Each detail uses the form label, then [the app's label](../NeuroAccessMaui/Services/Kyc/KycDetailNames.cs), then its mapping key. When a review service takes over, the page shows that service.

The server represents withdrawal as rejection. After the server confirms the change, the app remembers the last 50 withdrawn IDs so [ApplicationListRules](../NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationListRules.cs) can distinguish the outcomes.

## Extending the flow

### Adding a transform

Implement [`IKycTransform`](../NeuroAccessMaui/Services/Kyc/Transforms/IKycTransform.cs) and register it in `KycTransformRegistry.EnsureInit`, next to the built-in transforms. Templates can then use its name.

```csharp
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Kyc.ViewModels;

namespace NeuroAccessMaui.Services.Kyc.Transforms
{
	/// <summary>
	/// Removes all spaces from a value, such as an IBAN.
	/// </summary>
	internal sealed class RemoveSpacesTransform : IKycTransform
	{
		/// <inheritdoc/>
		public string Name => "removeSpaces";

		/// <inheritdoc/>
		public Task<string> ApplyAsync(ObservableKycField Field, KycProcess Process, string CurrentValue, CancellationToken CancellationToken)
		{
			string Result = CurrentValue.Replace(" ", string.Empty, StringComparison.Ordinal);
			return Task.FromResult(Result);
		}
	}
}
```

### Adding a page action

1. Implement [`IKycPageAction`](../NeuroAccessMaui/Services/Kyc/Actions/IKycPageAction.cs). `Name` is the value of `<Action>` in the page metadata. `GetStateAsync` returns a [`KycPageActionState`](../NeuroAccessMaui/Services/Kyc/Actions/KycPageActionState.cs) with the card's visibility, texts and enabled state, and `ExecuteAsync` runs when the user taps the card. [`TravelDocumentNfcAction`](../NeuroAccessMaui/Services/Kyc/Actions/TravelDocumentNfcAction.cs) is the model to follow.
2. Register it in `PageAppExtension` with `Builder.Services.AddSingleton<IKycPageAction, MyAction>();`. [`KycActionRegistry`](../NeuroAccessMaui/Services/Kyc/Actions/KycActionRegistry.cs) collects every registered action and throws at startup if two share a name.
3. Add the localized texts to `AppResources.resx`.

### Adding a field type or rule

| Change | Update together |
| --- | --- |
| Field | `FieldType` in `ObservableKycField.cs`, the observable field class, `KycProcessParser.ParseField`, the XAML template and selector, `RequiredRule` and the schema's `FieldTypeName` |
| Rule | An `IKycRule` or `IAsyncKycRule` implementation in `KycRules.cs`, the parser's `ValidationRules` switch and the schema's `ValidationRulesType` |

Older clients reject unknown schema elements. Describe compatibility in the [pull request changelog](contributing.md#open-a-pull-request) before brokers roll out new templates.

## Known limitations

- `file` fields cannot be filled in, because their template has no working buttons.
- `email` and `phone` fields are not checked for format. Add a `RegexRule` to the template when a field needs a format check.
- Built-in validation messages, and the quick "is required" message shown while typing, are in English only.
- A required `country` field that the user never touches may pass page validation, because `RequiredRule` checks for `ObservableCountryField` while the parser creates `ObservablePickerField` for country fields.
- The schema's uniqueness and reference checks for IDs do not take effect, so duplicate IDs and dangling `FieldRef` values pass validation.
- If a schema file is missing or cannot be loaded, the app treats every template as valid.
- `TravelDocument required`, page `RequiredEvidence`, field `specialType`, `MinDpi`, `MaxFileSizeMB` and `AllowedFileTypes` are parsed or allowed but have no effect.
- `personalNumberNormalize` takes the country from the first field whose ID contains "country", which can be the organization's country.
- With a reserved preview, the preview identity carries the properties the form had when the chip step started, and the content policy is not applied to them. Values the user enters after that reach the broker only in the final identity.
- The chip is read after the last page of the form, not right after the scan. Reading it reserves the preview identity with the form's values at that moment, the readout is tied to that reservation through the key seed, and the final identity holds only details the preview holds. A chip read before the address is typed in would leave the address out, or force a second chip read. Moving the chip read to right after the scan needs the broker to accept details added to a reserved preview, or a readout bound to an identity after the read.
- A document without a chip symbol, or without an MRZ, such as a driver's license, is not scanned: "No, fill in manually" goes straight to the form.
- The app keeps a single draft.
- An automatic result that arrives before the app records the application as sent is held in memory only. If the app closes in between, the result is lost, and the application shows as checked until the provider decides.

## Where the code lives

Use the [KYC unit tests](../tests/NeuroAccessMaui.UnitTests/Kyc) for form, evidence and review rules. The [device scenarios](../tests/README.md#kyc-scenarios) cover camera input, submission and approval.

| Area | Files |
| --- | --- |
| Service | [`IKycService`](../NeuroAccessMaui/Services/Kyc/IKycService.cs) and [`KycService`](../NeuroAccessMaui/Services/Kyc/KycService.cs): template discovery, validation, drafts, autosave, building properties and attachments, submission state |
| Template parsing | [`KycProcessParser`](../NeuroAccessMaui/Services/Kyc/KycProcessParser.cs), [`KycApplicationItem`](../NeuroAccessMaui/Services/Kyc/KycApplicationItem.cs) and the models in [`Services/Kyc/Models`](../NeuroAccessMaui/Services/Kyc/Models) |
| Field view models | [`Services/Kyc/ViewModels`](../NeuroAccessMaui/Services/Kyc/ViewModels), one `Observable*Field` class per field type, all derived from [`ObservableKycField`](../NeuroAccessMaui/Services/Kyc/ViewModels/ObservableKycField.cs) |
| Validation rules | [`KycRules`](../NeuroAccessMaui/Services/Kyc/Models/KycRules.cs) |
| Transforms | [`IKycTransform` and `KycTransformRegistry`](../NeuroAccessMaui/Services/Kyc/Transforms/IKycTransform.cs) |
| Draft storage | [`KycReference`](../NeuroAccessMaui/Services/Kyc/KycReference.cs) and [`KycReferenceSnapshot`](../NeuroAccessMaui/Services/Kyc/KycReferenceSnapshot.cs) |
| Flow state | [`KycDomain`](../NeuroAccessMaui/Services/Kyc/Domain/KycDomain.cs), [`KycTransitions`](../NeuroAccessMaui/Services/Kyc/Domain/KycTransitions.cs), [`KycSummary`](../NeuroAccessMaui/Services/Kyc/Domain/KycSummary.cs), [`KycOrderingComparer`](../NeuroAccessMaui/Services/Kyc/Domain/KycOrderingComparer.cs), and [`KycDocumentRules`](../NeuroAccessMaui/Services/Kyc/Models/KycDocumentRules.cs) for locked details, the chip read and going on without it |
| Application policy | [`KycContentPolicyService`](../NeuroAccessMaui/Services/Kyc/KycContentPolicyService.cs), [`KycPreviewPromotionService`](../NeuroAccessMaui/Services/Kyc/KycPreviewPromotionService.cs), [`KycEvidenceValidationService`](../NeuroAccessMaui/Services/Kyc/KycEvidenceValidationService.cs), [`KycApplicationStatus`](../NeuroAccessMaui/Services/Kyc/KycApplicationStatus.cs) |
| Page actions | [`Services/Kyc/Actions`](../NeuroAccessMaui/Services/Kyc/Actions) |
| Review service questions | [`Services/Forms`](../NeuroAccessMaui/Services/Forms) for the web requests and their rules, and [`KycServiceForm`](../NeuroAccessMaui/Services/Kyc/KycServiceForm.cs), which shows them on the form page |
| Pages | [`ApplicationsPage`](../NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsViewModel.cs), [`KycProcessPage`](../NeuroAccessMaui/UI/Pages/Kyc/KycProcessViewModel.cs), [`KycApplicationStatusPage`](../NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusViewModel.cs), [`KycTravelDocumentPage`](../NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentViewModel.cs), [`KycDocumentMrzScannerPage`](../NeuroAccessMaui/UI/Pages/Kyc/KycDocumentMrzScannerViewModel.cs), [`KycProfilePhotoCameraPage`](../NeuroAccessMaui/UI/Pages/Kyc/KycProfilePhotoCameraViewModel.cs) |
| Field templates | [`KycProcessPage.xaml`](../NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml), [`KycFieldTemplateSelector`](../NeuroAccessMaui/UI/Pages/Kyc/KycFieldTemplateSelector.cs), [`KycImageFieldView`](../NeuroAccessMaui/UI/Pages/Kyc/Views/KycImageFieldView.xaml) |
| Travel documents | [`Services/TravelDocuments`](../NeuroAccessMaui/Services/TravelDocuments), [`Services/Nfc`](../NeuroAccessMaui/Services/Nfc), the [`NeuroAccess.Nfc`](../NeuroAccess.Nfc) project and the [`NeuroAccessMaui.OCR`](../NeuroAccessMaui.OCR) project |
| Schema and bundled template | [`NeuroAccessKycProcess.xsd`](../NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessKycProcess.xsd) and [`PersonalId.xml`](../NeuroAccessMaui/Resources/Raw/Schemas/PersonalId.xml) |

The services are registered as singletons in [`PageAppExtension`](../NeuroAccessMaui/UI/PageAppExtension.cs), and code reaches the KYC service through `ServiceRef.KycService`. See [Services](services.md) for how services are resolved.

---

[All documentation](README.md)
