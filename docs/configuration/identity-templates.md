# Publish an identity verification form

Each form is an XML document on your Neuron's **NeuroAccessKyc** PubSub node. This example adds a form called **Example registration** to **ID applications**. Use a test account so you can check the result without replacing someone's draft.

## Create a one-field form

Save the following as `MyTemplate.xml`. The field ID `firstNames` identifies the value in the form. The mapping `FIRST` puts it on the identity. You can translate the label without changing either key.

```xml
<KYCProcess xmlns="https://paiwise.tagroot.io/Schema/NeuroAccessKycProcess.xsd">
	<Name>
		<Text lang="en">Example registration</Text>
	</Name>
	<IdentityApplication>
		<Mode>Direct</Mode>
	</IdentityApplication>
	<Page id="person">
		<Title>
			<Text lang="en">About you</Text>
		</Title>
		<Field id="firstNames" type="text" required="true">
			<Label>
				<Text lang="en">First names</Text>
			</Label>
			<Mapping key="FIRST">
				<Transform name="trim" />
			</Mapping>
		</Field>
	</Page>
</KYCProcess>
```

The transform removes spaces around the name. This example tests whether the form appears and maps the name correctly. Your provider may require more fields to approve an ID.

## Validate and publish

Run this from the repository root with `xmllint` installed.

```sh
xmllint --noout --schema NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessKycProcess.xsd MyTemplate.xml
```

1. Check that page and field IDs are unique and each `FieldRef` names an existing field. These checks can pass the schema even when the references are wrong.
2. Publish the XML as the payload of a PubSub item with a stable ID such as `ExampleRegistration`. Grant your test account read access to `NeuroAccessKyc`.
3. Sign in with the test account, open **ID applications** on Home and look for **Example registration**. Seeing only **Personal ID** can mean discovery failed. Check [template loading](../kyc.md#finding-templates).
4. Enter a sample name and inspect the summary. You can stop before submission.

## Update or withdraw a form

Update the same PubSub item to change future applications. Delete the item to withdraw it. Reopen **ID applications** to refresh the list.

A draft keeps the XML it started with. To check a new version, open a new application on a separate test profile. **Free up space** preserves the draft.

## Choose an application mode

| Mode | What the app sends | Starting point |
| --- | --- | --- |
| Direct | One application containing the form output | [Example with address, photo and confirmation](../reference/identity-schema.md#example-template) |
| Preview | A preview for review, then a final identity containing the details the policy keeps | [Bundled PersonalId.xml](../../NeuroAccessMaui/Resources/Raw/Schemas/PersonalId.xml) |

For a chip read, use Preview mode and enable NFC in the evidence policy. The camera reads the machine-readable zone (MRZ) first. The chip step comes after the last form page because it fixes the details of the reserved preview.

## Troubleshooting

| Symptom | Cause and fix |
| --- | --- |
| The app shows "Personal ID" instead of your template | The request failed, the node has no items, or none of them validated. Look in the log for `XmlValidationFailed` (with line and position), `KycXmlValidationBothFailed` and exceptions from `LoadKycApplicationsPageAsync`. Check that the user's account can read the node. |
| One template is missing and others show | That item failed validation or parsing. Validate it with `xmllint`. A common mistake is an element out of order, such as `Mapping` before `ValidationRules` or `Condition`. |
| A change to a template does not show | The user has a draft started from the old version. Starting a new application picks up the new version. |
| A field never appears | Its `Condition` refers to a field ID that does not exist, or uses `Equals` with a value the referenced field never has. Remember that check boxes store a comma-separated list. |
| A value is missing from the identity | The field has no `Mapping`, was hidden when the user moved on, was empty, a transform returned an empty value, or the `Content` policy does not list the key. |
| A photo is missing from the identity | The `Content` policy does not list its file name or tag, or, in Preview mode, the final identity gets only `KeepAttachment` entries. |
| The chip read is never offered | The template is not in Preview mode, `Nfc enabled` is not `true`, or the device has no NFC. The NFC tester in Settings, under the beta features once they are turned on, shows whether the device sees the chip. |
| The chip read fails at authentication | The MRZ was misread. Scan the document again. |
| Templates parse but texts are in English | The template has no `<Text>` for the device language. |

See the [XML reference](../reference/identity-schema.md) for field types, conditions, validation rules and the complete example. The [application flow](../kyc.md) covers discovery, drafts and review.

---

[All documentation](../README.md)
