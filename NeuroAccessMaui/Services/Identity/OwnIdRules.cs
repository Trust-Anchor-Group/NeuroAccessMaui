using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// The basic rules about the user's own IDs that the ID actions, the service that follows the server and the blocking of
	/// burned keys share: what makes an ID a Personal ID, which ID is replaced when a new Personal ID is approved, when the
	/// server's answer to a change of an ID is taken as accepted, and how ID numbers are compared.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class OwnIdRules
	{
		/// <summary>
		/// Gets if an ID holds a person's name, the way the ID card decides that an ID is a Personal ID: a full name, or a
		/// first name and a last name. Any other ID, such as the basic ID from sign up or an organization's ID without a
		/// person's name, is treated as a basic ID.
		/// </summary>
		/// <param name="FullName">The ID's full name, if any.</param>
		/// <param name="FirstName">The ID's first name, if any.</param>
		/// <param name="LastNames">The ID's last names, if any.</param>
		/// <returns>If the ID holds a person's name.</returns>
		public static bool HasPersonName(string? FullName, string? FirstName, string? LastNames)
		{
			if (!string.IsNullOrWhiteSpace(FullName))
				return true;

			return !string.IsNullOrWhiteSpace(FirstName) && !string.IsNullOrWhiteSpace(LastNames);
		}

		/// <summary>
		/// Gets if the ID the user had is replaced on the server when a new Personal ID is approved. A Personal ID is
		/// replaced, so the user has one Personal ID at a time. Any other ID, such as the basic ID, stays approved, so the user
		/// can go back to it after stopping the Personal ID. An ID that has ended already is left as it is.
		/// </summary>
		/// <param name="PreviousIsDiscarded">If the ID the user had has ended: replaced, blocked or not approved.</param>
		/// <param name="PreviousHasPersonName">If the ID the user had holds a person's name, from <see cref="HasPersonName"/>.</param>
		/// <returns>If the ID the user had is replaced.</returns>
		public static bool ObsoletesOnApproval(bool PreviousIsDiscarded, bool PreviousHasPersonName)
		{
			return !PreviousIsDiscarded && PreviousHasPersonName;
		}

		/// <summary>
		/// Gets if the server's answer to a change of one of the user's IDs, such as stopping or blocking it, is taken as
		/// accepted: it is the ID asked about, in the state asked for, and its signatures check out with its provider, who
		/// signs the state. Any other answer changes nothing on the phone.
		/// </summary>
		/// <param name="RequestedId">The number of the ID the change was asked for.</param>
		/// <param name="AnsweredId">The number of the ID in the answer, if any.</param>
		/// <param name="AnsweredStatus">The state of the ID in the answer.</param>
		/// <param name="ExpectedStatus">The state the change asked for.</param>
		/// <param name="SignaturesValid">If the answer's signatures were checked now and check out.</param>
		/// <returns>If the answer is accepted.</returns>
		public static bool AcceptsAnswer(string? RequestedId, string? AnsweredId, IdCardIdentityStatus AnsweredStatus,
			IdCardIdentityStatus ExpectedStatus, bool SignaturesValid)
		{
			return SignaturesValid && AnsweredStatus == ExpectedStatus && SameId(RequestedId, AnsweredId);
		}

		/// <summary>
		/// Gets if the server's answer to a misuse report is taken as accepted. The server blocks an approved or replaced ID,
		/// and turns down an ID that still waits for approval, so for an ID that was waiting when the user confirmed, a turned
		/// down answer is accepted too, and so is a blocked one, for an ID approved meanwhile. The answer must be that ID, with
		/// signatures that check out.
		/// </summary>
		/// <param name="ReportedStatus">The state of the reported ID when the user confirmed the report.</param>
		/// <param name="RequestedId">The number of the reported ID.</param>
		/// <param name="AnsweredId">The number of the ID in the answer, if any.</param>
		/// <param name="AnsweredStatus">The state of the ID in the answer.</param>
		/// <param name="SignaturesValid">If the answer's signatures were checked now and check out.</param>
		/// <returns>If the answer is accepted.</returns>
		public static bool AcceptsReportAnswer(IdCardIdentityStatus ReportedStatus, string? RequestedId, string? AnsweredId,
			IdCardIdentityStatus AnsweredStatus, bool SignaturesValid)
		{
			if (AcceptsAnswer(RequestedId, AnsweredId, AnsweredStatus, IdCardIdentityStatus.Compromised, SignaturesValid))
				return true;

			return ReportedStatus == IdCardIdentityStatus.Created &&
				AcceptsAnswer(RequestedId, AnsweredId, AnsweredStatus, IdCardIdentityStatus.Rejected, SignaturesValid);
		}

		/// <summary>
		/// Gets what the check of the server's answer to a change of one of the user's IDs found.
		/// </summary>
		/// <param name="ShapeMatches">If the answer is the ID asked about, in a state the change leads to, as
		/// <see cref="AcceptsAnswer"/> or <see cref="AcceptsReportAnswer"/> decides with valid signatures assumed.</param>
		/// <param name="SignaturesValid">If the answer's signatures check out now: true or false when they were checked, null
		/// when they could not be, also after trying again.</param>
		/// <returns>What the check found.</returns>
		public static AnswerCheck AnswerCheckOf(bool ShapeMatches, bool? SignaturesValid)
		{
			if (!ShapeMatches)
				return AnswerCheck.Refused;

			return SignaturesValid switch
			{
				true => AnswerCheck.Accepted,
				false => AnswerCheck.Refused,
				_ => AnswerCheck.Unverified
			};
		}

		/// <summary>
		/// Gets if a misuse report goes on after the server's answer: when it was accepted, and also when its signatures could
		/// not be checked. The user confirmed the report with the PIN, so the burned key is kept and new keys are made either
		/// way; the blocking of other IDs only acts on copies that can be trusted, and at worst blocks the ID the user asked to
		/// report.
		/// </summary>
		/// <param name="Check">What the check of the answer found.</param>
		/// <returns>If the report goes on.</returns>
		public static bool ReportProceeds(AnswerCheck Check)
		{
			return Check != AnswerCheck.Refused;
		}

		/// <summary>
		/// Gets if stopping a Personal ID goes on after the server's answer: only when it was accepted. An answer that could not
		/// be checked leaves the Personal ID on the phone, and the user tries again.
		/// </summary>
		/// <param name="Check">What the check of the answer found.</param>
		/// <returns>If the stop goes on.</returns>
		public static bool StopProceeds(AnswerCheck Check)
		{
			return Check == AnswerCheck.Accepted;
		}

		/// <summary>
		/// Gets if a state is one a misuse report ends an ID in: blocked, or turned down for an ID that was still waiting for
		/// approval.
		/// </summary>
		/// <param name="Status">The state.</param>
		/// <returns>If the state shows the ID reported.</returns>
		public static bool IsReportedState(IdCardIdentityStatus Status)
		{
			return Status is IdCardIdentityStatus.Compromised or IdCardIdentityStatus.Rejected;
		}

		/// <summary>
		/// Gets the numbers that come more than once in a list of IDs. A list that holds two copies with the same number can't
		/// be trusted for either, so both are left out.
		/// </summary>
		/// <param name="Ids">The numbers in the list.</param>
		/// <returns>The numbers that come more than once, compared as <see cref="SameId"/> does.</returns>
		public static IReadOnlySet<string> DuplicateIds(IEnumerable<string?> Ids)
		{
			ArgumentNullException.ThrowIfNull(Ids);

			HashSet<string> Seen = new(StringComparer.OrdinalIgnoreCase);
			HashSet<string> Duplicates = new(StringComparer.OrdinalIgnoreCase);

			foreach (string? Id in Ids)
			{
				if (string.IsNullOrWhiteSpace(Id))
					continue;

				string Clean = Id.Trim();
				if (!Seen.Add(Clean))
					Duplicates.Add(Clean);
			}

			return Duplicates;
		}

		/// <summary>
		/// Gets if two ID numbers name the same ID. Numbers are compared without regard to case.
		/// </summary>
		/// <param name="First">A number.</param>
		/// <param name="Second">Another number.</param>
		/// <returns>If both are given and name the same ID.</returns>
		public static bool SameId(string? First, string? Second)
		{
			if (string.IsNullOrWhiteSpace(First) || string.IsNullOrWhiteSpace(Second))
				return false;

			return string.Equals(First.Trim(), Second.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}
}
