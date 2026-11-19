namespace NeuroAccessMaui.UnitTests.Authentication.Mocks;

/// <summary>A phone clock that the test sets, also backwards.</summary>
internal sealed class MockClock
{
	/// <summary>Creates the clock.</summary>
	/// <param name="UtcNow">The time it starts at, in UTC.</param>
	internal MockClock(DateTime UtcNow) => this.UtcNow = UtcNow;

	/// <summary>Gets or sets the time, in UTC.</summary>
	internal DateTime UtcNow { get; set; }

	/// <summary>Moves the clock, forwards or backwards.</summary>
	/// <param name="Delta">How far to move it.</param>
	internal void Advance(TimeSpan Delta) => this.UtcNow += Delta;
}
