using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks when the list of what someone gets with the user's ID must mention other details and files.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SharedDetailRulesTests
{
	/// <summary>Needs no extra row when the ID holds only details the list names one by one.</summary>
	[TestMethod]
	public void Test_01_HasOtherDetails_NamedOnly_False()
	{
		Assert.IsFalse(SharedDetailRules.HasOtherDetails(["FIRST", "LAST", "PNR", "COUNTRY", "PHONE", "EMAIL", "JID", "DEVICE_ID"]));
	}

	/// <summary>Says other details are included when the ID holds a detail of another kind, such as an age check.</summary>
	[TestMethod]
	public void Test_02_HasOtherDetails_OtherKind_True()
	{
		Assert.IsTrue(SharedDetailRules.HasOtherDetails(["FIRST", "AGEABOVE"]));
		Assert.IsTrue(SharedDetailRules.HasOtherDetails(["CUSTOM_CLAIM"]));
	}

	/// <summary>Ignores empty names, and compares names without regard to case.</summary>
	[TestMethod]
	public void Test_03_HasOtherDetails_EmptyAndCase()
	{
		Assert.IsFalse(SharedDetailRules.HasOtherDetails([null, "", " ", "first", " Last "]));
		Assert.IsFalse(SharedDetailRules.HasOtherDetails([]));
	}

	/// <summary>Takes images as photos, and nothing else.</summary>
	[TestMethod]
	public void Test_04_IsPhoto()
	{
		Assert.IsTrue(SharedDetailRules.IsPhoto("image/jpeg"));
		Assert.IsTrue(SharedDetailRules.IsPhoto("Image/PNG"));
		Assert.IsFalse(SharedDetailRules.IsPhoto("application/pdf"));
		Assert.IsFalse(SharedDetailRules.IsPhoto(null));
	}

	/// <summary>Says files are included when the ID has an attached file that is not a photo, or of an unknown type.</summary>
	[TestMethod]
	public void Test_05_HasOtherFiles()
	{
		Assert.IsFalse(SharedDetailRules.HasOtherFiles(["image/jpeg", "image/png"]));
		Assert.IsFalse(SharedDetailRules.HasOtherFiles([]));
		Assert.IsTrue(SharedDetailRules.HasOtherFiles(["image/jpeg", "application/pdf"]));
		Assert.IsTrue(SharedDetailRules.HasOtherFiles([null]));
	}
}
