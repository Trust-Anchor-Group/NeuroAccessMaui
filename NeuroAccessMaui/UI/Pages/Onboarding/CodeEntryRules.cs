using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Decides what the user can do while entering a code sent by text message or email, when a code can be sent, and what
	/// the verification service's answers mean.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can link it.</para>
	/// <para>How the service behaves (<c>SendVerificationMessage.ws</c> and <c>VerifyNumber.ws</c>):</para>
	/// <list type="bullet">
	/// <item>Checking a code removes it first, so every code can be checked once, right or wrong. A wrong code counts as a
	/// failed login.</item>
	/// <item>A code waits for an hour. Checking when no code is waiting is refused as a bad request (400).</item>
	/// <item>Sending again while a code waits makes a new code and counts as a failed login, unless the request says
	/// <c>Resend</c>, which sends the waiting code again. With no code waiting, <c>Resend</c> is ignored and a new code is
	/// made.</item>
	/// <item>Too many failed logins make the service refuse to send for a while (429), with a text that says until when.</item>
	/// </list>
	/// <para>So a wrong code is never sent again, a code the user never tried is sent again with <c>Resend</c>, and a wrong
	/// code never shortens the wait between codes, and makes it at least a short while, since each code is a text message.</para>
	/// </remarks>
	public static class CodeEntryRules
	{
		/// <summary>
		/// The number of digits in a code.
		/// </summary>
		public const int CodeLength = 6;

		/// <summary>
		/// The HTTP status the service answers with when no code is waiting.
		/// </summary>
		public const int NoCodeWaitingStatus = 400;

		/// <summary>
		/// The HTTP status the service answers with when it refuses to send for now, after too many failed logins.
		/// </summary>
		public const int TooManyRequestsStatus = 429;

		/// <summary>
		/// The seconds the user waits after a wrong code before a new code can be sent.
		/// </summary>
		public const int WrongCodeWaitSeconds = 20;

		/// <summary>
		/// Keeps the digits of what the user typed or pasted, at most <see cref="CodeLength"/> of them.
		/// </summary>
		/// <param name="Text">What the user typed or pasted.</param>
		/// <returns>The digits.</returns>
		public static string Clean(string? Text)
		{
			if (string.IsNullOrEmpty(Text))
				return string.Empty;

			StringBuilder Digits = new(CodeLength);
			foreach (char Character in Text)
			{
				if (Character is >= '0' and <= '9')
				{
					Digits.Append(Character);
					if (Digits.Length == CodeLength)
						break;
				}
			}

			return Digits.ToString();
		}

		/// <summary>
		/// Gets if a code has all its digits.
		/// </summary>
		/// <param name="Code">The code.</param>
		/// <returns>If it is exactly <see cref="CodeLength"/> digits.</returns>
		public static bool IsComplete(string? Code)
		{
			if (Code is null || Code.Length != CodeLength)
				return false;

			foreach (char Character in Code)
			{
				if (Character is < '0' or > '9')
					return false;
			}

			return true;
		}

		/// <summary>
		/// Gets if the code the user has is of no more use, so a new one is needed.
		/// </summary>
		/// <param name="State">Where the code entry stands.</param>
		/// <returns>If a new code is needed.</returns>
		public static bool NeedsNewCode(CodeEntryState State)
		{
			return State is CodeEntryState.Wrong or CodeEntryState.Expired;
		}

		/// <summary>
		/// Gets if the code can be checked now.
		/// </summary>
		/// <param name="Code">The code typed so far.</param>
		/// <param name="State">Where the code entry stands.</param>
		/// <param name="IsBusy">If the step is busy with something else.</param>
		/// <returns>If the code is complete, and the entry waits for it or may try again after a failed check.</returns>
		public static bool CanVerify(string? Code, CodeEntryState State, bool IsBusy)
		{
			return !IsBusy && IsComplete(Code) && State is CodeEntryState.Entering or CodeEntryState.Failed;
		}

		/// <summary>
		/// Gets if the user can ask for a new code now.
		/// </summary>
		/// <param name="State">Where the code entry stands.</param>
		/// <param name="SecondsLeft">The seconds left of the wait between codes.</param>
		/// <param name="IsBusy">If the step is busy with something else.</param>
		/// <returns>If a new code can be asked for: when the wait is over, or at once when the code ran out.</returns>
		public static bool CanAskForNewCode(CodeEntryState State, int SecondsLeft, bool IsBusy)
		{
			if (IsBusy || State is CodeEntryState.Checking or CodeEntryState.Accepted)
				return false;

			return SecondsLeft <= 0 || State == CodeEntryState.Expired;
		}

		/// <summary>
		/// Gets if the user still waits before a new code can be asked for.
		/// </summary>
		/// <param name="State">Where the code entry stands.</param>
		/// <param name="SecondsLeft">The seconds left of the wait between codes.</param>
		/// <returns>If the wait is shown instead of the button that asks for a new code.</returns>
		public static bool IsWaitingForNewCode(CodeEntryState State, int SecondsLeft)
		{
			return SecondsLeft > 0 && State is not CodeEntryState.Expired and not CodeEntryState.Accepted;
		}

		/// <summary>
		/// Gets the wait before a new code can be sent, once a code has been checked: after a wrong code at least a short wait,
		/// and never less than the wait that was running; none after a code that ran out; otherwise the wait that was running.
		/// </summary>
		/// <param name="State">What the check found.</param>
		/// <param name="SecondsLeft">The seconds left of the wait that was running.</param>
		/// <returns>The seconds to wait from now.</returns>
		public static int SecondsLeftAfterCheck(CodeEntryState State, int SecondsLeft)
		{
			return State switch
			{
				CodeEntryState.Wrong => Math.Max(SecondsLeft, WrongCodeWaitSeconds),
				CodeEntryState.Expired => 0,
				_ => Math.Max(SecondsLeft, 0)
			};
		}

		/// <summary>
		/// Gets if a code sent again goes as a resend of the code waiting, which the service doesn't count as a failed login.
		/// That is so while the user hasn't tried the code: a wrong code is gone, and so is one that ran out.
		/// </summary>
		/// <param name="State">Where the code entry stands.</param>
		/// <returns>If the request says <c>Resend</c>.</returns>
		public static bool ShouldResend(CodeEntryState State)
		{
			return !NeedsNewCode(State) && State != CodeEntryState.Accepted;
		}

		/// <summary>
		/// Gets if a phone number or email address is the one the last code was sent to.
		/// </summary>
		/// <param name="Destination">The number or address typed now.</param>
		/// <param name="SentTo">The number or address the last code was sent to, or an empty string.</param>
		/// <returns>If they are the same. Email addresses are compared without regard to case.</returns>
		public static bool IsSameDestination(string? Destination, string? SentTo)
		{
			if (string.IsNullOrEmpty(SentTo) || string.IsNullOrWhiteSpace(Destination))
				return false;

			return string.Equals(Destination.Trim(), SentTo, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if sending a code is held back by the wait between codes. The wait only holds back the number or address the
		/// last code went to; a different one can have a code at once.
		/// </summary>
		/// <param name="Destination">The number or address typed now.</param>
		/// <param name="SentTo">The number or address the last code was sent to, or an empty string.</param>
		/// <param name="SecondsLeft">The seconds left of the wait between codes.</param>
		/// <returns>If the code can't be sent yet.</returns>
		public static bool IsSendHeldBack(string? Destination, string? SentTo, int SecondsLeft)
		{
			return SecondsLeft > 0 && IsSameDestination(Destination, SentTo);
		}

		/// <summary>
		/// Gets if the user is offered a way back to the code entry from the phone number or email address: while the wait
		/// runs for the code that went there, and that code may still be right.
		/// </summary>
		/// <param name="Destination">The number or address typed now.</param>
		/// <param name="SentTo">The number or address the last code was sent to, or an empty string.</param>
		/// <param name="SecondsLeft">The seconds left of the wait between codes.</param>
		/// <param name="State">Where the code entry stands.</param>
		/// <returns>If the way back is offered.</returns>
		public static bool OffersBackToCode(string? Destination, string? SentTo, int SecondsLeft, CodeEntryState State)
		{
			return IsSendHeldBack(Destination, SentTo, SecondsLeft) && ShouldResend(State);
		}

		/// <summary>
		/// Gets if the service refused to send for now, after too many failed logins. Its answer then says until when.
		/// </summary>
		/// <param name="HttpStatus">The HTTP status the service answered with, or null if there was no answer.</param>
		/// <returns>If the service's own text is shown to the user.</returns>
		public static bool IsRefusedForNow(int? HttpStatus)
		{
			return HttpStatus == TooManyRequestsStatus;
		}

		/// <summary>
		/// Writes the wait before a new code can be asked for as minutes and seconds, such as <c>0:45</c> or <c>5:00</c>.
		/// </summary>
		/// <param name="Seconds">The seconds left. A negative number counts as no time left.</param>
		/// <returns>The time left.</returns>
		public static string FormatWait(int Seconds)
		{
			int Left = Seconds < 0 ? 0 : Seconds;
			int Minutes = Left / 60;
			int Rest = Left % 60;

			return Minutes.ToString(CultureInfo.InvariantCulture) + ":" + Rest.ToString("00", CultureInfo.InvariantCulture);
		}

		/// <summary>
		/// Gets the state after the user changes the code. A message about a failed check goes away; a wrong or expired code
		/// still needs a new one.
		/// </summary>
		/// <param name="State">Where the code entry stands.</param>
		/// <returns>The new state.</returns>
		public static CodeEntryState AfterTyping(CodeEntryState State)
		{
			return State == CodeEntryState.Failed ? CodeEntryState.Entering : State;
		}

		/// <summary>
		/// Reads the service's answer to a code.
		/// </summary>
		/// <param name="Response">The decoded answer, or null if it could not be read.</param>
		/// <param name="NeedsProvider">If an accepted answer must name a provider, as it does for a phone number.</param>
		/// <returns>The result. An answer that is accepted but lacks what is needed counts as failed.</returns>
		public static CodeCheckResult FromResponse(IReadOnlyDictionary<string, object>? Response, bool NeedsProvider)
		{
			if (Response is null || !Response.TryGetValue("Status", out object? StatusValue) || StatusValue is not bool Status)
				return new CodeCheckResult(CodeEntryState.Failed);

			if (!Status)
				return new CodeCheckResult(CodeEntryState.Wrong);

			if (!NeedsProvider)
				return new CodeCheckResult(CodeEntryState.Accepted);

			if (Response.TryGetValue("Domain", out object? DomainValue) && DomainValue is string Domain && Domain.Length > 0 &&
				Response.TryGetValue("Key", out object? KeyValue) && KeyValue is string Key &&
				Response.TryGetValue("Secret", out object? SecretValue) && SecretValue is string Secret &&
				Response.TryGetValue("Temporary", out object? TemporaryValue) && TemporaryValue is bool IsTemporary)
			{
				return new CodeCheckResult(CodeEntryState.Accepted, Domain, Key, Secret, IsTemporary);
			}

			return new CodeCheckResult(CodeEntryState.Failed);
		}

		/// <summary>
		/// Reads a request for checking a code that went wrong.
		/// </summary>
		/// <param name="HttpStatus">The HTTP status the service answered with, or null if there was no answer, for example
		/// without a connection.</param>
		/// <returns>The result: expired when no code was waiting, otherwise failed.</returns>
		public static CodeCheckResult FromError(int? HttpStatus)
		{
			return new CodeCheckResult(HttpStatus == NoCodeWaitingStatus ? CodeEntryState.Expired : CodeEntryState.Failed);
		}
	}
}
