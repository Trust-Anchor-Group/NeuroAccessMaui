# Travel document scanning

An [identity form](../configuration/identity-templates.md) can ask the camera to read the machine-readable zone (MRZ) printed on a passport or ID card. The NFC step then uses that information to read the document chip. These are separate steps. When investigating a failed application, first establish which one completed.

## When the scanner opens

When the template uses Preview mode with `Nfc enabled="true"` and the device can read ISO-DEP chips, a new application, or a draft with no field values and no saved MRZ or readout, opens [`KycTravelDocumentPage`](../../NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentViewModel.cs) before the form. On a device without chip support the page goes straight to the form. The page moves through the states `Intro`, `MrzGuide`, `MrzCapture`, `MrzCaptured`, `NfcReady`, `NfcReading`, `Success` and `Error`, and reopening it resumes at the right state from what the draft has saved.

The page is used twice. First it only scans the MRZ, and returns to the form with the scanned details locked. When the user taps Continue on the last page of the form, the form opens it again with `ReadChip`, and it reads the chip and goes on to the summary. [`KycDocumentRules.AfterLastPage`](../../NeuroAccessMaui/Services/Kyc/Models/KycDocumentRules.cs) decides what comes after the last page:

| Situation | After the last page |
| --- | --- |
| A scan whose chip is unread, and the user did not go on without it | The chip read |
| The template requires the chip, and it is unread, even with nothing scanned | The travel document page: it scans the document first when needed, then reads the chip |
| A chip read whose reservation is outdated, because a value of the form differs from the one it had at the read | The chip read again; the old read and its reservation are let go first, and the scan is kept |
| The chip has been read, the user went on without it, nothing was scanned, or the phone or template doesn't offer the chip | The summary |

The same check runs when the user returns to the summary after changing a detail, and when a draft would open at the summary: such a draft opens at its last page instead, where Continue starts the chip read. Sending checks it once more (`KycDocumentRules.MustReadChipBeforeSending`), and also asks the server if the reservation still holds what the form holds.

When the chip is read, the draft keeps a fingerprint of each value of the form (`ReservedFieldFingerprints`, taken with `KycReviewFingerprints`), photos and files left out. A value that differs from its fingerprint later, or a field filled in or emptied since, makes the reservation outdated (`KycDocumentRules.IsReservationOutdated`). While the reservation is held, the form doesn't fill empty fields from the user's current ID, so a field the user emptied stays empty.

```mermaid
sequenceDiagram
    participant U as User
    participant T as KycTravelDocumentPage
    participant S as KycDocumentMrzScannerPage
    participant F as KycProcessPage
    participant B as Broker
    participant C as Document chip
    U->>T: Start
    T->>S: Open scanner
    S-->>T: MRZ read and checked
    T->>T: Save MRZ, fill and lock mapped fields
    T->>F: Form, scanned details locked
    U->>F: Type the other details, Continue on the last page
    F->>T: Read the chip
    T->>B: Reserve preview identity
    B-->>T: Reserved identity ID
    U->>C: Hold document to the phone
    T->>C: Authenticate with PACE or BAC, read data groups
    C-->>T: Data and signatures
    T->>T: Save readout, fill and lock mapped fields
    T->>F: On to the summary
```

## Scanning the MRZ

[`KycDocumentMrzScannerPage`](../../NeuroAccessMaui/UI/Pages/Kyc/KycDocumentMrzScannerViewModel.cs) reads the machine readable zone on the device. Nothing is sent to a server.

- The camera view from [`NeuroAccessMaui.Camera`](../../NeuroAccessMaui.Camera) delivers grayscale frames about every 150 ms from the rear camera, and the torch can be switched on.
- [`MrzPreviewAnalysisService`](../../NeuroAccessMaui.OCR/Services/MrzPreviewAnalysisService.cs) runs each frame through two ONNX models, one that finds the MRZ and one that reads its characters. The models ship in `NeuroAccessMaui/Resources/Raw/OcrModels`, which `ocr_models_manifest.json` describes, and `MauiProgram.cs` registers the OCR services with `RegisterOcrServices`.
- Each read is checked against the MRZ check digits. [`MrzReadConsensus`](../../NeuroAccessMaui.OCR/Pipeline/MrzReadConsensus.cs) combines reads over several frames before it accepts a result.
- The scanner guides the user with hints such as moving closer, reducing glare and holding steady.
- An accepted read must be a passport (`P`) or identity card (`I`) with readable birth and expiry dates. An expired document shows an overlay, and so does an unsupported document type once the same document has been seen three times. TD1, TD2 and TD3 layouts are recognized.

