using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding.Mocks;

/// <summary>
/// A verification service in memory that behaves as <c>SendVerificationMessage.ws</c> and <c>VerifyNumber.ws</c> do: it
/// keeps one code per number or address, removes a code before it compares it, refuses to check when no code is waiting,
/// and counts a wrong code, and a new code sent while one waits without <c>Resend</c>, as failed logins. Tests reach a wrong
/// or expired code with it, so no wrong code is ever sent to a real server.
/// </summary>
internal sealed class MockVerificationService
{
	private const int badRequest = 400;
	private string? waitingCode;
	private int nextCode = 111111;

	/// <summary>Gets how many codes have been checked.</summary>
	internal int Checks { get; private set; }

	/// <summary>Gets how many failed logins the service has counted.</summary>
	internal int FailedLogins { get; private set; }

	/// <summary>Gets how many text messages or emails the service has sent.</summary>
	internal int Messages { get; private set; }

	/// <summary>Gets the code the service would send next, as the user reads it from the message.</summary>
	internal string? WaitingCode => this.waitingCode;

	/// <summary>Sends a code. With <paramref name="Resend"/> and a code waiting, the same code goes again; otherwise a new
	/// code replaces the one waiting, which counts as a failed login when one was waiting.</summary>
	/// <param name="Resend">If the request says <c>Resend</c>.</param>
	internal void Send(bool Resend)
	{
		this.Messages++;

		if (this.waitingCode is not null && Resend)
			return;

		if (this.waitingCode is not null)
			this.FailedLogins++;

		this.waitingCode = (this.nextCode++).ToString(System.Globalization.CultureInfo.InvariantCulture);
	}

	/// <summary>Lets the code waiting run out, as when nobody tries it within an hour.</summary>
	internal void Expire() => this.waitingCode = null;

	/// <summary>Checks a code and reads the answer the way the app does.</summary>
	/// <param name="Code">The code typed.</param>
	/// <param name="NeedsProvider">If an accepted answer names a provider, as it does for a phone number.</param>
	/// <returns>What the answer means for the code entry.</returns>
	internal CodeCheckResult Check(string Code, bool NeedsProvider)
	{
		this.Checks++;

		if (this.waitingCode is null)
			return CodeEntryRules.FromError(badRequest);

		bool IsRight = string.Equals(this.waitingCode, Code, StringComparison.Ordinal);
		this.waitingCode = null;

		if (!IsRight)
			this.FailedLogins++;

		Dictionary<string, object> Answer = new() { ["Status"] = IsRight };
		if (IsRight && NeedsProvider)
		{
			Answer["Domain"] = "provider.example";
			Answer["Key"] = "key";
			Answer["Secret"] = "secret";
			Answer["Temporary"] = false;
		}

		return CodeEntryRules.FromResponse(Answer, NeedsProvider);
	}
}
