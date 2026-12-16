using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding.Mocks;

/// <summary>
/// The steps of a move on a connection in memory, for <see cref="MockAccountMoveHost"/>. Each step first does what it does to
/// the phone, then runs what a test set to happen during it, then throws the failure a test set for it, so a failure can
/// come after a step has changed the phone.
/// </summary>
internal sealed class MockAccountMoveSession : IAccountMoveSession
{
	private readonly MockAccountMoveHost host;

	/// <summary>Creates the steps for a phone.</summary>
	/// <param name="Host">The phone.</param>
	internal MockAccountMoveSession(MockAccountMoveHost Host)
	{
		this.host = Host;
	}

	/// <summary>Gets the failures to throw, by step.</summary>
	internal Dictionary<string, Exception> Failures { get; } = [];

	/// <summary>Gets what happens during a step, by step.</summary>
	internal Dictionary<string, Action> During { get; } = [];

	/// <summary>Gets the moved account's other IDs whose closing fails.</summary>
	internal HashSet<string> ObsoleteFailures { get; } = [];

	/// <summary>Gets or sets if writing the account leaves the profile as it is.</summary>
	internal bool WriteLeavesProfile { get; set; }

	/// <summary>Gets or sets if the moved account brings an approved ID.</summary>
	internal bool BringsIdentity { get; set; } = true;

	/// <inheritdoc/>
	public IReadOnlyList<string> IdentitiesToObsolete { get; } = ["old-1", "old-2"];

	/// <inheritdoc/>
	public Task DiscoverServicesAsync() => this.StepAsync("discover", () => this.host.HasServices = true);

	/// <inheritdoc/>
	public Task ListIdentitiesAsync() => this.StepAsync("list", null);

	/// <inheritdoc/>
	public Task ImportKeysAsync() => this.StepAsync("import", () =>
	{
		this.host.Keys = "keys-b";
		this.host.MovedKeyStates.Add("elin-id-key");
	});

	/// <inheritdoc/>
	public Task SelectIdentityAsync() => this.StepAsync("identity", null);

	/// <inheritdoc/>
	public Task WriteAccountAsync() => this.StepAsync("write", () =>
	{
		if (this.WriteLeavesProfile)
			return;

		this.host.Account = this.host.MovedAccount;
		this.host.Domain = this.host.MovedDomain;

		if (this.BringsIdentity)
		{
			this.host.IdentityId = "moved-id";
			this.host.IdentityApproved = true;
		}
	});

	/// <inheritdoc/>
	public Task ObsoleteAsync(string IdentityId)
	{
		this.host.Steps.Add("obsolete:" + IdentityId);

		if (this.ObsoleteFailures.Contains(IdentityId))
			throw new TimeoutException("The provider didn't answer in time.");

		return Task.CompletedTask;
	}

	private Task StepAsync(string Name, Action? Effect)
	{
		this.host.Steps.Add(Name);
		Effect?.Invoke();

		if (this.During.TryGetValue(Name, out Action? Happening))
			Happening();

		if (this.Failures.TryGetValue(Name, out Exception? Failure))
			throw Failure;

		return Task.CompletedTask;
	}
}
