namespace NeuroAccessMaui.UnitTests.Onboarding.Mocks;

/// <summary>What has become of an application at <see cref="MockIdentitySetupHost"/>'s provider.</summary>
internal enum MockApplicationState
{
	/// <summary>It waits for the provider.</summary>
	Created,

	/// <summary>The provider approved it.</summary>
	Approved,

	/// <summary>The provider turned it down.</summary>
	Rejected
}
