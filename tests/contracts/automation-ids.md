# Automation metadata contract

`NeuroAccessMaui/UI/Automation/AutomationIds.cs` is the single catalog. `NeuroAccessMaui.Testing` links that platform-free source directly; there is no second catalog to synchronize. Every constant declares its owning production/developer view. Fixed identifiers are unique within the active tree. Dynamic controls use registered prefixes and stable schema or opaque record keys through `AutomationIds.ForKey`.

Android selectors use native resource IDs (`<application package>:id/<identifier>`). iOS selectors use accessibility identifiers. Spoken descriptions and translated text are not used as technical IDs. Language UI checks compare representative controls against the real app resources for an explicitly requested culture; ordinary journeys assert state and business outcomes without cosmetic wording snapshots.

Naming is `<type>_<area>_<view>[_<role>]`, with `dev_` reserved for developer-only chrome. Types are screen, popup, button, input, label, image, control and item. Never reuse a value from `AutomationIds.Retired`. Assign metadata on its owner, not in shared styles. Scope controls to their screen and require a unique visible match. `MobileUi.Click` waits for a control to be enabled, so assert enabled state only where the disabled state matters.

`AutomationIds.ForKey(Prefix, Keys...)` encodes each nonempty UTF-8 key as lowercase hexadecimal, with `_key_` before the first segment. This preserves punctuation, case and segment boundaries. Keys must be schema keys or opaque record IDs, never entered text, PINs, OTPs, translated labels or row indices. Encoding is reversible and is not anonymization; protected artifacts may contain these keys.

Dynamic key sources:

