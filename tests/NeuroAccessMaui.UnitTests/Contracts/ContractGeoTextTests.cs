using System.Globalization;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks how the coordinates of a place in a contract are written, read back and linked, the same in every
/// language.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractGeoTextTests
{
	/// <summary>Writes latitude first, with a full stop for decimals, up to six decimals and no zeros at the end.</summary>
	[TestMethod]
	public void Test_01_FormatCoordinates_InvariantDegrees()
	{
		Assert.AreEqual("59.3326, 18.0649", ContractGeoText.FormatCoordinates(59.3326, 18.0649));
		Assert.AreEqual("-33.8688, 151.2093", ContractGeoText.FormatCoordinates(-33.8688, 151.2093));
		Assert.AreEqual("59.332612, 18.064899", ContractGeoText.FormatCoordinates(59.33261234, 18.06489876));
		Assert.AreEqual("40, -74", ContractGeoText.FormatCoordinates(40, -74));
	}

	/// <summary>Writes a coordinate that rounds to zero as "0", never "-0".</summary>
	[TestMethod]
	public void Test_02_FormatCoordinates_NoNegativeZero()
	{
		Assert.AreEqual("0, 0", ContractGeoText.FormatCoordinates(-0.0000001, -0.0));
	}

	/// <summary>Writes the same coordinates in a language that writes decimals with a comma.</summary>
	[TestMethod]
	public void Test_03_FormatCoordinates_SameInEveryLanguage()
	{
		CultureInfo Before = CultureInfo.CurrentCulture;

		try
		{
			CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
			Assert.AreEqual("59.3326, 18.0649", ContractGeoText.FormatCoordinates(59.3326, 18.0649));
			Assert.AreEqual("https://www.openstreetmap.org/?mlat=59.3326&mlon=18.0649#map=16/59.3326/18.0649",
				ContractGeoText.OpenStreetMapLink(59.3326, 18.0649));
		}
		finally
		{
			CultureInfo.CurrentCulture = Before;
		}
	}

	/// <summary>Reads back what it writes, with or without the space after the comma.</summary>
	[TestMethod]
	public void Test_04_TryParseCoordinates_ReadsWritten()
	{
		(double Latitude, double Longitude)[] Places = [(59.3326, 18.0649), (-33.8688, 151.2093), (0, 0), (90, -180)];

		foreach ((double Latitude, double Longitude) Place in Places)
		{
			string Text = ContractGeoText.FormatCoordinates(Place.Latitude, Place.Longitude);

			Assert.IsTrue(ContractGeoText.TryParseCoordinates(Text, out double Latitude, out double Longitude), Text);
			Assert.AreEqual(Place.Latitude, Latitude, 1e-9, Text);
			Assert.AreEqual(Place.Longitude, Longitude, 1e-9, Text);
		}

		Assert.IsTrue(ContractGeoText.TryParseCoordinates("59.3326,18.0649", out double Lat, out double Lon));
		Assert.AreEqual(59.3326, Lat, 1e-9);
		Assert.AreEqual(18.0649, Lon, 1e-9);
	}

	/// <summary>Reads nothing from text that isn't two coordinates within their ranges, such as decimals written with a
	/// comma.</summary>
	[TestMethod]
	public void Test_05_TryParseCoordinates_RejectsOtherText()
	{
		string?[] Texts = [null, string.Empty, " ", "59.3326", "59,3326, 18,0649", "north, east", "91, 0", "0, 181",
			"1, 2, 3", "Hidden"];

		foreach (string? Text in Texts)
			Assert.IsFalse(ContractGeoText.TryParseCoordinates(Text, out _, out _), Text ?? "null");
	}

	/// <summary>Links to the place on OpenStreetMap, with a marker on it.</summary>
	[TestMethod]
	public void Test_06_OpenStreetMapLink_MarksPlace()
	{
		Assert.AreEqual("https://www.openstreetmap.org/?mlat=-33.8688&mlon=151.2093#map=16/-33.8688/151.2093",
			ContractGeoText.OpenStreetMapLink(-33.8688, 151.2093));
	}
}
