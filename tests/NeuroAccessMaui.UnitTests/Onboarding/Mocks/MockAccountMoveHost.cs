using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding.Mocks;

/// <summary>
/// A phone in memory for <see cref="AccountMoveRunner"/>: its profile, its keys and the keys stored for other accounts, and a
/// connection to the moved account through <see cref="MockAccountMoveSession"/>. Saving and putting back behave as the app
/// does: everything goes back, except an approved ID of the account on this phone that arrived meanwhile.
/// </summary>
internal sealed class MockAccountMoveHost : IAccountMoveHost
{
	private (string? Account, string? Domain, bool HasServices, string? IdentityId, bool IdentityApproved, string Keys)? saved;

	/// <summary>Creates the phone, with an unfinished sign-up's account and its waiting application.</summary>
	internal MockAccountMoveHost()
	{
		this.Session = new MockAccountMoveSession(this);
	}

	/// <summary>Gets or sets the account in the profile.</summary>
	internal string? Account { get; set; } = "anna";

	/// <summary>Gets or sets the provider in the profile.</summary>
	internal string? Domain { get; set; } = "a.example";

	/// <summary>Gets or sets if the profile holds the addresses of the provider's services.</summary>
	internal bool HasServices { get; set; } = true;

	/// <summary>Gets or sets the identifier of the ID in the profile.</summary>
	internal string? IdentityId { get; set; } = "pending-a";

	/// <summary>Gets or sets if the ID in the profile is approved.</summary>
	internal bool IdentityApproved { get; set; }

	/// <summary>Gets or sets this phone's keys.</summary>
	internal string Keys { get; set; } = "keys-a";

	/// <summary>Gets the keys stored on this phone for the moved account.</summary>
	internal HashSet<string> MovedKeyStates { get; } = [];

	/// <summary>Gets or sets the moved account.</summary>
	internal string MovedAccount { get; set; } = "elin";

	/// <summary>Gets or sets the moved account's provider.</summary>
	internal string MovedDomain { get; set; } = "a.example";

	/// <summary>Gets or sets if saving fails.</summary>
	internal bool SaveFails { get; set; }

	/// <summary>Gets or sets if the moved account can't be reached.</summary>
	internal bool ConnectFails { get; set; }

	/// <summary>Gets or sets what happens while the moved account is connected to, before the steps run.</summary>
	internal Action? DuringConnect { get; set; }

	/// <summary>Gets the steps on the connection.</summary>
	internal MockAccountMoveSession Session { get; }

	/// <summary>Gets everything done, in order.</summary>
	internal List<string> Steps { get; } = [];

	/// <summary>Gets if selecting the provider cleared the earlier services, or null if no provider was selected.</summary>
	internal bool? ClearedServices { get; private set; }

	/// <summary>Gets how many times everything was put back.</summary>
	internal int Restores { get; private set; }

	/// <inheritdoc/>
	public bool ProfileHoldsApprovedIdentity => this.IdentityId is not null && this.IdentityApproved;

	/// <inheritdoc/>
	public bool ProfileHoldsMovedAccount => this.Account == this.MovedAccount && this.Domain == this.MovedDomain;

	/// <inheritdoc/>
	public string? CurrentDomain => this.Domain;

	/// <inheritdoc/>
	public string TargetDomain => this.MovedDomain;

	/// <inheritdoc/>
	public bool ServicesMissing => !this.HasServices;

	/// <inheritdoc/>
	public Task SaveAsync()
	{
		this.Steps.Add("save");

		if (this.SaveFails)
			throw new InvalidOperationException("The profile can't be read.");

		this.saved = (this.Account, this.Domain, this.HasServices, this.IdentityId, this.IdentityApproved, this.Keys);
		return Task.CompletedTask;
	}

	/// <inheritdoc/>
	public Task RestoreAsync()
	{
		this.Steps.Add("restore");
		this.Restores++;

		if (this.saved is not { } Saved)
			return Task.CompletedTask;

		this.Keys = Saved.Keys;
		this.MovedKeyStates.Clear();
		this.Account = Saved.Account;
		this.Domain = Saved.Domain;
		this.HasServices = Saved.HasServices;

		// An approved ID of the account on this phone that arrived meanwhile is kept.
		if (!(this.IdentityApproved && this.IdentityId is not null && this.IdentityId == Saved.IdentityId))
		{
			this.IdentityId = Saved.IdentityId;
			this.IdentityApproved = Saved.IdentityApproved;
		}

		return Task.CompletedTask;
	}

	/// <inheritdoc/>
	public Task SelectProviderAsync(bool ClearServices)
	{
		this.Steps.Add("provider");
		this.ClearedServices = ClearServices;
		this.Domain = this.MovedDomain;

		if (ClearServices)
			this.HasServices = false;

		return Task.CompletedTask;
	}

	/// <inheritdoc/>
	public async Task ConnectAsync(Func<IAccountMoveSession, Task> Connected)
	{
		this.Steps.Add("connect");
		this.DuringConnect?.Invoke();

		if (this.ConnectFails)
			return;

		await Connected(this.Session);
	}
}
