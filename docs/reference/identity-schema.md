# Identity form XML reference

Start with the [one-field form](../configuration/identity-templates.md) or adapt the [complete example](#example-template). The app validates templates against [NeuroAccessKycProcess.xsd](../../NeuroAccessMaui/Resources/Raw/Schemas/NeuroAccessKycProcess.xsd) before displaying them.

## Document structure

The schema fixes the order of elements, and a template with elements out of order fails validation and is skipped.

| Element | Child elements, in this order |
| --- | --- |
| `KYCProcess` | `Name`?, `IdentityApplication`?, `Evidence`?, then one or more `Page` |
| `Page` | `Title`?, `Description`?, `Condition`?, `Metadata`?, then any mix of `Field` and `Section` |
| `Section` | `Label`?, `Description`?, then any number of `Field` |
| `Field` | `Label`?, `Hint`?, `Placeholder`?, `Description`?, `Default`?, `Metadata`?, `ValidationRules`?, `Options`?, `Condition`?, then any number of `Mapping` |

A `?` marks an optional element.

A page has a required `id` attribute. A field has the required attributes `id` and `type`, and the optional `required` (default `false`). Keep page and field IDs unique. The schema declares this, but its uniqueness checks do not match namespaced elements, so a duplicate ID passes validation and makes fields overwrite each other's values.

The parser ignores these attributes, although the schema allows them: `title` on `Page`, `label` on `Section` and `specialType` on `Field`. Use the `Title` and `Label` elements instead.

## Localized text

`Name`, `Title`, `Label`, `Hint`, `Placeholder`, `Description` and validation `Message` elements hold one `<Text lang="xx">` child per language, where `xx` is a two-letter language code. The app shows the text for the device language, then English, then the first entry. An element with no `<Text>` children uses its own text as English.

```xml
<Label>
	<Text lang="en">First names</Text>
	<Text lang="sv">Förnamn</Text>
</Label>
```

## Pages and sections

The user moves through the pages in template order. A page with a `Condition` is shown only while the condition holds. A section is a titled group of fields inside a page. It has no condition of its own and is hidden when none of its fields are visible.

## Field types

The `type` attribute accepts each value in lowercase or with a capital first letter, such as `text` or `Text`.

| Type | Shown as | Stored value |
| --- | --- | --- |
| `text` | Text entry | The text |
| `email`, `phone` | Text entry. The app does not check the format, so add a `RegexRule` if you need one. | The text |
| `integer`, `decimal` | Numeric entry | The number |
| `date` | Date picker | `yyyy-MM-dd` |
| `boolean` | A switch with the `Hint` text beside it. When `required="true"`, the switch must be on, which suits a confirmation. | `true` or `false` |
| `picker` | Drop-down list of the `Options` | The chosen option's `value` |
| `radio` | Radio buttons for the `Options` | The chosen option's `value` |
| `checkbox` | One check box per option | The chosen values, separated by commas |
| `country` | Drop-down list. Without `Options` it lists every country by ISO 3166-1 alpha-2 code, with the country of the user's current identity first. An optional country field also gets an empty "not specified" choice. | The country code, such as `SE` |
| `gender` | Drop-down list. Without `Options` it lists the ISO 5218 genders. | The ISO 5218 letter |
| `image` | Photo card with camera and, where allowed, gallery buttons. See [Photo fields](#photo-fields). | The JPEG image |
| `label` | The `Label` text as a heading. No input. | None |
| `info` | The `Label` and `Description` in a box. No input. | None |
| `file` | Placeholder buttons that do nothing yet. Do not use this type. | None |

A field whose ID is `country` starts with the country of the phone number the user verified during onboarding, or else the country of the current identity. When its value changes, personal-number fields update their placeholder and are validated again.

## Options and defaults

`picker`, `radio` and `checkbox` fields need an `Options` element with at least one `<Option value="...">`. Give every option `<Text>` children, since they are the text the user sees.

`Default` sets the starting value. A `date` field accepts `now()` for today, or a date such as `1990-01-31`. `boolean`, `integer` and `decimal` fields parse the text, and other types take it as is.

## Conditions

A `Condition` names another field with `FieldRef`, and optionally a value with `Equals`.

- Without `Equals`, the condition holds when the referenced field has any value.
- With `Equals`, it holds when the value equals the text, ignoring case.
- A condition that refers to a field ID that does not exist never holds. The schema does not catch this.
- A `checkbox` value is a comma-separated list, so `Equals` matches only when exactly that set of options is chosen. A single-option check box, as in the example below, works well.

Fields that are hidden by a condition are neither validated nor sent.

The app also sets the value `evidence.travelDocument.nfc.completed` to `true` or `false`. It is `true` once a passport or ID card chip has been read, and also while a scanned document waits for its chip to be read at the end of the form. It is `false` when nothing was scanned, and when the user went on without the chip. Use it as a `FieldRef` to show photo pages only to users who did not read the chip, as the bundled template does. You do not need to declare a field with that ID.

## Validation rules

Every field with `required="true"` must have a value. `ValidationRules` adds one or more of these rules:

| Rule | Settings | Checks |
| --- | --- | --- |
| `LengthRule` | Attributes `min` and `max`, both optional | The number of characters |
| `RegexRule` | A `Regex` child with a .NET regular expression | That the pattern matches the value. An invalid pattern is ignored. |
| `DateRangeRule` | Attributes `min` and `max` as `yyyy-MM-dd`, both optional | That the date is within the range |
| `PersonalNumberRule` | An optional `CountryFieldReference` child with the ID of a country field | That the value is a valid personal number for the country. The country comes from the referenced field, then from the field with ID `country`, then from the user's profile. Without a country the rule passes. |

Each rule takes an optional localized `Message`. Without one, the app shows a built-in English message. The app validates a field half a second after the user stops typing, and validates the whole page again when the user taps Next.

## Mappings and transforms

A `Mapping` sends the field's value as an identity property with the name in `key`. A field can have several mappings, and a field without mappings is shown but not sent. Empty values are not sent.

Each mapping can run `Transform` steps in order:

| Transform | Result |
| --- | --- |
| `trim` | Removes leading and trailing white space |
| `uppercase`, `lowercase` | Changes the case |
| `day`, `month`, `year` | The day, month or year of a date, as a number |
| `ageAbove` | The highest of the ages 13, 15, 16, 18, 20 and 21 that the person has reached, from a birth date. Empty for anyone younger than 13 or older than 120. |
| `personalNumberNormalize` | The personal number in its normalized form for the country, or the original value if it is not valid |

Transform names ignore case. An unknown transform is skipped, and a mapping whose result is empty is not sent. A mapping to `PNR`, and any mapping on a field with ID `personalNumber`, gets `personalNumberNormalize` added at the end.

Use these property keys so that the app, the summary and the reviewers recognize the values. The scanner and the chip reader fill fields that map to the keys marked with an asterisk.

| Data | Keys |
| --- | --- |
| Name | `FIRST`\*, `MIDDLE`\*, `LAST`\* |
| Birth | `BDAY`\*, `BMONTH`\*, `BYEAR`\* (map a single `date` field to all three with the `day`, `month` and `year` transforms), `AGEABOVE` |
| Person | `PNR`\*, `GENDER`\*, `NATIONALITY`\*, `COUNTRY`\* |
| Address | `ADDR`, `ADDR2`, `ZIP`, `AREA`, `CITY`, `REGION` |
| Organization | `ORGNAME`, `ORGNR`, `ORGDEPT`, `ORGROLE`, `ORGADDR`, `ORGADDR2`, `ORGZIP`, `ORGAREA`, `ORGCITY`, `ORGREGION`, `ORGCOUNTRY` |
| Contact | `PHONE`, `EMAIL`. The app adds these from the profile when no field maps them. |

## Photo fields

An `image` field becomes an attachment named after its first mapping key plus `.jpg`, so a field mapped to `ProfilePhoto` produces `ProfilePhoto.jpg`. Give every image field a mapping. The app compresses the photo to at most 1920 pixels on the longest side at JPEG quality 80, unless `PreserveOriginalCapture` is set.

Photos are always taken with the app's own camera page, never the phone's camera app: on iOS the system camera returns a redrawn PNG without metadata that is several times larger. The camera page takes still photos of about 12 megapixels at JPEG quality 92, so a photo sent with `PreserveOriginalCapture` is the camera's own JPEG file, with its EXIF metadata, and stays well under the server's upload limit (20 MB per file on the Neuron). Identity photos (the `Selfie`, `Passport`, `IdCardFront` and `IdCardBack` profiles) never offer the gallery, since a saved photo may have been edited.

Applications send only JPEG files. A stored photo in another format, such as one taken before this rule, is converted to a JPEG file at full size when the application is sent. A photo larger than the server's limit is refused when it is taken, and again before sending, with a message asking the user to take it again.

`Metadata` tunes the field. Each child element is one setting, and its text is the value.

| Setting | Value | Effect |
| --- | --- | --- |
| `CaptureProfile` | `Selfie`, `Passport`, `IdCardFront`, `IdCardBack` or `Generic` | The camera guide and preview shape. Without it, the app infers the profile from the mapping key: `ProfilePhoto` gives `Selfie`, `Passport` gives `Passport`, `IdCardFront` and `DriverLicenseFront` give `IdCardFront`, and the matching `Back` keys give `IdCardBack`. |
| `CameraOnly` | `true` or `false` | Hides the gallery button. Photos always come from the app's own camera page. |
| `AllowUpload` | `true` or `false` | Whether the user can pick a photo from the gallery. `CameraOnly` overrides it, and identity photos never offer the gallery. |
| `ShouldCrop` | `true` or `false` | Set to `false` to skip the cropping page |
| `PreserveOriginalCapture` | `true` or `false` | Sends the camera's JPEG file without cropping or compression, with its metadata |
| `AspectRatio` | A decimal number with a decimal point, such as `1.5` | The width divided by the height of the preview card. A whole number such as `1` is read as an integer and ignored, so write `1.0`. |
| `TargetWidth`, `TargetHeight` | Whole numbers | Used only to work out a preview shape when there is no profile and no `AspectRatio` |

The bundled template also uses `MinDpi`, which the app ignores.

## Other field metadata

| Setting | Field types | Effect |
| --- | --- | --- |
| `Placeholder` with the value `pnr` | `text` | Shows an example personal number for the selected country as the placeholder |

Unknown settings are allowed by the schema and ignored by the app. `MaxFileSizeMB` and `AllowedFileTypes` are read but not used.

## Identity application policy

`IdentityApplication` chooses the mode and, in `Content`, which properties and attachments go where. Without it the template uses `Direct` mode and sends everything.

```xml
<IdentityApplication>
	<Mode>Preview</Mode>
	<Content>
		<Keep key="FIRST" />
		<Keep key="NATIONALITY" optional="true" default="false" />
		<Include key="ADDR" />
		<IncludeAttachment name="NFC.xml" />
		<IncludeAttachment tag="Passport" />
		<KeepAttachment tag="ProfilePhoto" />
	</Content>
</IdentityApplication>
```

| Entry | First application | Final identity (Preview mode) |
| --- | --- | --- |
| `Include key` | Sent | Not sent |
| `Keep key` | Sent | Sent |
| `Keep key optional="true"` | Sent | Sent unless the user leaves it out in the ID contents step. `default` says whether it is kept when the user has not chosen, and is `true` when omitted. |
| `IncludeAttachment` | Sent | Not sent |
| `KeepAttachment` | Sent | Sent |

An attachment entry matches by `name`, the whole file name such as `NFC.xml`, or by `tag`, the file name without its extension such as `Passport` for `Passport.jpg`.

When `Content` lists at least one entry, the first application carries only the listed properties and attachments, plus the properties the app always adds (see [App-added properties](../kyc.md#app-added-properties)). When `Content` is empty or missing, it carries everything. The routing columns describe what the app sends. Whether the broker keeps or discards a value is up to the broker.

The ID contents step shows one switch per optional `Keep` entry, and groups `BDAY`, `BMONTH` and `BYEAR` into one birth date switch. It appears after the last form page in Preview mode, when the template has at least one optional `Keep` entry.

## Evidence policy

`Evidence` turns on reading the travel document chip.

```xml
<Evidence>
	<TravelDocument>
		<Nfc enabled="true" required="false" />
	</TravelDocument>
</Evidence>
```

| Attribute of `Nfc` | Default | Effect |
| --- | --- | --- |
| `enabled` | `false` | Offers the chip read. It works only in Preview mode. |
| `required` | `false` | Blocks sending the application until the chip has been read. The travel document page then never offers to go on without the chip. |
| `attachmentName` | `NFC.xml` | The file name of the chip readout attachment |
| `contentType` | `text/xml` | The content type of that attachment |

The `required` attribute on `TravelDocument` is parsed but has no effect.

## Page actions

A page can show a built-in action card through its `Metadata`:

```xml
<Metadata>
	<Action>TravelDocumentNfc</Action>
</Metadata>
```

`TravelDocumentNfc` is the only action. It shows a card that opens the chip reader. The card is visible in Preview mode when `Nfc enabled="true"`, the device can read chips, and no chip has been read yet. An unknown action name shows a disabled card that says the service is unavailable. `RequiredEvidence` children are parsed and not used. The bundled template uses no page actions, because a new application opens the document scanner before the form when chips can be read, and the chip is read as the step after the last page of the form.

## Example template

This example adds a birth date, country, personal number, address, optional organization, selfie and confirmation.

<details>
<summary>Show the full Direct template</summary>

```xml
<?xml version="1.0" encoding="utf-8"?>
<KYCProcess xmlns="https://paiwise.tagroot.io/Schema/NeuroAccessKycProcess.xsd">
	<Name>
		<Text lang="en">Basic ID</Text>
		<Text lang="sv">Grundläggande ID</Text>
	</Name>
	<IdentityApplication>
		<Mode>Direct</Mode>
	</IdentityApplication>
	<Page id="person">
		<Title>
			<Text lang="en">About you</Text>
			<Text lang="sv">Om dig</Text>
		</Title>
		<Field id="firstNames" type="text" required="true">
			<Label>
				<Text lang="en">First names</Text>
				<Text lang="sv">Förnamn</Text>
			</Label>
			<ValidationRules>
				<LengthRule max="100">
					<Message>
						<Text lang="en">Use at most 100 characters.</Text>
						<Text lang="sv">Använd högst 100 tecken.</Text>
					</Message>
				</LengthRule>
			</ValidationRules>
			<Mapping key="FIRST">
				<Transform name="trim" />
			</Mapping>
		</Field>
		<Field id="lastNames" type="text" required="true">
			<Label>
				<Text lang="en">Last names</Text>
				<Text lang="sv">Efternamn</Text>
			</Label>
			<Mapping key="LAST">
				<Transform name="trim" />
			</Mapping>
		</Field>
		<Field id="dob" type="date" required="true">
			<Label>
				<Text lang="en">Date of birth</Text>
				<Text lang="sv">Födelsedatum</Text>
			</Label>
			<ValidationRules>
				<DateRangeRule min="1900-01-01">
					<Message>
						<Text lang="en">Enter a date after 1900.</Text>
					</Message>
				</DateRangeRule>
			</ValidationRules>
			<Mapping key="BDAY">
				<Transform name="day" />
			</Mapping>
			<Mapping key="BMONTH">
				<Transform name="month" />
			</Mapping>
			<Mapping key="BYEAR">
				<Transform name="year" />
			</Mapping>
			<Mapping key="AGEABOVE">
				<Transform name="ageAbove" />
			</Mapping>
		</Field>
		<Field id="country" type="country" required="true">
			<Label>
				<Text lang="en">Country</Text>
				<Text lang="sv">Land</Text>
			</Label>
			<Mapping key="COUNTRY" />
		</Field>
		<Field id="personalNumber" type="text" required="true">
			<Label>
				<Text lang="en">Personal number</Text>
				<Text lang="sv">Personnummer</Text>
			</Label>
			<Metadata>
				<Placeholder>pnr</Placeholder>
			</Metadata>
			<ValidationRules>
				<PersonalNumberRule>
					<CountryFieldReference>country</CountryFieldReference>
					<Message>
						<Text lang="en">This is not a valid personal number for the selected country.</Text>
					</Message>
				</PersonalNumberRule>
			</ValidationRules>
			<Mapping key="PNR" />
		</Field>
	</Page>
	<Page id="address">
		<Title>
			<Text lang="en">Address</Text>
			<Text lang="sv">Adress</Text>
		</Title>
		<Section>
			<Label>
				<Text lang="en">Home address</Text>
				<Text lang="sv">Hemadress</Text>
			</Label>
			<Field id="address" type="text" required="true">
				<Label>
					<Text lang="en">Street address</Text>
				</Label>
				<Mapping key="ADDR" />
			</Field>
			<Field id="zip" type="text" required="true">
				<Label>
					<Text lang="en">Postal code</Text>
				</Label>
				<ValidationRules>
					<RegexRule>
						<Regex>^[0-9A-Za-z \-]{3,10}$</Regex>
						<Message>
							<Text lang="en">Enter a valid postal code.</Text>
						</Message>
					</RegexRule>
				</ValidationRules>
				<Mapping key="ZIP" />
			</Field>
			<Field id="city" type="text" required="true">
				<Label>
					<Text lang="en">City</Text>
				</Label>
				<Mapping key="CITY" />
			</Field>
		</Section>
	</Page>
	<Page id="organization">
		<Title>
			<Text lang="en">Organization</Text>
		</Title>
		<Field id="isOrg" type="checkbox">
			<Label>
				<Text lang="en">Do you represent an organization?</Text>
			</Label>
			<Options>
				<Option value="yes">
					<Text lang="en">Yes, I represent an organization</Text>
				</Option>
			</Options>
		</Field>
		<Field id="orgName" type="text" required="true">
			<Label>
				<Text lang="en">Organization name</Text>
			</Label>
			<Condition>
				<FieldRef>isOrg</FieldRef>
				<Equals>yes</Equals>
			</Condition>
			<Mapping key="ORGNAME" />
		</Field>
	</Page>
	<Page id="photo">
		<Title>
			<Text lang="en">Photo</Text>
		</Title>
		<Field id="profilePhoto" type="image" required="true">
			<Label>
				<Text lang="en">A photo of your face</Text>
			</Label>
			<Hint>
				<Text lang="en">Look straight into the camera in good light.</Text>
			</Hint>
			<Metadata>
				<CameraOnly>true</CameraOnly>
				<CaptureProfile>Selfie</CaptureProfile>
			</Metadata>
			<Mapping key="ProfilePhoto" />
		</Field>
	</Page>
	<Page id="confirm">
		<Title>
			<Text lang="en">Confirm</Text>
		</Title>
		<Field id="confirmInfo" type="info">
			<Label>
				<Text lang="en">Before you send</Text>
			</Label>
			<Description>
				<Text lang="en">Your provider reviews the application. You get a notification when it is approved or rejected.</Text>
			</Description>
		</Field>
		<Field id="confirm" type="boolean" required="true">
			<Label>
				<Text lang="en">Confirmation</Text>
			</Label>
			<Hint>
				<Text lang="en">The information I have given is correct.</Text>
			</Hint>
		</Field>
	</Page>
</KYCProcess>
```

</details>

---

[All documentation](../README.md)
