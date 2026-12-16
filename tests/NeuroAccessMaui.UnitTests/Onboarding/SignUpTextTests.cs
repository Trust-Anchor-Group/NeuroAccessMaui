using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks how the line under the code entry is split around where the code went, and how a phone number is written.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignUpTextTests
{
	/// <summary>Splits a line around its placeholder, so the value can be shown in bold.</summary>
	[TestMethod]
	public void Test_01_SplitAroundPlaceholder()
	{
		(string Before, string After) = SignUpText.SplitAroundPlaceholder("We sent a code to {0}.");

		Assert.AreEqual("We sent a code to ", Before);
		Assert.AreEqual(".", After);
	}

	/// <summary>Keeps a line without a placeholder whole, and an empty line empty.</summary>
	[TestMethod]
	public void Test_02_SplitAroundPlaceholder_NoPlaceholder()
	{
		Assert.AreEqual(("No value here", string.Empty), SignUpText.SplitAroundPlaceholder("No value here"));
		Assert.AreEqual((string.Empty, string.Empty), SignUpText.SplitAroundPlaceholder(null));
	}

	/// <summary>Writes the country's dialling code apart from the rest of the number.</summary>
	[TestMethod]
	public void Test_03_GroupPhoneNumber_DialCodeApart()
	{
		Assert.AreEqual("+46 701234567", SignUpText.GroupPhoneNumber("+46701234567", "46"));
		Assert.AreEqual("+1 5551234", SignUpText.GroupPhoneNumber("+15551234", "1"));
	}

	/// <summary>Keeps a number as it is when it doesn't start with the dialling code, or there is none.</summary>
	[TestMethod]
	public void Test_04_GroupPhoneNumber_Unchanged()
	{
		Assert.AreEqual("+46701234567", SignUpText.GroupPhoneNumber("+46701234567", "1"));
		Assert.AreEqual("+46701234567", SignUpText.GroupPhoneNumber("+46701234567", string.Empty));
		Assert.AreEqual(string.Empty, SignUpText.GroupPhoneNumber(null, "46"));
	}
}