| Prefix | Key |
|---|---|
| ItemSettingsLanguageOption | Language code |
| ItemContractsNewRolereference | The parameter's name in the template |
| ButtonContractsTextDetail | The parameter's name in the template; a detail the text uses twice gets the same ID twice |
| ButtonContractsTextGeo | The parameter's name in the template; a place the text uses twice gets the same ID twice |
| ItemContractsValuesGeo | The parameter's name in the template |
| ItemContractsPeople | The person's legal ID |
| ItemContractsCheckPerson | The person's legal ID |
| ButtonContractsTextFile | The parameter's name in the template; a file the text uses twice gets the same ID twice |
| ItemContractsValuesFile | The parameter's name in the template |
| ItemContractsSignFile | The parameter's name in the template |
| ItemContractsSignAttachment | The file parameter's name or the attachment ID for a file without a parameter |
| ButtonContractsNewFile | The file parameter's name in the template |
| ItemContractsOverviewFile | The file parameter's name in the template, or the file's attachment ID when no parameter names it |
| ButtonContractsOverviewAddfile | The file parameter's name in the template |
| ItemWalletTokenFiletag | The tag's name in the token |
| ButtonWalletXmlviewerPicture | Where the picture is in the XML: the element names from the root joined with /, and @ and the attribute's name for an attribute, such as `Bundle/entry/resource/Binary/data@value`; pictures at the same place in repeated parts get the same ID |
| ItemSharedPhonecountryOption | Country Alpha2 |
| DevItemPlatformCatalogScenario | Subject and scenario keys |
| LabelIdentityCardFieldname / Fieldvalue | Property schema key, on the ID page and on its technical details sheet; ABOUT_ISSUED_BY and ABOUT_APPROVED for the rows under About this ID |
| ControlIdentityCardSummary | ID card state key, on the ID card that the ID page and Show my ID share, from `IdCardStateMapper.KeyOf`; for someone else's ID or an older one, the key of the state its identity gives: basic, basicexpiressoon, basicexpired, verified, expiressoon, checking, notapproved, expired, blocked, replaced; unverified for an ID the app could not check |
| LabelIdentityShowidFieldname / Fieldvalue | Property schema key, as on the ID page, under Show more on Show my ID; ABOUT_ISSUED_BY and ABOUT_APPROVED for the rows under About this ID |
| ItemIdentityOlderids | The older ID's identity ID, on the sheet of older IDs |
| ButtonIdentityCardPhoto | The photo attachment's ID |
| ButtonIdentityCardCopy | Property schema key: IDENTITY_ID, JID, DEVICE_ID |
| ItemApplicationsCatalogTemplate | Source.ItemId |
| LabelApplicationsCatalogState | `ApplicationListRules.KeyOf`: notsent, checking, waitingforconfirmation, needschanges, finishing, notapproved, approved, expired, replaced, withdrawn, blocked, ranoutoftime |
| ItemApplicationsCatalogEarlier | The earlier ID's identity ID |
| ItemKycStatusService / ImageKycStatusServicelogo | The review service's type and identifier, as `Type.Id` (`Id` when it has no type) |
| ItemKycStatusAsked | The petition ID of the request to the person or service |
| ItemKycStatusOpendetail / ItemKycStatusConfirmeddetail | Mapping of the detail or photo the review names: the property key such as `ADDR`, `BDATE` for a birth date, or a photo's file name without its extension such as `ProfilePhoto` |
| ItemContactsListContact | Contact card UID, or the stored contact's object ID in a list a caller passes in |
| ItemContactsListRequest | Requester's chat address |
| LabelContactsListEmpty | `ContactPickerRules.KeyOf`: nomatch (a search or filter finds no one), nodigitalids (a pick that needs a digital ID, where no contact has one), nocontacts (a pick with no contacts) |
| ItemContactsExportContact | Contact card UID, or the stored contact's object ID |
| ItemContactsImportCard | Card UID in the file, or the UID of the contact it updates |
| ItemContactsCardDetail | Opaque key made for each detail row when the card is shown |
| InputContactsEditPhone / ButtonContactsEditRemovephone, InputContactsEditEmail / ButtonContactsEditRemoveemail | Opaque key made for each phone number or email address when the page opens or the field is added |
| LabelContactsChatPeer | Chat address (bare JID) of the person or group |
| ItemContactsChatSent / Received | The message's persisted ObjectId |
| ItemMainChatsChat | The conversation's chat address |
| ItemMainChatsRequest | Requester's chat address |
| ButtonMainChatsJoin / Decline | The invited group's chat address |
| ItemGroupsInfoMember / ButtonGroupsInfoAddcontact | Member's chat address |
| ItemGroupsNewPerson / ButtonGroupsNewRemove | Person's chat address |
| InputGroupsEditField | Field key: name, description or myname |
| ItemGroupsSharedGroup | The group's chat address |
| ItemMainNotificationsRequest | The notification record's stable Id |
| ItemMainNotificationsNotice | The notification record's stable Id |
| ButtonMainNotificationsRemove / ButtonMainNotificationsSwiperemove | The notification record's stable Id |
| ControlMainSettingsIdcard | ID card state key from `IdCardStateMapper.KeyOf`, the same keys as ControlMainHomeIdcard |
| ItemContractsListContract | The contract ID |
| ItemContractsListRequest | The petition ID, or else the notification record's Id |
| ItemContractsListFamily | The lowest contract ID among the folded contracts |
| LabelContractsListGroup | The group key from `ContractListRules.GroupKey`: needsyou, waiting, active, ended |
| LabelContractsListCount | The group key; only needsyou shows a count |
| ButtonContractsListMore | The group key |
| LabelContractsNewIncontract | The parameter's name in the template |
| LabelContractsNewRoleincontract | The role's name in the template |
| ControlMainHomeIdcard | ID card state key from `IdCardStateMapper.KeyOf`, from the ID in use: basic, basicexpiressoon, basicexpired, verified, expiressoon, expired, checking, notapproved, blocked, replaced, noid |
| ItemMainHomeNeedsyou | The notification record's stable Id, or `idapplication` (`NeedsYouItem.ApplicationId`) for the row that says the Personal ID application needs changes |
| ControlMainHomeApplicationrow | Row state key from `IdApplicationRowMapper.KeyOf`: notsent, checking, inreview, needschanges, notapproved, ranoutoftime, finishing |
| ItemWalletMainToken | Token ID |
| ItemWalletMainPayment | "p" + payment ID for a payment waiting to be picked up, or "e" + transaction ID |
| ItemWalletAddService | The payment service's type and ID, joined with \| |
| ImageWalletAddLogo | The payment service's type and ID, joined with \| |
| ItemThingsListRequest | The notification record's Id, or the old event's ObjectId |
| ItemThingsListThing | The stored thing's ObjectId |
| ItemThingsThingReading / ItemThingsReadingsValue | The field name as the thing names it |
| ItemThingsThingDetail | The tag name |
| ItemThingsThingDecision | The stored answer's ObjectId |
| ItemThingsAccessType | One of now, status, history, identity, calculated, peaks |
| ItemThingsAccessName | The value or setting name |
| ItemThingsAccessScope | caller, domain or anyone, or user_N, service_N or device_N for the request's Nth token of that kind |
| ItemThingsAccessCallerdetail / ItemThingsAccessThingdetail | The tag name |
| ItemThingsThingRequest | The notification record's Id |
| LabelThingsListValue / LabelThingsListRequests | The stored thing's ObjectId |
| ControlKycProcessPage | Current page's schema ID |
| InputKycProcessField | Identity-property mapping, composite `BDATE`, or unmapped schema ID |
| LabelKycSummaryValue | Summary identity-property mapping |
| ItemKycProcessIssue / ButtonKycStatusFix | Summary mapping of the detail or photo to change: `BDATE` for a birth date, a photo's tag |
| InputKycProcessKeep | Keep group: `BDATE`, or the optional property key |
| ControlKycStatusState | `KycStatusRules.KeyOf`: notsent, checking, waitingforpeople, needschanges, finishing, notapproved, approved, expired, replaced, blocked, error, ranoutoftime, contactnotconfirmed |
| ControlKycConfirmcontactStep | The code step: phone or email |
| ControlFormsFormResult | The banner's tone on the form page: info, warning, error or success |
| ItemFormsFormTab | The page's position in the form's layout, from 1 (xdl pages have no ID of their own) |
| LabelFormsFieldError, InputFormsFieldText, ButtonFormsFieldReveal, ButtonFormsFieldContact, InputFormsFieldNumber, ButtonFormsFieldDecrease, ButtonFormsFieldIncrease, InputFormsFieldSwitch, InputFormsFieldDate, InputFormsFieldTime, ButtonFormsFieldClear, InputFormsFieldHours, InputFormsFieldMinutes, InputFormsFieldSeconds, ButtonFormsFieldColor, InputFormsFieldMultiline, ButtonFormsFieldChoose, LabelFormsFieldReadonly, LabelFormsFieldFixed, ImageFormsFieldMedia | The field's variable name (var) in the form; a fixed field without one has no ID |
| ItemFormsFieldOption / ItemFormsOptionsOption | The field's variable name and the option's value, joined with \| |
| ControlOnboardingProfileIdentity | Actual profile state and opaque legal identity ID (automation builds only) |

