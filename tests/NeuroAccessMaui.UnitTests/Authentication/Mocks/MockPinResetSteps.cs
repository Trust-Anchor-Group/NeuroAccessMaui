using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication.Mocks;

/// <summary>
/// Records the steps of a PIN reset in order, keeps its mark and the stored profile's PIN hash in memory, and can fail on demand.
/// </summary>
internal sealed class MockPinResetSteps : IPinResetSteps
{
	/// <summary>Gets the steps taken, in order.</summary>
	internal List<string> Steps { get; } = [];

	/// <summary>Gets or sets the stored mark, or null when no reset is pending.</summary>
	internal string? Marker { get; set; }

	/// <summary>Gets or sets the PIN hash of the profile in memory, which may not be stored yet.</summary>
	public string? CurrentPinHash { get; set; }

	/// <summary>Gets or sets the PIN hash of the profile as stored.</summary>
	internal string? StoredPinHash { get; set; }

	/// <summary>Gets or sets if saving the profile throws.</summary>
	internal bool FailsToSaveProfile { get; set; }

	/// <summary>Gets or sets if saving the profile returns without storing it, as when the profile looked saved already.</summary>
	internal bool SaveDoesNotStore { get; set; }

	/// <summary>Gets or sets if reading the stored profile throws.</summary>
	internal bool FailsToReadStoredProfile { get; set; }

	/// <summary>Gets or sets if writing the mark throws.</summary>
	internal bool FailsToWriteMarker { get; set; }

	/// <summary>Gets or sets if clearing the lock is not stored.</summary>
	internal bool FailsToClearLock { get; set; }

	/// <summary>Gets if the lock was cleared.</summary>
	internal bool IsLockCleared { get; private set; }

	/// <summary>Gets if biometric unlock was turned on.</summary>
	internal bool IsBiometricsOn { get; private set; }

	/// <inheritdoc/>
	public Task<string?> ReadStoredPinHashAsync()
	{
		if (this.FailsToReadStoredProfile)
			throw new IOException("The stored profile cannot be read.");

		return Task.FromResult(this.StoredPinHash);
	}

	/// <inheritdoc/>
	public Task<string?> ReadMarkerAsync() => Task.FromResult(this.Marker);

	/// <inheritdoc/>
	public Task WriteMarkerAsync(string Marker)
	{
		this.Steps.Add("write " + Marker);
		if (this.FailsToWriteMarker)
			throw new IOException("The mark cannot be stored.");

		this.Marker = Marker;
		return Task.CompletedTask;
	}

	/// <inheritdoc/>
	public Task RemoveMarkerAsync()
	{
		this.Steps.Add("remove");
		this.Marker = null;
		return Task.CompletedTask;
	}

	/// <inheritdoc/>
	public void TurnOnBiometrics()
	{
		this.Steps.Add("biometrics");
		this.IsBiometricsOn = true;
	}

	/// <inheritdoc/>
	public Task SaveProfileAsync()
	{
		this.Steps.Add("save profile");
		if (this.FailsToSaveProfile)
			throw new IOException("The profile cannot be saved.");

		if (!this.SaveDoesNotStore)
			this.StoredPinHash = this.CurrentPinHash;

		return Task.CompletedTask;
	}

	/// <inheritdoc/>
	public Task<bool> ClearLockAsync()
	{
		this.Steps.Add("clear lock");
		this.IsLockCleared = !this.FailsToClearLock;
		return Task.FromResult(this.IsLockCleared);
	}
}
