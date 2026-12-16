using NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature;

namespace NeuroAccessMaui.UnitTests.Signatures;

/// <summary>Checks how the names a signature request wants are kept with a stored request, so it lists the same when opened
/// again from Needs you, and that anything unreadable lists the whole ID rather than less.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PetitionHintsTests
{
	/// <summary>Names come back as they went in, in order and with case; an empty list stays empty.</summary>
	[TestMethod]
	public void Test_01_EncodeDecode_RoundTrip()
	{
		string? Text = PetitionHints.Encode(["FIRST", "middle", "LAST"]);
		Assert.IsNotNull(Text);

		string[]? Names = PetitionHints.Decode(Text);
		Assert.IsNotNull(Names);
		CollectionAssert.AreEqual(new[] { "FIRST", "middle", "LAST" }, Names);

		string? Empty = PetitionHints.Encode([]);
		Assert.IsNotNull(Empty);

		string[]? None = PetitionHints.Decode(Empty);
		Assert.IsNotNull(None);
		Assert.AreEqual(0, None.Length);
	}

	/// <summary>A request that named nothing stores nothing, and reads back as naming nothing.</summary>
	[TestMethod]
	public void Test_02_Encode_Null()
	{
		Assert.IsNull(PetitionHints.Encode(null));
		Assert.IsNull(PetitionHints.Decode(null));
		Assert.IsNull(PetitionHints.Decode("  "));
	}

	/// <summary>Text that can't be read counts as naming nothing, so the whole ID is listed; missing names are left out.</summary>
	[TestMethod]
	public void Test_03_Decode_Unreadable()
	{
		Assert.IsNull(PetitionHints.Decode("FIRST,LAST"));
		Assert.IsNull(PetitionHints.Decode("{\"a\":1}"));
		Assert.IsNull(PetitionHints.Decode("null"));

		string[]? Names = PetitionHints.Decode("[\"FIRST\",null]");
		Assert.IsNotNull(Names);
		CollectionAssert.AreEqual(new[] { "FIRST" }, Names);

		string? Text = PetitionHints.Encode(["FIRST", null]);
		Assert.IsNotNull(Text);

		string[]? Kept = PetitionHints.Decode(Text);
		Assert.IsNotNull(Kept);
		CollectionAssert.AreEqual(new[] { "FIRST" }, Kept);
	}
}