The scanner returns its result through a `TaskCompletionSource` in [`KycDocumentMrzScannerNavigationArgs`](../../NeuroAccessMaui/UI/Pages/Kyc/KycDocumentMrzScannerNavigationArgs.cs), with one of the outcomes in [`KycDocumentMrzScannerOutcome`](../../NeuroAccessMaui/UI/Pages/Kyc/KycDocumentMrzScannerOutcome.cs): `Accepted`, `Cancelled`, `CameraPermissionDenied`, `CameraUnavailable` or `Failed`.

After a successful scan the travel document page saves the MRZ in the draft and fills fields that map to `LAST`, `FIRST`, `MIDDLE`, `COUNTRY` (from the issuing state), `NATIONALITY`, `GENDER`, `PNR` (from the optional data, when it is a valid personal number for the issuing state) and the birth date keys. It records the fields it filled in as `ScannedFieldIds`, and they stay locked while the scan is kept. A personal number the MRZ doesn't hold stays empty, editable and as optional as the template makes it. A full MRZ is 72, 88 or 90 characters without line breaks, and a shorter saved MRZ sends the user back to scan again.

## Reading the chip

1. The page reserves a preview identity on the broker with `XmppService.ApplyPreviewLegalIdentity`, sending the properties the form has at that moment. It reuses an earlier reservation when the current signing keys can still sign for it. The reserved identity ID is passed to the chip reader as a key seed, which ties the readout to this application.
2. [`INfcIsoDepSessionService`](../../NeuroAccessMaui/Services/Nfc/NfcIsoDepSessionService.cs) starts a platform session: [`AndroidNfcIsoDepSessionService`](../../NeuroAccessMaui/Platforms/Android/Nfc/AndroidNfcIsoDepSessionService.cs) or [`IosNfcIsoDepSessionService`](../../NeuroAccessMaui/Platforms/iOS/Nfc/IosNfcIsoDepSessionService.cs). Other platforms get `DefaultNfcIsoDepSessionService`, which reports that chips are not supported. On iOS 16 and later, a read that fails to authenticate, or loses the connection during the PACE key exchange, is retried once with PACE polling.
3. [`TravelDocumentReadoutService`](../../NeuroAccessMaui/Services/TravelDocuments/TravelDocumentReadoutService.cs) runs `TravelDocumentsClient` from [`NeuroAccess.Nfc`](../../NeuroAccess.Nfc/TravelDocuments/TravelDocumentsClient.cs). It authenticates with PACE when the chip supports it and with BAC otherwise, using keys derived from the MRZ. It then reads the data groups, checks their hashes against the document security object, and checks the signing certificates and their revocation status. Network traffic during the read goes through the broker's HTTP proxy.
4. The whole exchange with the chip is recorded as XML in Waher's sniffer format, starting with the MRZ. This record is the chip readout. The page saves it in the draft as `NfcReadoutXml`, fills the mapped fields from the chip data and makes them read-only.

The page reports progress in the stages of [`TravelDocumentReadStage`](../../NeuroAccessMaui/Services/TravelDocuments/TravelDocumentReadStage.cs): detect, secure, read and verify. It expands placement help after 12 seconds without a chip, and announces changes to screen readers.

When the user sends the application, the readout is attached as `NFC.xml`, or the `attachmentName` of the evidence policy.

## Failures and recovery

[`TravelDocumentFailureFactory`](../../NeuroAccessMaui/Services/TravelDocuments/TravelDocumentFailureFactory.cs) turns platform and chip errors into a [`TravelDocumentFailureCode`](../../NeuroAccessMaui/Services/TravelDocuments/TravelDocumentFailureCode.cs) and a suggested [`TravelDocumentRecoveryAction`](../../NeuroAccessMaui/Services/TravelDocuments/TravelDocumentRecoveryAction.cs):