For example, `AutomationIds.ForKey(AutomationIds.ItemSettingsLanguageOption, "sv")` produces `item_settings_language_option_key_7376`. `AutomationKeyExtension` converts any bound key with `ToString()`, leaves an unbound or empty key unidentified and never writes back to the view model. Message bubbles use their message's persisted ID; no message contents enter their technical identifiers.

`tests/scripts/validate-automation-contract.ps1` checks ownership, declarations, dynamic namespaces, references and retired-ID reuse. The unit suite validates the actual localization resources separately. Every fixed identifier requires exactly one owner. The KYC status screen checks its shared-shell heading text and uses IDs for its title and actions.

Every ID is emitted in every build: fixed IDs with `{x:Static automation:AutomationIds.Name}`, keyed IDs with the `AutomationKey` or `KycFieldKey` converters. The shared controls in `NeuroAccessMaui/UI/Controls/Kit/` take IDs for their inner parts on properties that end in `AutomationId`, such as `BackAutomationId` on `PageHeader`, and pass them on with `KitAutomation.Forward`. The page that sets such a property owns the ID, and the check counts it like an `AutomationId` attribute. The main tab bar's buttons take their IDs from `TabDefinition.AutomationId`, assigned in `MainViewModel.cs`, which owns them; `TabNavigationHost` passes them on with `KitAutomation.Forward`. The only automation-only metadata is `ControlOnboardingProfileIdentity`, set by `UiAutomation/OnboardingPage.Automation.cs`, which shows the profile's identity state on existing onboarding chrome and never changes account state. The `UiAutomation/**` folder, which also holds the fixed-photo KYC camera, compiles only with `EnableUiAutomation=true`.

Metadata does not make a scenario pass or substitute for native rendering checks. Android and iOS require actual device verification, especially for composite controls, animated identity cards, hidden focused OTP entry and dynamic contact/chat controls.
