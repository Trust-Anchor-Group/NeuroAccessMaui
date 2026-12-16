using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding.Mocks;

/// <summary>
/// A provider, a profile and a step in memory for <see cref="IdentitySetupRunner"/>. A request set to drop reaches the
/// provider, which acts on it, and then loses its answer, as when the connection drops. An identity update from the
/// provider goes into an empty profile when the identity no longer waits, as the XMPP service does with an approved one.
/// </summary>
internal sealed class MockIdentitySetupHost : IIdentitySetupHost
{
	private readonly Dictionary<string, MockApplicationState> states = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> readyAtProvider = new(StringComparer.OrdinalIgnoreCase);
	private int count;

	/// <summary>Gets or sets the details the provider's applications carry.</summary>
	internal ApplicationDetails Details { get; set; } = new("+46701234567", "anna@example.org", "SE");

	/// <summary>Gets or sets if the phone's keys can sign for the provider's applications.</summary>
	internal bool CanSign { get; set; } = true;

	/// <summary>Gets or sets if the step still shows.</summary>
	internal bool StepShown { get; set; } = true;

	/// <summary>Gets or sets how many of the next applications fail before reaching the provider.</summary>
	internal int ApplyFailures { get; set; }

	/// <summary>Gets or sets how many of the next ready requests reach the provider and then lose their answer.</summary>
	internal int ReadyDrops { get; set; }

	/// <summary>Gets or sets how many of the next reads fail because the provider can't be asked.</summary>
	internal int ReadFailures { get; set; }

	/// <summary>Gets or sets what happens at the provider while a ready request is handled, before its answer.</summary>
	internal Action<string>? DuringReady { get; set; }

	/// <summary>Gets the identifier of the identity in the profile, or null.</summary>
	internal string? ProfileId { get; private set; }

	/// <summary>Gets if new keys were made, for each application sent.</summary>
	internal List<bool> Applies { get; } = [];

	/// <summary>Gets the applications marked ready, in order.</summary>
	internal List<string> Readies { get; } = [];

	/// <summary>Gets the applications read, in order.</summary>
	internal List<string> Reads { get; } = [];

	/// <summary>Gets the applications kept in the profile, in order.</summary>
	internal List<string> Kept { get; } = [];

	/// <summary>Gets how many times the step was told that a new application replaces the one sent before.</summary>
	internal int Restarts { get; private set; }

	/// <inheritdoc/>
	public bool ProfileHoldsIdentity => this.ProfileId is not null;

	/// <inheritdoc/>
	public bool IsStepShown => this.StepShown;

	/// <summary>Gets what has become of an application.</summary>
	/// <param name="Id">The application's identifier.</param>
	/// <returns>Its state at the provider.</returns>
	internal MockApplicationState StateOf(string Id) => this.states[Id];

	/// <summary>Gets if a ready request for an application reached the provider.</summary>
	/// <param name="Id">The application's identifier.</param>
	/// <returns>If the provider got it.</returns>
	internal bool IsReadyAtProvider(string Id) => this.readyAtProvider.Contains(Id);

	/// <summary>The provider approves an application.</summary>
	/// <param name="Id">The application's identifier.</param>
	internal void Approve(string Id) => this.states[Id] = MockApplicationState.Approved;

	/// <summary>The provider turns an application down.</summary>
	/// <param name="Id">The application's identifier.</param>
	internal void Reject(string Id) => this.states[Id] = MockApplicationState.Rejected;

	/// <summary>The provider's update about an application arrives. An approved identity goes into an empty profile.</summary>
	/// <param name="Id">The application's identifier.</param>
	internal void DeliverUpdate(string Id)
	{
		if (this.ProfileId is null && this.states[Id] == MockApplicationState.Approved)
			this.ProfileId = Id;
	}

	/// <inheritdoc/>
	public Task<string> ApplyAsync(bool MakeNewKeys)
	{
		this.Applies.Add(MakeNewKeys);

		if (this.ApplyFailures > 0)
		{
			this.ApplyFailures--;
			throw new TimeoutException("The provider didn't answer.");
		}

		string Id = "application" + (++this.count).ToString(System.Globalization.CultureInfo.InvariantCulture) + "@legal.example.org";
		this.states[Id] = MockApplicationState.Created;
		return Task.FromResult(Id);
	}

	/// <inheritdoc/>
	public Task ReadyAsync(string ApplicationId)
	{
		this.Readies.Add(ApplicationId);
		this.readyAtProvider.Add(ApplicationId);
		this.DuringReady?.Invoke(ApplicationId);

		if (this.ReadyDrops > 0)
		{
			this.ReadyDrops--;
			throw new TimeoutException("The answer was lost.");
		}

		return Task.CompletedTask;
	}

	/// <inheritdoc/>
	public Task<WaitingApplication?> ReadAsync(string ApplicationId)
	{
		this.Reads.Add(ApplicationId);

		if (this.ReadFailures > 0)
		{
			this.ReadFailures--;
			throw new TimeoutException("The provider can't be asked.");
		}

		if (!this.states.TryGetValue(ApplicationId, out MockApplicationState State))
			return Task.FromResult<WaitingApplication?>(null);

		WaitingApplication Application = new(ApplicationId, State == MockApplicationState.Created, State == MockApplicationState.Approved,
			false, false, this.CanSign, this.Details);
		return Task.FromResult<WaitingApplication?>(Application);
	}

	/// <inheritdoc/>
	public Task<bool> KeepAsync(string ApplicationId)
	{
		if (this.ProfileId is not null)
			return Task.FromResult(false);

		this.ProfileId = ApplicationId;
		this.Kept.Add(ApplicationId);
		return Task.FromResult(true);
	}

	/// <inheritdoc/>
	public void OnRestarted() => this.Restarts++;
}
