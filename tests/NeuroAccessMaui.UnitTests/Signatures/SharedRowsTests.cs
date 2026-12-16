using NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature;

namespace NeuroAccessMaui.UnitTests.Signatures;

/// <summary>Checks the lines of "They will get" on a signature request: the details and files a website's sign-in names,
/// matched exactly, or the whole ID for every other request, and for a website's ID that its server gets the whole ID.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SharedRowsTests
{
	private static readonly (string? Name, string? Value)[] idProperties =
	[
		("FIRST", "Elin"), ("MIDDLE", "Maria"), ("LAST", "Berg"), ("PNR", "19900604-0000"), ("BYEAR", "1990"),
		("ADDR", "Storgatan 4"), ("CITY", "Stockholm"), ("COUNTRY", "SE"), ("PHONE", "+46700000000"), ("EMAIL", ""),
		("SHOESIZE", "38"), ("JID", "elin@lab.tagroot.io")
	];

	private static readonly (string? FileName, string? ContentType)[] idFiles =
	[
		("ProfilePhoto.jpg", "image/jpeg"), ("Passport.pdf", "application/pdf")
	];

	/// <summary>The petition ID and content of a website's sign-in request: the ID is the content in Base64 for URLs.</summary>
	private const string signInId = "-_8BAg";
	private static readonly byte[] signInContent = [0xfb, 0xff, 0x01, 0x02];

	/// <summary>An ordinary request, whose ID is not its content.</summary>
	private const string plainId = "5d0c4c5e-6a9b-4d8e-9f5a-2b8d1c3e4f60";
	private static readonly byte[] plainContent = [0x01, 0x02, 0x03];

	/// <summary>With no names, the whole ID is listed as the other request pages list it, every file is listed, and the last
	/// line says the website's server gets the whole ID. Empty values and the app's own details are left out.</summary>
	[TestMethod]
	public void Test_01_Of_NullFilters_WholeId()
	{
		IReadOnlyList<SharedRow> Rows = SharedRows.Of(idProperties, idFiles, null, null, signInId, signInContent, Website());

		AssertKinds(Rows, SharedRowKind.Name, SharedRowKind.BirthDate, SharedRowKind.PersonalNumber, SharedRowKind.Address,
			SharedRowKind.PhoneAndEmail, SharedRowKind.OtherDetails, SharedRowKind.PhotoAndFiles, SharedRowKind.WholeId);

		CollectionAssert.AreEqual(new[] { "FIRST", "MIDDLE", "LAST" }, Rows[0].Names.ToArray());
		CollectionAssert.AreEqual(new[] { "ADDR", "CITY", "COUNTRY" }, Rows[3].Names.ToArray());
		CollectionAssert.AreEqual(new[] { "PHONE" }, Rows[4].Names.ToArray(), "An empty email is not shared.");
		CollectionAssert.AreEqual(new[] { "SHOESIZE" }, Rows[5].Names.ToArray(), "The chat address is left out, as today.");
		CollectionAssert.AreEqual(new[] { "ProfilePhoto", "Passport" }, Rows[6].Names.ToArray());
	}

	/// <summary>A website's sign-in that names properties lists exactly those details, grouped under the names the pages use,
	/// and still every file, since a request that names only properties gets every file.</summary>
	[TestMethod]
	public void Test_02_Of_NameFilter()
	{
		IReadOnlyList<SharedRow> Rows = SharedRows.Of(idProperties, idFiles, ["FIRST", "MIDDLE", "LAST"], null, signInId,
			signInContent, Website());

		AssertKinds(Rows, SharedRowKind.Name, SharedRowKind.PhotoAndFiles, SharedRowKind.WholeId);
		CollectionAssert.AreEqual(new[] { "FIRST", "MIDDLE", "LAST" }, Rows[0].Names.ToArray());
	}

	/// <summary>Names of fields the ID lacks, or holds empty, are left out; one the app has no name for is listed by the name
	/// the request used.</summary>
	[TestMethod]
	public void Test_03_Of_FilterNamesMissingField()
	{
		IReadOnlyList<SharedRow> Rows = SharedRows.Of(idProperties, [], ["LAST", "NATIONALITY", "EMAIL", "SHOESIZE", "JID"], null,
			signInId, signInContent, Website());

		AssertKinds(Rows, SharedRowKind.Name, SharedRowKind.AsRequested, SharedRowKind.AsRequested, SharedRowKind.WholeId);
		CollectionAssert.AreEqual(new[] { "LAST" }, Rows[0].Names.ToArray());
		Assert.AreEqual("SHOESIZE", Rows[1].Names[0]);
		Assert.AreEqual("JID", Rows[2].Names[0]);
	}

	/// <summary>A website's sign-in that names no properties and no files gets no details at all.</summary>
	[TestMethod]
	public void Test_04_Of_EmptyFilter()
	{
		IReadOnlyList<SharedRow> Rows = SharedRows.Of(idProperties, idFiles, [], [], signInId, signInContent, Website());

		AssertKinds(Rows, SharedRowKind.WholeId);
	}

	/// <summary>Names of files list only the files whose name without the extension they name, and the line says what kind
	/// of files they are; when none match, there is no line for files.</summary>
	[TestMethod]
	public void Test_05_Of_AttachmentFilter()
	{
		IReadOnlyList<SharedRow> Photo = SharedRows.Of([], idFiles, null, ["ProfilePhoto"], signInId, signInContent, Website());
		AssertKinds(Photo, SharedRowKind.Photo, SharedRowKind.WholeId);
		CollectionAssert.AreEqual(new[] { "ProfilePhoto" }, Photo[0].Names.ToArray());

		IReadOnlyList<SharedRow> Passport = SharedRows.Of([], idFiles, null, ["Passport", "Diploma"], signInId, signInContent,
			Website());
		AssertKinds(Passport, SharedRowKind.AttachedFiles, SharedRowKind.WholeId);

		IReadOnlyList<SharedRow> None = SharedRows.Of([], idFiles, null, ["Diploma", "ProfilePhoto.jpg"], signInId, signInContent,
			Website());
		AssertKinds(None, SharedRowKind.WholeId);

		IReadOnlyList<SharedRow> NoFiles = SharedRows.Of([], [], null, null, signInId, signInContent, Website());
		AssertKinds(NoFiles, SharedRowKind.WholeId);
	}

	/// <summary>Names match exactly, with case, as the server matches them.</summary>
	[TestMethod]
	public void Test_06_Of_ExactCase()
	{
		IReadOnlyList<SharedRow> Rows = SharedRows.Of(idProperties, idFiles, ["first", "Last", "PNR"], ["profilephoto"], signInId,
			signInContent, Website());

		AssertKinds(Rows, SharedRowKind.PersonalNumber, SharedRowKind.WholeId);
	}

	/// <summary>The last line names the domain the page shows for a website's ID, never the name in it. A person's request
	/// has no such line, the list above being the whole ID; nor has the request of an ID whose DOMAIN is not a valid host name,
	/// which is a person's.</summary>
	[TestMethod]
	public void Test_07_Of_WholeIdLine()
	{
		SharedRow Domain = SharedRows.Of([], [], null, null, signInId, signInContent, Website()).Last();
		Assert.AreEqual(SharedRowKind.WholeId, Domain.Kind);
		CollectionAssert.AreEqual(new[] { "lab.tagroot.io" }, Domain.Names.ToArray());

		IReadOnlyList<SharedRow> Person = SharedRows.Of(idProperties, idFiles, null, null, plainId, plainContent, Someone());
		Assert.IsFalse(Person.Any(Row => Row.Kind == SharedRowKind.WholeId));

		RequestorDomain Invalid = RequestorDomain.Of([("FIRST", "Peter"), ("DOMAIN", " lab.tagroot.io")]);
		IReadOnlyList<SharedRow> InvalidRows = SharedRows.Of(idProperties, idFiles, ["FIRST"], null, signInId, signInContent, Invalid);
		Assert.IsFalse(InvalidRows.Any(Row => Row.Kind == SharedRowKind.WholeId));
		Assert.IsTrue(InvalidRows.Any(Row => Row.Kind == SharedRowKind.OtherDetails), "The names are not followed: the whole ID.");
	}

	/// <summary>A person who sends names with a request still gets the whole ID with the signature, so the list ignores the
	/// names and lists the whole ID, also when the request has the form of a sign-in.</summary>
	[TestMethod]
	public void Test_08_Of_PersonNamesIgnored()
	{
		IReadOnlyList<SharedRow> Plain = SharedRows.Of(idProperties, idFiles, ["FIRST"], ["ProfilePhoto"], plainId, plainContent,
			Someone());
		AssertKinds(Plain, SharedRowKind.Name, SharedRowKind.BirthDate, SharedRowKind.PersonalNumber, SharedRowKind.Address,
			SharedRowKind.PhoneAndEmail, SharedRowKind.OtherDetails, SharedRowKind.PhotoAndFiles);

		IReadOnlyList<SharedRow> SignInShape = SharedRows.Of(idProperties, idFiles, ["FIRST"], ["ProfilePhoto"], signInId,
			signInContent, Someone());
		AssertKinds(SignInShape, SharedRowKind.Name, SharedRowKind.BirthDate, SharedRowKind.PersonalNumber, SharedRowKind.Address,
			SharedRowKind.PhoneAndEmail, SharedRowKind.OtherDetails, SharedRowKind.PhotoAndFiles);

		Assert.IsFalse(SharedRows.HonoursHints(Someone(), signInId, signInContent));
	}

	/// <summary>A website's request that is not a sign-in also lists the whole ID, whatever names it sends.</summary>
	[TestMethod]
	public void Test_09_Of_WebsiteNonSignInNamesIgnored()
	{
		IReadOnlyList<SharedRow> Rows = SharedRows.Of(idProperties, idFiles, ["FIRST"], ["ProfilePhoto"], plainId, plainContent,
			Website());

		AssertKinds(Rows, SharedRowKind.Name, SharedRowKind.BirthDate, SharedRowKind.PersonalNumber, SharedRowKind.Address,
			SharedRowKind.PhoneAndEmail, SharedRowKind.OtherDetails, SharedRowKind.PhotoAndFiles, SharedRowKind.WholeId);

		Assert.IsFalse(SharedRows.HonoursHints(Website(), plainId, plainContent));
		Assert.IsFalse(SharedRows.HonoursHints(Website(), signInId, null));
		Assert.IsFalse(SharedRows.HonoursHints(Website(), null, signInContent));
		Assert.IsTrue(SharedRows.HonoursHints(Website(), signInId, signInContent));
	}

	private static RequestorDomain Website()
	{
		return RequestorDomain.Of([("FIRST", "Peter"), ("LAST", "Waher"), ("DOMAIN", "Lab.TagRoot.io")]);
	}

	private static RequestorDomain Someone()
	{
		return RequestorDomain.Of([("FIRST", "Alice"), ("LAST", "Smith")]);
	}

	private static void AssertKinds(IReadOnlyList<SharedRow> Rows, params SharedRowKind[] Expected)
	{
		CollectionAssert.AreEqual(Expected, Rows.Select(Row => Row.Kind).ToArray(),
			string.Join(", ", Rows.Select(Row => Row.Kind)));
	}
}
