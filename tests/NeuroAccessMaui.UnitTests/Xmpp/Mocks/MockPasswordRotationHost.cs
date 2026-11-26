using NeuroAccessMaui.Services.Xmpp;

namespace NeuroAccessMaui.UnitTests.Xmpp.Mocks;

/// <summary>
/// A profile, a connection and a server in memory for <see cref="PasswordRotation"/>. The profile keeps what is in memory
/// apart from what was saved, and the server takes a change unless told to refuse it, answer it later, or never answer.
/// </summary>
internal sealed class MockPasswordRotationHost : IPasswordRotationHost
{
	private int created;

	/// <summary>Gets or sets the account in the profile.</summary>
	internal string Account { get; set; } = "anna";

	/// <summary>Gets or sets the password the server uses.</summary>
	internal string ServerPassword { get; set; } = "p0";

	/// <summary>Gets or sets the stored password in the profile in memory.</summary>
	internal string Stored { get; set; } = "p0";

	/// <summary>Gets or sets the candidate in the profile in memory.</summary>
	internal string? CandidateValue { get; set; }

	/// <summary>Gets or sets if the profile in memory asks for a new password.</summary>
	internal bool Needed { get; set; } = true;

	/// <summary>Gets the stored password last saved.</summary>
	internal string SavedStored { get; private set; } = "p0";

	/// <summary>Gets the candidate last saved.</summary>
	internal string? SavedCandidate { get; private set; }

	/// <summary>Gets if a new password was asked for when the profile was last saved.</summary>
	internal bool SavedNeeded { get; private set; } = true;

	/// <summary>Gets or sets if the client is logged in.</summary>
	internal bool Connected { get; set; } = true;

	/// <summary>Gets or sets if saving fails.</summary>
	internal bool SaveFails { get; set; }

	/// <summary>Gets or sets how the server answers a change, or null for a server that takes it at once.</summary>
	internal Func<string, Task<PasswordChangeResult>>? Answer { get; set; }

	/// <summary>Gets everything done, in order.</summary>
	internal List<string> Steps { get; } = [];

	/// <summary>Gets the passwords sent, in order.</summary>
	internal List<string> Sent { get; } = [];

	/// <summary>Gets the waits of the retries scheduled, in order.</summary>
	internal List<TimeSpan> Retries { get; } = [];

	/// <summary>Gets the outcomes written to the log, with their reasons.</summary>
	internal List<(PasswordRotationOutcome Outcome, string Reason)> Reports { get; } = [];

	/// <summary>Gets how many times the client was built again.</summary>
	internal int Reconnects { get; private set; }

	/// <summary>Gets how many times a scheduled retry was cancelled.</summary>
	internal int CancelledRetries { get; private set; }

	/// <inheritdoc/>
	public bool IsConnected => this.Connected;

	/// <inheritdoc/>
	public bool IsNeeded => this.Needed;

	/// <inheritdoc/>
	public string? Candidate => this.CandidateValue;

	/// <summary>
	/// A server that changes the password but whose answer is lost.
	/// </summary>
	/// <param name="Password">The new password.</param>
	/// <returns>A task that never ends.</returns>
	internal Task<PasswordChangeResult> TakeButLoseAnswer(string Password)
	{
		this.ServerPassword = Password;
		return new TaskCompletionSource<PasswordChangeResult>().Task;
	}

	/// <summary>
	/// Gets a server that never gets the change, so no answer comes.
	/// </summary>
	internal static Func<string, Task<PasswordChangeResult>> NeverAnswer { get; } =
		_ => new TaskCompletionSource<PasswordChangeResult>().Task;

	/// <summary>
	/// Gets a server that refuses the change.
	/// </summary>
	internal static Func<string, Task<PasswordChangeResult>> Refuse { get; } =
		_ => Task.FromResult(new PasswordChangeResult(PasswordChangeAnswer.Refused, "NotAllowedException: Password change not allowed."));

	/// <inheritdoc/>
	public string CreatePassword()
	{
		return "p" + (++this.created).ToString(System.Globalization.CultureInfo.InvariantCulture);
	}

	/// <inheritdoc/>
	public void SetState(string? Candidate, bool Needed)
	{
		this.CandidateValue = Candidate;
		this.Needed = Needed;
	}

	/// <inheritdoc/>
	public void Adopt(string Password)
	{
		this.Stored = Password;
		this.CandidateValue = null;
		this.Needed = false;
	}

	/// <inheritdoc/>
	public Task SaveAsync()
	{
		this.Steps.Add("save:" + (this.CandidateValue ?? "-"));
		if (this.SaveFails)
			throw new IOException("Disk full.");

		this.SavedStored = this.Stored;
		this.SavedCandidate = this.CandidateValue;
		this.SavedNeeded = this.Needed;
		return Task.CompletedTask;
	}

	/// <inheritdoc/>
	public Task<PasswordChangeResult> SendAsync(string Password)
	{
		this.Steps.Add("send:" + Password);
		this.Sent.Add(Password);

		if (this.Answer is not null)
			return this.Answer(Password);

		this.ServerPassword = Password;
		return Task.FromResult(new PasswordChangeResult(PasswordChangeAnswer.Accepted, string.Empty));
	}

	/// <inheritdoc/>
	public void ScheduleRetry(TimeSpan Delay)
	{
		this.Steps.Add("retry");
		this.Retries.Add(Delay);
	}

	/// <inheritdoc/>
	public void CancelRetry()
	{
		this.CancelledRetries++;
	}

	/// <inheritdoc/>
	public void Reconnect()
	{
		this.Steps.Add("reconnect");
		this.Reconnects++;
	}

	/// <inheritdoc/>
	public void Report(PasswordRotationOutcome Outcome, string Reason)
	{
		this.Reports.Add((Outcome, Reason));
	}
}
