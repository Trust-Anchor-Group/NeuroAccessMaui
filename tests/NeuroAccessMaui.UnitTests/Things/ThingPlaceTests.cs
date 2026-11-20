using NeuroAccessMaui.UI.Pages.Things;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks where a thing is said to be, from its own tags.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingPlaceTests
{
	/// <summary>Writes the address in two lines, and a short line of room and street for under the name.</summary>
	[TestMethod]
	public void Test_01_FullAddress_Lines()
	{
		ThingPlace Place = ThingPlace.From(Tags(
			("STREET", "Storgatan"), ("STREETNR", "4"), ("BLD", "B"), ("APT", "Floor 3"), ("ROOM", "Living room"),
			("CITY", "Stockholm"), ("COUNTRY", "Sweden")));

		Assert.AreEqual("Storgatan 4, B, Floor 3, Living room", Place.AddressLine);
		Assert.AreEqual("Stockholm, Sweden", Place.AreaLine);
		Assert.AreEqual("Living room, Storgatan 4", Place.ShortLine);
		Assert.IsTrue(Place.HasPlace);
		Assert.IsFalse(Place.HasPosition);
	}

	/// <summary>Reads a position written with the invariant culture, and shows it on a map.</summary>
	[TestMethod]
	public void Test_02_Position_Read()
	{
		ThingPlace Place = ThingPlace.From(Tags(("LAT", "59.3293"), ("LON", "18.0686")));

		Assert.IsTrue(Place.HasPosition);
		Assert.AreEqual(59.3293, Place.Latitude!.Value, 1e-9);
		Assert.AreEqual(18.0686, Place.Longitude!.Value, 1e-9);
		Assert.IsTrue(Place.HasPlace);
		Assert.AreEqual(string.Empty, Place.AddressLine);
	}

	/// <summary>Shows no map for a position that is incomplete, out of range or not a number.</summary>
	[TestMethod]
	public void Test_03_BadPosition_NoMap()
	{
		Assert.IsFalse(ThingPlace.From(Tags(("LAT", "59.3"))).HasPosition, "No longitude.");
		Assert.IsFalse(ThingPlace.From(Tags(("LAT", "91"), ("LON", "18"))).HasPosition, "Latitude out of range.");
		Assert.IsFalse(ThingPlace.From(Tags(("LAT", "59,3"), ("LON", "18,0"))).HasPosition, "Not the invariant culture.");
		Assert.IsFalse(ThingPlace.From(Tags(("LAT", "NaN"), ("LON", "18"))).HasPosition, "Not a number.");
	}

	/// <summary>Says nothing when the tags say nothing about where the thing is.</summary>
	[TestMethod]
	public void Test_04_NoPlaceTags_NoPlace()
	{
		ThingPlace Place = ThingPlace.From(Tags(("MAN", "example.com"), ("SN", "123"), ("ROOM", " ")));

		Assert.IsFalse(Place.HasPlace);
		Assert.AreEqual(string.Empty, Place.ShortLine);
	}

	/// <summary>Falls back to the building and city for the short line when there is no room or street.</summary>
	[TestMethod]
	public void Test_05_ShortLine_FallsBack()
	{
		ThingPlace Place = ThingPlace.From(Tags(("bld", "Main hall"), ("city", "Lund")));

		Assert.AreEqual("Main hall, Lund", Place.ShortLine);
	}

	/// <summary>Tells the place tags apart, ignoring case, so the details card leaves them out.</summary>
	[TestMethod]
	public void Test_06_IsPlaceTag()
	{
		Assert.IsTrue(ThingPlace.IsPlaceTag("LAT"));
		Assert.IsTrue(ThingPlace.IsPlaceTag("street"));
		Assert.IsFalse(ThingPlace.IsPlaceTag("MAN"));
		Assert.IsFalse(ThingPlace.IsPlaceTag("KEY"));
	}

	private static IEnumerable<KeyValuePair<string, string>> Tags(params (string Name, string Value)[] Values)
	{
		return Values.Select(Tag => new KeyValuePair<string, string>(Tag.Name, Tag.Value));
	}
}
