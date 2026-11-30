using System.Globalization;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks how a contract's details are marked where its text shows them: encrypted values, values that aren't
/// saved in the contract, and values from signers' IDs, while the contract is created and once it exists.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractDetailMarkRulesTests
{
	private static readonly ContractDetailProtection[] protections =
		[ContractDetailProtection.Normal, ContractDetailProtection.Encrypted, ContractDetailProtection.Transient];

	private static readonly bool[] both = [false, true];

	private static readonly ContractDetailWording wording = new()
	{
		Hidden = "Hidden",
		HiddenFromYou = "Hidden from you",
		HiddenSpoken = "{0}, hidden from you",
		NotSaved = "Not saved",
		NotSavedInContract = "Not saved in the contract",
		NotSavedSpoken = "{0}, not saved in the contract",
		EncryptedSpoken = "{0}, encrypted",
		RoleSpoken = "{0}, from their ID when they sign",
		GeoSpoken = "{0}, {1}, open map",
		ImageFileSpoken = "{0}, opens the photo",
		OtherFileSpoken = "{0}, {1}, opens in another app",
		OnlyPeopleInContract = "Only people in the contract see this",
		WhenRoleSigns = "When {0} signs",
		FromRoleId = "From {0}'s ID",
		TitleWithValue = "{0}: {1}",
		EncryptedNote = "The people you invite get the key.",
		EncryptedNoteReader = "Only people with the contract's key can see it.",
		TransientNote = "It's only used when the contract is created.",
		RoleNote = "It comes from {0}'s ID when they sign."
	};

	/// <summary>Marks a value from a signer's ID by whether its signer has signed, whatever protects it, whether the phone
	/// has the key, and whether the contract is being created.</summary>
	[TestMethod]
	public void Test_01_KindOf_RoleReference_SignedByValue()
	{
		foreach (ContractDetailProtection Protection in protections)
		{
			foreach (bool HasProtectedValue in both)
			{
				foreach (bool HasKey in both)
				{
					foreach (bool IsCreating in both)
					{
						Assert.AreEqual(ContractDetailMarkKind.RoleSigned, ContractDetailMarkRules.KindOf(
							Facts(Protection, "Elin Berg", HasProtectedValue, "Seller", IsCreating) with { HasKey = HasKey }));
						Assert.AreEqual(ContractDetailMarkKind.RoleUnsigned, ContractDetailMarkRules.KindOf(
							Facts(Protection, null, HasProtectedValue, "Seller", IsCreating) with { HasKey = HasKey }));
					}
				}
			}
		}
	}

	/// <summary>Leaves a normal value as it is, and a normal value nobody filled in as a blank.</summary>
	[TestMethod]
	public void Test_02_KindOf_Normal_PlainOrBlank()
	{
		foreach (bool HasProtectedValue in both)
		{
			foreach (bool HasKey in both)
			{
				foreach (bool IsCreating in both)
				{
					Assert.AreEqual(ContractDetailMarkKind.Plain, ContractDetailMarkRules.KindOf(
						Facts(ContractDetailProtection.Normal, "1 500", HasProtectedValue, null, IsCreating) with { HasKey = HasKey }));
					Assert.AreEqual(ContractDetailMarkKind.Missing, ContractDetailMarkRules.KindOf(
						Facts(ContractDetailProtection.Normal, null, HasProtectedValue, null, IsCreating) with { HasKey = HasKey }));
				}
			}
		}
	}

	/// <summary>Marks an encrypted value the phone can read as readable, while creating and after.</summary>
	[TestMethod]
	public void Test_03_KindOf_EncryptedWithValue_Readable()
	{
		foreach (bool HasProtectedValue in both)
		{
			foreach (bool HasKey in both)
			{
				foreach (bool IsCreating in both)
				{
					Assert.AreEqual(ContractDetailMarkKind.EncryptedValue, ContractDetailMarkRules.KindOf(
						Facts(ContractDetailProtection.Encrypted, "1 500", HasProtectedValue, null, IsCreating) with { HasKey = HasKey }));
				}
			}
		}
	}

	/// <summary>Hides an encrypted value only when the contract holds one and the phone has no key. With the key, an empty
	/// one is a blank, since every encrypted value is encrypted, an empty one too. While creating, any is a blank.</summary>
	[TestMethod]
	public void Test_04_KindOf_EncryptedWithoutValue_HiddenOnlyWithoutKey()
	{
		foreach (bool HasProtectedValue in both)
		{
			foreach (bool HasKey in both)
			{
				foreach (bool IsCreating in both)
				{
					ContractDetailMarkKind Expected = !IsCreating && HasProtectedValue && !HasKey
						? ContractDetailMarkKind.EncryptedHidden
						: ContractDetailMarkKind.Missing;

					Assert.AreEqual(Expected, ContractDetailMarkRules.KindOf(
						Facts(ContractDetailProtection.Encrypted, null, HasProtectedValue, null, IsCreating) with { HasKey = HasKey }),
						$"Held: {HasProtectedValue}, key: {HasKey}, creating: {IsCreating}");
				}
			}
		}
	}

	/// <summary>Says a value that isn't saved is not saved once the contract exists, whether the phone still has it or not.</summary>
	[TestMethod]
	public void Test_05_KindOf_TransientAfterCreation_NotSaved()
	{
		foreach (bool HasProtectedValue in both)
		{
			foreach (bool HasKey in both)
			{
				Assert.AreEqual(ContractDetailMarkKind.TransientNotSaved, ContractDetailMarkRules.KindOf(
					Facts(ContractDetailProtection.Transient, "4412", HasProtectedValue, null, false) with { HasKey = HasKey }));
				Assert.AreEqual(ContractDetailMarkKind.TransientNotSaved, ContractDetailMarkRules.KindOf(
					Facts(ContractDetailProtection.Transient, null, HasProtectedValue, null, false) with { HasKey = HasKey }));
			}
		}
	}

	/// <summary>Shows a value that isn't saved while the contract is created, and a blank while nobody filled it in.</summary>
	[TestMethod]
	public void Test_06_KindOf_TransientWhileCreating_ValueOrBlank()
	{
		foreach (bool HasProtectedValue in both)
		{
			foreach (bool HasKey in both)
			{
				Assert.AreEqual(ContractDetailMarkKind.TransientValue, ContractDetailMarkRules.KindOf(
					Facts(ContractDetailProtection.Transient, "4412", HasProtectedValue, null, true) with { HasKey = HasKey }));
				Assert.AreEqual(ContractDetailMarkKind.Missing, ContractDetailMarkRules.KindOf(
					Facts(ContractDetailProtection.Transient, null, HasProtectedValue, null, true) with { HasKey = HasKey }));
			}
		}
	}

	/// <summary>Counts an empty value as no value.</summary>
	[TestMethod]
	public void Test_07_KindOf_EmptyValue_NoValue()
	{
		Assert.AreEqual(ContractDetailMarkKind.Missing,
			ContractDetailMarkRules.KindOf(Facts(ContractDetailProtection.Encrypted, string.Empty, false, null, true)));
		Assert.AreEqual(ContractDetailMarkKind.RoleUnsigned,
			ContractDetailMarkRules.KindOf(Facts(ContractDetailProtection.Normal, string.Empty, false, "Buyer", false)));
	}

	/// <summary>Shows a readable encrypted value, says it is encrypted, and titles its sheet with the label and the value.
	/// The sheet's sentence is the reader's once the contract exists.</summary>
	[TestMethod]
	public void Test_08_Choose_EncryptedValue_Texts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Encrypted, "1 500", true, null, false) with { HasKey = true }, wording);

		Assert.AreEqual(ContractDetailMarkKind.EncryptedValue, Mark.Kind);
		Assert.AreEqual("Price", Mark.Name);
		Assert.AreEqual("1 500", Mark.Text);
		Assert.AreEqual("Price, encrypted", Mark.SpokenText);
		Assert.AreEqual("Price: 1 500", Mark.SheetTitle);
		Assert.AreEqual("Only people in the contract see this", Mark.SheetState);
		Assert.AreEqual(wording.EncryptedNoteReader, Mark.SheetNote);
	}

	/// <summary>Tells the person creating the contract that the people they invite get the key.</summary>
	[TestMethod]
	public void Test_08a_Choose_EncryptedValueWhileCreating_CreatorNote()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Encrypted, "1 500", false, null, true), wording);

		Assert.AreEqual(wording.EncryptedNote, Mark.SheetNote);
	}

	/// <summary>Shows "Hidden" in place of an encrypted value without the key, and says so with the label.</summary>
	[TestMethod]
	public void Test_09_Choose_EncryptedHidden_Texts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Encrypted, null, true, null, false), wording);

		Assert.AreEqual(ContractDetailMarkKind.EncryptedHidden, Mark.Kind);
		Assert.AreEqual("Hidden", Mark.Text);
		Assert.AreEqual("Price, hidden from you", Mark.SpokenText);
		Assert.AreEqual("Price", Mark.SheetTitle);
		Assert.AreEqual("Hidden from you", Mark.SheetState);
		Assert.AreEqual(wording.EncryptedNoteReader, Mark.SheetNote);
	}

	/// <summary>Shows a value that isn't saved while creating, says it isn't saved, and titles its sheet with the label and
	/// the value.</summary>
	[TestMethod]
	public void Test_10_Choose_TransientValue_Texts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Transient, "4412", false, null, true) with { Label = "Door code" }, wording);

		Assert.AreEqual(ContractDetailMarkKind.TransientValue, Mark.Kind);
		Assert.AreEqual("4412", Mark.Text);
		Assert.AreEqual("Door code, not saved in the contract", Mark.SpokenText);
		Assert.AreEqual("Door code: 4412", Mark.SheetTitle);
		Assert.AreEqual("Not saved in the contract", Mark.SheetState);
		Assert.AreEqual(wording.TransientNote, Mark.SheetNote);
	}

	/// <summary>Shows "Not saved" in place of a value that wasn't saved, and says so with the label.</summary>
	[TestMethod]
	public void Test_11_Choose_TransientNotSaved_Texts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Transient, null, true, null, false) with { Label = "Door code" }, wording);

		Assert.AreEqual(ContractDetailMarkKind.TransientNotSaved, Mark.Kind);
		Assert.AreEqual("Not saved", Mark.Text);
		Assert.AreEqual("Door code, not saved in the contract", Mark.SpokenText);
		Assert.AreEqual("Door code", Mark.SheetTitle);
		Assert.AreEqual("Not saved in the contract", Mark.SheetState);
		Assert.AreEqual(wording.TransientNote, Mark.SheetNote);
	}

	/// <summary>Shows what a value from an ID will be before its signer signs, where it comes from, and when it is added.</summary>
	[TestMethod]
	public void Test_12_Choose_RoleUnsigned_Texts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Normal, null, false, "Seller", true) with { Label = "Seller's name" }, wording);

		Assert.AreEqual(ContractDetailMarkKind.RoleUnsigned, Mark.Kind);
		Assert.AreEqual("Seller's name", Mark.Text);
		Assert.AreEqual("Seller's name, from their ID when they sign", Mark.SpokenText);
		Assert.AreEqual("Seller's name", Mark.SheetTitle);
		Assert.AreEqual("When Seller signs", Mark.SheetState);
		Assert.AreEqual("It comes from Seller's ID when they sign.", Mark.SheetNote);
	}

	/// <summary>Shows a value from an ID once its signer signed, and where it came from.</summary>
	[TestMethod]
	public void Test_13_Choose_RoleSigned_Texts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Encrypted, "Elin Berg", false, "Seller", false) with { Label = "Seller's name" }, wording);

		Assert.AreEqual(ContractDetailMarkKind.RoleSigned, Mark.Kind);
		Assert.AreEqual("Elin Berg", Mark.Text);
		Assert.AreEqual("Seller's name, from their ID when they sign", Mark.SpokenText);
		Assert.AreEqual("Seller's name: Elin Berg", Mark.SheetTitle);
		Assert.AreEqual("From Seller's ID", Mark.SheetState);
		Assert.AreEqual("It comes from Seller's ID when they sign.", Mark.SheetNote);
	}

	/// <summary>Gives a plain value and a blank no mark: the value and the label show as they do today.</summary>
	[TestMethod]
	public void Test_14_Choose_PlainAndMissing_NotMarked()
	{
		ContractDetailMark Plain = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Normal, "1 500", false, null, false), wording);
		ContractDetailMark Missing = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Normal, null, false, null, false), wording);

		Assert.IsFalse(Plain.IsMarked);
		Assert.AreEqual("1 500", Plain.Text);
		Assert.IsFalse(Missing.IsMarked);
		Assert.AreEqual("Price", Missing.Text);
	}

	/// <summary>Marks every detail but a plain value and a blank, and shows the value itself only where the mark is the
	/// value: a readable encrypted value, a value that isn't saved while creating, and a signed value from an ID. The others
	/// show a word or a label in its place.</summary>
	[TestMethod]
	public void Test_15_Choose_MarksAndShownText_EachDetail()
	{
		(ContractDetailFacts Facts, bool Marked, string Shown)[] Cases =
		[
			(Facts(ContractDetailProtection.Normal, "1 500", false, null, false), false, "1 500"),
			(Facts(ContractDetailProtection.Normal, null, false, null, false), false, "Price"),
			(Facts(ContractDetailProtection.Encrypted, "1 500", true, null, false) with { HasKey = true }, true, "1 500"),
			(Facts(ContractDetailProtection.Encrypted, null, true, null, false), true, "Hidden"),
			(Facts(ContractDetailProtection.Transient, "4412", false, null, true), true, "4412"),
			(Facts(ContractDetailProtection.Transient, null, true, null, false), true, "Not saved"),
			(Facts(ContractDetailProtection.Normal, null, false, "Seller", false), true, "Price"),
			(Facts(ContractDetailProtection.Normal, "Elin Berg", false, "Seller", false), true, "Elin Berg")
		];

		foreach ((ContractDetailFacts Facts, bool Marked, string Shown) Case in Cases)
		{
			ContractDetailMark Mark = ContractDetailMarkRules.Choose(Case.Facts, wording);

			Assert.AreEqual(Case.Marked, Mark.IsMarked, Mark.Kind.ToString());
			Assert.AreEqual(Case.Shown, Mark.Text, Mark.Kind.ToString());
			Assert.AreEqual(Case.Marked && Case.Facts.HasValue, Mark.ShowsValue, Mark.Kind.ToString());
		}
	}

	/// <summary>Names the derived and common properties of an ID with the app's own texts, whatever their case.</summary>
	[TestMethod]
	public void Test_16_PropertyLabelKey_KnownProperties()
	{
		Assert.AreEqual("Name", ContractDetailMarkRules.PropertyLabelKey("FULLNAME"));
		Assert.AreEqual("Name", ContractDetailMarkRules.PropertyLabelKey(" fullname "));
		Assert.AreEqual("Address", ContractDetailMarkRules.PropertyLabelKey("FULLADDR"));
		Assert.AreEqual("OrgAddress", ContractDetailMarkRules.PropertyLabelKey("FULLORGADDR"));
		Assert.AreEqual("FirstName", ContractDetailMarkRules.PropertyLabelKey("FIRST"));
		Assert.AreEqual("MiddleNames", ContractDetailMarkRules.PropertyLabelKey("MIDDLE"));
		Assert.AreEqual("LastNames", ContractDetailMarkRules.PropertyLabelKey("LAST"));
		Assert.AreEqual("PersonalNumber", ContractDetailMarkRules.PropertyLabelKey("PNR"));
		Assert.AreEqual("Address", ContractDetailMarkRules.PropertyLabelKey("ADDR"));
		Assert.AreEqual("Country", ContractDetailMarkRules.PropertyLabelKey("COUNTRY"));
		Assert.AreEqual("EMail", ContractDetailMarkRules.PropertyLabelKey("EMAIL"));
		Assert.AreEqual("OrgName", ContractDetailMarkRules.PropertyLabelKey("ORGNAME"));
		Assert.AreEqual("OrgNumber", ContractDetailMarkRules.PropertyLabelKey("ORGNR"));
	}

	/// <summary>Has no text of its own for a property the app doesn't know, or for none.</summary>
	[TestMethod]
	public void Test_17_PropertyLabelKey_Unknown_Null()
	{
		Assert.IsNull(ContractDetailMarkRules.PropertyLabelKey("SHOESIZE"));
		Assert.IsNull(ContractDetailMarkRules.PropertyLabelKey(string.Empty));
		Assert.IsNull(ContractDetailMarkRules.PropertyLabelKey(null));
	}

	/// <summary>Gives capitalised words a small first letter, and keeps words with other capitals.</summary>
	[TestMethod]
	public void Test_18_SentenceCase_LowersCapitalisedWords()
	{
		CultureInfo English = CultureInfo.GetCultureInfo("en");

		Assert.AreEqual("name", ContractDetailMarkRules.SentenceCase("Name", English));
		Assert.AreEqual("zip or postal code", ContractDetailMarkRules.SentenceCase("Zip or Postal Code", English));
		Assert.AreEqual("address (row 2)", ContractDetailMarkRules.SentenceCase("Address (row 2)", English));
		Assert.AreEqual("last name(s)", ContractDetailMarkRules.SentenceCase("Last name(s)", English));
		Assert.AreEqual("E-Mail", ContractDetailMarkRules.SentenceCase("E-Mail", English));
		Assert.AreEqual("organizational ID", ContractDetailMarkRules.SentenceCase("Organizational ID", English));
		Assert.AreEqual(string.Empty, ContractDetailMarkRules.SentenceCase(string.Empty, English));
	}

	/// <summary>Keeps the capitals of a label in a language that writes nouns with a capital letter.</summary>
	[TestMethod]
	public void Test_19_SentenceCase_German_KeepsCapitals()
	{
		Assert.AreEqual("Name", ContractDetailMarkRules.SentenceCase("Name", CultureInfo.GetCultureInfo("de")));
		Assert.AreEqual("Postleitzahl", ContractDetailMarkRules.SentenceCase("Postleitzahl", CultureInfo.GetCultureInfo("de-DE")));
	}

	/// <summary>Takes a value from the user's own ID only when the user signs in the role, as its first signer.</summary>
	[TestMethod]
	public void Test_20_IsFromOwnId_FirstSignerOfOwnRole()
	{
		Assert.IsTrue(ContractDetailMarkRules.IsFromOwnId(true, 1));
		Assert.IsFalse(ContractDetailMarkRules.IsFromOwnId(true, 2));
		Assert.IsFalse(ContractDetailMarkRules.IsFromOwnId(false, 1));
		Assert.IsFalse(ContractDetailMarkRules.IsFromOwnId(false, 2));
	}

	/// <summary>Warns only when the user's own ID lacks a detail the role requires.</summary>
	[TestMethod]
	public void Test_21_WarnsMissing_OnlyOwnRequiredMissing()
	{
		foreach (bool IsFromOwnId in both)
		{
			foreach (bool Required in both)
			{
				foreach (bool IdHasDetail in both)
				{
					Assert.AreEqual(IsFromOwnId && Required && !IdHasDetail,
						ContractDetailMarkRules.WarnsMissing(IsFromOwnId, Required, IdHasDetail));
				}
			}
		}
	}

	/// <summary>Marks a normal place that has a value as a place, whatever the key and the step, and leaves one nobody filled
	/// in as a blank.</summary>
	[TestMethod]
	public void Test_22_KindOf_NormalPlace_GeoOrBlank()
	{
		foreach (bool HasProtectedValue in both)
		{
			foreach (bool HasKey in both)
			{
				foreach (bool IsCreating in both)
				{
					Assert.AreEqual(ContractDetailMarkKind.Geo, ContractDetailMarkRules.KindOf(
						Place(ContractDetailProtection.Normal, "59.3326, 18.0649", HasProtectedValue, IsCreating) with { HasKey = HasKey }));
					Assert.AreEqual(ContractDetailMarkKind.Missing, ContractDetailMarkRules.KindOf(
						Place(ContractDetailProtection.Normal, null, HasProtectedValue, IsCreating) with { HasKey = HasKey }));
				}
			}
		}
	}

	/// <summary>Keeps the mark of its protection on an encrypted place and on a place that isn't saved, so it never opens a
	/// map from the contract's text.</summary>
	[TestMethod]
	public void Test_23_KindOf_ProtectedPlace_KeepsProtectionMark()
	{
		foreach (bool IsCreating in both)
		{
			Assert.AreEqual(ContractDetailMarkKind.EncryptedValue, ContractDetailMarkRules.KindOf(
				Place(ContractDetailProtection.Encrypted, "59.3326, 18.0649", true, IsCreating) with { HasKey = true }));
		}

		Assert.AreEqual(ContractDetailMarkKind.EncryptedHidden, ContractDetailMarkRules.KindOf(
			Place(ContractDetailProtection.Encrypted, null, true, false)));
		Assert.AreEqual(ContractDetailMarkKind.TransientValue, ContractDetailMarkRules.KindOf(
			Place(ContractDetailProtection.Transient, "59.3326, 18.0649", false, true)));
		Assert.AreEqual(ContractDetailMarkKind.TransientNotSaved, ContractDetailMarkRules.KindOf(
			Place(ContractDetailProtection.Transient, "59.3326, 18.0649", true, false)));
	}

	/// <summary>Shows a place as the text writes it, says the label, the coordinates and that it opens a map, and titles its
	/// map with the label and the coordinates the map reads back.</summary>
	[TestMethod]
	public void Test_24_Choose_Geo_Texts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Place(ContractDetailProtection.Normal, "59° 19' 57.36\" N 18° 3' 53.64\" E", false, false), wording);

		Assert.AreEqual(ContractDetailMarkKind.Geo, Mark.Kind);
		Assert.IsTrue(Mark.IsMarked);
		Assert.AreEqual("Place", Mark.Name);
		Assert.AreEqual("59° 19' 57.36\" N 18° 3' 53.64\" E", Mark.Text);
		Assert.AreEqual("Pick-up place, 59.3326, 18.0649, open map", Mark.SpokenText);
		Assert.AreEqual("Pick-up place", Mark.SheetTitle);
		Assert.AreEqual("59.3326, 18.0649", Mark.SheetState);
		Assert.AreEqual(string.Empty, Mark.SheetNote);

		Assert.IsTrue(ContractGeoText.TryParseCoordinates(Mark.SheetState, out double Latitude, out double Longitude));
		Assert.AreEqual(59.3326, Latitude, 1e-9);
		Assert.AreEqual(18.0649, Longitude, 1e-9);
	}

	/// <summary>Gives a value that isn't a place no map, as before places were marked.</summary>
	[TestMethod]
	public void Test_25_KindOf_NotPlace_Plain()
	{
		Assert.AreEqual(ContractDetailMarkKind.Plain, ContractDetailMarkRules.KindOf(
			Facts(ContractDetailProtection.Normal, "59.3326, 18.0649", false, null, false)));
	}

	/// <summary>Lets a detail be marked only when it comes from an ID, is protected or is a place, so other details skip the
	/// work of finding out how they are shown.</summary>
	[TestMethod]
	public void Test_26_CanBeMarked_RoleProtectedOrPlace()
	{
		foreach (bool IsRoleReference in both)
		{
			foreach (ContractDetailProtection Protection in protections)
			{
				foreach (bool IsPlace in both)
				{
					bool Expected = IsRoleReference || Protection != ContractDetailProtection.Normal || IsPlace;
					Assert.AreEqual(Expected, ContractDetailMarkRules.CanBeMarked(IsRoleReference, Protection, IsPlace),
						$"Role: {IsRoleReference}, protection: {Protection}, place: {IsPlace}");
				}
			}
		}
	}

	/// <summary>Marks a file from a signer's ID as a file once its signer signed, and as any value from an ID before.</summary>
	[TestMethod]
	public void Test_27_KindOf_RoleFile_SignedFile()
	{
		ContractDetailFacts Signed = Facts(ContractDetailProtection.Normal, "Seller's photo of face", false, "Seller", false) with
		{
			IsFile = true,
			IsImageFile = true
		};
		ContractDetailFacts Unsigned = Signed with { Value = null };

		Assert.AreEqual(ContractDetailMarkKind.RoleFile, ContractDetailMarkRules.KindOf(Signed));
		Assert.AreEqual(ContractDetailMarkKind.RoleUnsigned, ContractDetailMarkRules.KindOf(Unsigned));
	}

	/// <summary>Shows what a photo from an ID is in place of the photo, and says that a tap opens it.</summary>
	[TestMethod]
	public void Test_28_Choose_RoleFile_ImageTexts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Normal, "Photo of face", false, "Seller", false) with
			{
				Label = "Seller's photo of face",
				IsFile = true,
				IsImageFile = true,
				FileType = "JPG"
			}, wording);

		Assert.AreEqual(ContractDetailMarkKind.RoleFile, Mark.Kind);
		Assert.IsTrue(Mark.IsMarked);
		Assert.IsFalse(Mark.ShowsValue);
		Assert.AreEqual("Seller's photo of face", Mark.Text);
		Assert.AreEqual("Seller's photo of face, opens the photo", Mark.SpokenText);
		Assert.AreEqual("Seller's photo of face", Mark.SheetTitle);
		Assert.AreEqual("From Seller's ID", Mark.SheetState);
	}

	/// <summary>Says the type of a file from an ID that isn't a photo, and that it opens in another app.</summary>
	[TestMethod]
	public void Test_29_Choose_RoleFile_OtherFileTexts()
	{
		ContractDetailMark Mark = ContractDetailMarkRules.Choose(
			Facts(ContractDetailProtection.Normal, "Article of association", false, "Club", false) with
			{
				Label = "Club's article of association",
				IsFile = true,
				FileType = "PDF"
			}, wording);

		Assert.AreEqual(ContractDetailMarkKind.RoleFile, Mark.Kind);
		Assert.AreEqual("Club's article of association", Mark.Text);
		Assert.AreEqual("Club's article of association, PDF, opens in another app", Mark.SpokenText);
	}

	/// <summary>Names the files of an ID with the app's own texts, by the role parameter's property.</summary>
	[TestMethod]
	public void Test_30_PropertyLabelKey_IdFiles()
	{
		Assert.AreEqual("Attachment_ProfilePhoto", ContractDetailMarkRules.PropertyLabelKey("ProfilePhoto"));
		Assert.AreEqual("Attachment_Passport", ContractDetailMarkRules.PropertyLabelKey("passport"));
		Assert.AreEqual("Attachment_DriverLicenseFront", ContractDetailMarkRules.PropertyLabelKey("DriverLicenseFront"));
		Assert.AreEqual("Attachment_DriverLicenseBack", ContractDetailMarkRules.PropertyLabelKey("DriverLicenseBack"));
		Assert.AreEqual("Attachment_ArticleOfAssociation", ContractDetailMarkRules.PropertyLabelKey("ORGAOA"));
	}

	private static ContractDetailFacts Place(ContractDetailProtection Protection, string? Value, bool HasProtectedValue,
		bool IsCreating)
	{
		return new ContractDetailFacts
		{
			Name = "Place",
			Label = "Pick-up place",
			Protection = Protection,
			Value = Value,
			HasProtectedValue = HasProtectedValue,
			IsCreating = IsCreating,
			Place = Value is null ? null : (59.3326, 18.0649)
		};
	}

	private static ContractDetailFacts Facts(ContractDetailProtection Protection, string? Value, bool HasProtectedValue, string? Role,
		bool IsCreating)
	{
		return new ContractDetailFacts
		{
			Name = "Price",
			Label = "Price",
			Protection = Protection,
			Value = Value,
			HasProtectedValue = HasProtectedValue,
			Role = Role,
			IsCreating = IsCreating
		};
	}
}
