using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks when an ID that comes with a contact request is taken as the sender's, so the app may name them by it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AttachedIdRulesTests
{
	/// <summary>Refuses someone else's valid ID attached by a sender on another server: the ID's address is not the
	/// sender's.</summary>
	[TestMethod]
	public void Test_01_IsChecked_SomeoneElsesId_False()
	{
		Assert.IsFalse(AttachedIdRules.IsChecked(true, "alice@example.org", "mallory@evil.example"));
		Assert.IsFalse(AttachedIdRules.IsChecked(true, "alice@example.org", "alice@example.org.evil.example"));
	}

	/// <summary>Accepts a valid ID whose address is the sender's, without regard to case or the device part.</summary>
	[TestMethod]
	public void Test_02_IsChecked_Matching_True()
	{
		Assert.IsTrue(AttachedIdRules.IsChecked(true, "alice@example.org", "alice@example.org"));
		Assert.IsTrue(AttachedIdRules.IsChecked(true, "Alice@Example.org", "alice@example.org/phone"));
	}

	/// <summary>Refuses an ID without an address, which belongs to nobody.</summary>
	[TestMethod]
	public void Test_03_IsChecked_NoAddress_False()
	{
		Assert.IsFalse(AttachedIdRules.IsChecked(true, null, "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsChecked(true, " ", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsChecked(true, "alice@example.org", null));
	}

	/// <summary>Refuses an ID whose signatures are not valid, even with the sender's address.</summary>
	[TestMethod]
	public void Test_04_IsChecked_InvalidSignatures_False()
	{
		Assert.IsFalse(AttachedIdRules.IsChecked(false, "alice@example.org", "alice@example.org"));
	}

	/// <summary>Takes a stored ID as a contact's only when its address is the contact's.</summary>
	[TestMethod]
	public void Test_05_IsOwnedBy()
	{
		Assert.IsTrue(AttachedIdRules.IsOwnedBy("bob@example.org", " BOB@example.org "));
		Assert.IsFalse(AttachedIdRules.IsOwnedBy("bob@example.org", "eve@example.org"));
		Assert.IsFalse(AttachedIdRules.IsOwnedBy("/res", "/res"));
	}
}