| Recovery action | Typical causes | What the page does |
| --- | --- | --- |
| `RetryCurrentStep` | Lost connection, timeout, the user cancelled the system sheet, revocation status unknown | Starts the chip read again |
| `RestartFlow` | Authentication failed, often because the MRZ was misread | Opens the scanner again |
| `UseAnotherDocument` | A revoked certificate | Opens the scanner for another document |
| `CloseFlow` | No NFC on the device, a missing iOS entitlement | Continues to the form without the chip. Not offered when the template requires the chip. |
| `ContactSupport` | Data that does not match its hash, data groups that cannot be parsed, an invalid certificate, an old document type the reader does not support | Closes the page and keeps the scanned details |

After a failed read the page uploads the partial readout to the reserved preview identity, so the broker can see what went wrong.

Each attempt is logged as the telemetry event `TravelDocumentNfcScanTelemetry` with the template ID, outcome, failure code and duration.

## Locked details

Details read from the document are locked, so the user never types over what the document says. [`KycDocumentRules.LockedFieldIds`](../../NeuroAccessMaui/Services/Kyc/Models/KycDocumentRules.cs) puts the locked set together:

- While the scan is kept, the fields the MRZ filled in (`ScannedFieldIds`).
- Once the chip has been read, the fields the chip filled in (`NfcVerifiedFieldIds`).

Nothing else is locked. Details the user typed, such as the address and the organization, stay editable after the chip read, keep their edit links in the summary, and are never said to be read from the document. Changing one makes the chip read's reservation outdated, so the chip is read again after the last page.

A locked field is not drawn as an input. The form page shows the page's locked details together in one card, under a banner that says they were read from the chip only when the chip filled in every one of them, and that they were read from the document otherwise, and each detail has a lock icon that a screen reader reads as "Can't be changed". Only the fields neither source filled in are inputs, such as the address and the organization.

"Something is wrong" under the card opens a sheet with two ways out: scan the document again, or, when the template does not require the chip, type the details in. Both let the scan, the chip read and the reserved preview identity go, which also unlocks the fields. A locked detail that a review names can't be opened from the summary or the status page; the user takes the same way out.

## Going on without the chip

The travel document page offers to go on without the chip in its introduction ("No, fill in manually"), as "Continue without chip", and as the recovery action `CloseFlow`. [`KycDocumentRules.WithoutChip`](../../NeuroAccessMaui/Services/Kyc/Models/KycDocumentRules.cs) decides what that does:

| Situation | What happens |
| --- | --- |
| The chip has been read | The form goes on with the chip's details. |
| The template requires the chip | Nothing: none of the three actions is offered, the page stays, and a scan is kept. The page offers to try the chip again. |
| A document was scanned | The scan is kept and its details stay locked. The draft records `TravelDocumentChipSkipped`, the reserved preview identity is let go, and `evidence.travelDocument.nfc.completed` becomes `false`, so the template's pages of document photos show. Sending no longer waits for the chip. |
| Nothing was scanned | The details are typed in, and the template's pages of document photos show, as before. |

A chip read clears the skip, and so does a new scan.

When the chip read that comes after the last page fails or is cancelled, the same rules apply. With the chip required, the page offers to try again, and closing it returns to the last page. On a phone that reads chips, the summary and Send stay out of reach until the chip has been read, whether or not a document was scanned: Continue on the last page, returning to the summary, a draft that would open at the summary, and Send all open the travel document page, which scans the document first when nothing is scanned. Without the requirement, "Continue without chip" keeps the scan locked and opens the form where the photos of the document are asked for.

## Taking photos

An `image` field with `CameraOnly` opens [`KycProfilePhotoCameraPage`](../../NeuroAccessMaui/UI/Pages/Kyc/KycProfilePhotoCameraViewModel.cs). It uses the front camera for a selfie and the rear camera for documents, draws a guide for the capture profile (a frame of 1.42:1 for a passport page and 1.586:1 for an ID card, with an illustration), and lets the user retake the photo or use it. The page returns the JPEG through the `TaskCompletionSource` in its navigation arguments.

Without `CameraOnly`, the field uses the system camera or the photo gallery, through `MediaPicker`, followed by the cropping page unless cropping is turned off.

Continue with [submission and review](../kyc.md#submitting-the-application).

---

[All documentation](../README.md)
