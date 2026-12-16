using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using NeuroAccessMaui.Services.Identity;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Decides when an application for an ID confirms the phone number and the email address it sends with fresh codes right
	/// before it is sent, recognises the server's rejection of an application whose phone number or email address could not
	/// be confirmed, and writes and reads what the phone keeps about the codes the verification service accepted.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The server accepts the phone number and email address of an application without new codes only when they are the
	/// account's and were confirmed with codes less than three years ago. That date belongs to the account. It moves only
	/// when an application is checked within about a day after codes for the same number and address were entered from the
	/// same network; approving an ID does not move it. Otherwise the server rejects the application by itself, naming the
	/// phone number and the email address with the reason code <see cref="RejectionCode"/>.
	/// </para>
	/// <para>
	/// The app can't read that date, so the phone keeps two things, each with the number, the address, the time and the
	/// account. Codes the verification service has just accepted are pending: they count only while they are younger than
	/// <see cref="PendingFreshHours"/> hours (<see cref="IsPendingFresh"/>), since only then can the server still take them.
	/// Pending codes become confirmed only once an application with the same number and address was sent
	/// (<see cref="PromotionOf"/>), since only an application moves the server's date. The app asks for fresh codes well
	/// before the server's limit, from <see cref="FreshCodesAfterDays"/> days after the last confirmation. Without a
	/// confirmation it uses the time the basic ID was made, right after the codes at sign-up (<see cref="BasicIdConfirmation"/>),
	/// and never the time of a Personal ID, which says nothing about codes. Anything kept for another account is ignored.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycContactRules
	{
		/// <summary>
		/// The age, in days, from which the last confirmation is too old, so the application asks for fresh codes: two and a
		/// half years, well before the server's limit of three years.
		/// </summary>
		public const int FreshCodesAfterDays = 913;

		/// <summary>
		/// The age, in hours, from which pending codes no longer count: well within the day the server keeps them for.
		/// </summary>
		public const int PendingFreshHours = 20;

		/// <summary>
		/// The reason code the server gives the phone number and the email address of an application it rejects because they
		/// could not be confirmed.
		/// </summary>
		public const string RejectionCode = "EMailOrPhoneInvalid";

		/// <summary>
		/// The name of the phone number in an application.
		/// </summary>
		public const string PhoneClaim = "PHONE";

		/// <summary>
		/// The name of the email address in an application.
		/// </summary>
		public const string EMailClaim = "EMAIL";

		/// <summary>
		/// What separates the time, the account and the number or address in what the phone keeps.
		/// </summary>
		private const char valueSeparator = '|';

		/// <summary>
		/// How far ahead of the phone's clock a kept confirmation may be before it can't be trusted, for a clock that was moved
		/// back.
		/// </summary>
		private static readonly TimeSpan clockTolerance = TimeSpan.FromDays(1);

		/// <summary>
		/// How far ahead of the phone's clock pending codes may be dated and still count. It is kept small, so a clock moved
		/// back never makes pending codes count for longer than the server keeps them.
		/// </summary>
		private static readonly TimeSpan pendingClockTolerance = TimeSpan.FromMinutes(5);

		/// <summary>
		/// The details only a Personal ID or an organisation's ID holds. The basic ID from sign up holds none of them.
		/// </summary>
		private static readonly HashSet<string> personalClaims = new(StringComparer.OrdinalIgnoreCase)
		{
			"FIRST", "MIDDLE", "LAST", "FULLNAME", "PNR", "BDAY", "BMONTH", "BYEAR", "ORGNAME", "ORGNR"
		};

		/// <summary>
		/// Decides if an application confirms its phone number and email address with fresh codes before it is sent, and says
		/// when they were last confirmed. Fresh pending codes for the same number and address are enough; otherwise the last
		/// confirmation decides (<see cref="NeedsCodes"/>).
		/// </summary>
		/// <param name="Pending">Codes accepted but not yet sent with an application, from <see cref="Combine"/>, or null.</param>
		/// <param name="Last">When and which phone number and email address were last confirmed, from
		/// <see cref="LastConfirmation"/>, or null when that is not known.</param>
		/// <param name="Phone">The phone number the application sends.</param>
		/// <param name="EMail">The email address the application sends.</param>
		/// <param name="RejectedUtc">When the server last rejected an application because its phone number or email address
		/// could not be confirmed, in UTC, or null.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The decision, with the time of the last confirmation.</returns>
		public static KycContactCheck Check(KycContactConfirmation? Pending, KycContactConfirmation? Last, string? Phone, string? EMail,
			DateTime? RejectedUtc, DateTime NowUtc)
		{
			DateTime? LastUtc = Last is null ? null : ToUtc(Last.ConfirmedUtc);
			bool PendingIsEnough = IsPendingFresh(Pending, NowUtc) && !NeedsCodes(Pending, Phone, EMail, RejectedUtc, NowUtc);
			bool Needs = !PendingIsEnough && NeedsCodes(Last, Phone, EMail, RejectedUtc, NowUtc);

			return new KycContactCheck(Needs, LastUtc);
		}

		/// <summary>
		/// Gets if an application confirms its phone number and email address with fresh codes before it is sent: when it is
		/// not known when they were last confirmed, when that is <see cref="FreshCodesAfterDays"/> days ago or more, when the
		/// server has rejected an application since because they could not be confirmed, or when the application sends
		/// another phone number or email address than the ones confirmed. An application with neither sends as before.
		/// </summary>
		/// <param name="Last">When and which phone number and email address were last confirmed, or null when that is not
		/// known.</param>
		/// <param name="Phone">The phone number the application sends.</param>
		/// <param name="EMail">The email address the application sends.</param>
		/// <param name="RejectedUtc">When the server last rejected an application because its phone number or email address
		/// could not be confirmed, in UTC, or null.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If codes are asked for.</returns>
		public static bool NeedsCodes(KycContactConfirmation? Last, string? Phone, string? EMail, DateTime? RejectedUtc, DateTime NowUtc)
		{
			if (string.IsNullOrWhiteSpace(Phone) && string.IsNullOrWhiteSpace(EMail))
				return false;

			if (Last is null)
				return true;

			DateTime ConfirmedUtc = ToUtc(Last.ConfirmedUtc);
			DateTime Now = ToUtc(NowUtc);

			// A confirmation dated well after now can't be trusted, as when the clock was moved back.
			if (ConfirmedUtc > Now + clockTolerance)
				return true;

			if (Now - ConfirmedUtc >= TimeSpan.FromDays(FreshCodesAfterDays))
				return true;

			if (RejectedUtc.HasValue && ToUtc(RejectedUtc.Value) >= ConfirmedUtc)
				return true;

			return !SamePhone(Last.Phone, Phone) || !SameEMail(Last.EMail, EMail);
		}

		/// <summary>
		/// Gets if pending codes still count: they are younger than <see cref="PendingFreshHours"/> hours, and dated at most a
		/// few minutes ahead of the clock.
		/// </summary>
		/// <param name="Pending">The pending codes, if any.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If they count.</returns>
		public static bool IsPendingFresh([NotNullWhen(true)] KycContactConfirmation? Pending, DateTime NowUtc)
		{
			if (Pending is null)
				return false;

			DateTime AcceptedUtc = ToUtc(Pending.ConfirmedUtc);
			DateTime Now = ToUtc(NowUtc);

			return AcceptedUtc <= Now + pendingClockTolerance && Now - AcceptedUtc < TimeSpan.FromHours(PendingFreshHours);
		}

		/// <summary>
		/// Gets the pending codes that become the last confirmation once an application was sent: only codes that still count
		/// (<see cref="IsPendingFresh"/>) and that confirmed the phone number and email address the application sent.
		/// </summary>
		/// <param name="Pending">The pending codes, if any.</param>
		/// <param name="Phone">The phone number the application sent.</param>
		/// <param name="EMail">The email address the application sent.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The confirmation to keep, or null when nothing is confirmed.</returns>
		public static KycContactConfirmation? PromotionOf(KycContactConfirmation? Pending, string? Phone, string? EMail, DateTime NowUtc)
		{
			if (!IsPendingFresh(Pending, NowUtc) || !SamePhone(Pending.Phone, Phone) || !SameEMail(Pending.EMail, EMail))
				return null;

			return Pending;
		}

		/// <summary>
		/// Gets when and which phone number and email address were last confirmed: what the phone kept from codes that were
		/// sent with an application, or else what the basic ID gives.
		/// </summary>
		/// <param name="Kept">What the phone kept, from <see cref="Combine"/>, or null.</param>
		/// <param name="BasicId">What the basic ID gives, from <see cref="BasicIdConfirmation"/>, or null.</param>
		/// <returns>The last confirmation, or null when it is not known.</returns>
		public static KycContactConfirmation? LastConfirmation(KycContactConfirmation? Kept, KycContactConfirmation? BasicId)
		{
			return Kept ?? BasicId;
		}

		/// <summary>
		/// Gets the confirmation an ID gives when it is the basic ID from sign up: an approved ID without a name or any other
		/// personal detail. It was made right after the codes for its phone number and email address were accepted. A
		/// Personal ID gives none, since it was made without codes.
		/// </summary>
		/// <param name="IsApproved">If the ID is approved.</param>
		/// <param name="Properties">The ID's details, by name.</param>
		/// <param name="CreatedUtc">When the ID was made.</param>
		/// <returns>The phone number and email address of the basic ID, with the time it was made, or null when the ID is not
		/// the basic ID.</returns>
		public static KycContactConfirmation? BasicIdConfirmation(bool IsApproved, IEnumerable<KeyValuePair<string, string>>? Properties,
			DateTime CreatedUtc)
		{
			if (!IsApproved || Properties is null)
				return null;

			string Phone = string.Empty;
			string EMail = string.Empty;

			foreach (KeyValuePair<string, string> Property in Properties)
			{
				if (string.IsNullOrWhiteSpace(Property.Key) || string.IsNullOrWhiteSpace(Property.Value))
					continue;

				string Name = Property.Key.Trim();
				if (personalClaims.Contains(Name))
					return null;

				if (string.Equals(Name, PhoneClaim, StringComparison.OrdinalIgnoreCase))
					Phone = Property.Value.Trim();
				else if (string.Equals(Name, EMailClaim, StringComparison.OrdinalIgnoreCase))
					EMail = Property.Value.Trim();
			}

			return new KycContactConfirmation(Phone, EMail, ToUtc(CreatedUtc));
		}

		/// <summary>
		/// Gets if a review is the server's rejection of an application whose phone number or email address could not be
		/// confirmed: it names the phone number or the email address with the reason code <see cref="RejectionCode"/>.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <returns>If it is such a rejection.</returns>
		public static bool IsContactRejection([NotNullWhen(true)] ApplicationReview? Review)
		{
			if (Review?.InvalidClaimDetails is null)
				return false;

			foreach (ApplicationReviewClaimDetail Detail in Review.InvalidClaimDetails)
			{
				if (Detail is not null && IsContactClaim(Detail.Claim) && IsRejectionCode(Detail.ReasonCode))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Gets if a review rejects one detail of an application because the phone number or email address could not be
		/// confirmed. Codes, not a change in the form, deal with such a detail, so it never counts as something left to fix.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <param name="Mapping">The detail the review names, such as <c>PHONE</c>.</param>
		/// <returns>If the review names that detail, as the phone number or the email address, with <see cref="RejectionCode"/>.</returns>
		public static bool IsContactRejectionOf(ApplicationReview? Review, string? Mapping)
		{
			if (Review?.InvalidClaimDetails is null || Mapping is null || !IsContactClaim(Mapping))
				return false;

			string Name = Mapping.Trim();
			foreach (ApplicationReviewClaimDetail Detail in Review.InvalidClaimDetails)
			{
				if (Detail is not null &&
					string.Equals(Detail.Claim?.Trim(), Name, StringComparison.OrdinalIgnoreCase) &&
					IsRejectionCode(Detail.ReasonCode))
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>
		/// Gets if a review rejects an application only because its phone number or email address could not be confirmed:
		/// it is such a rejection (<see cref="IsContactRejection"/>), and it names no other detail and no photo. The user then
		/// only confirms the phone number and email address again; nothing in the form needs changing.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <returns>If the phone number and the email address are all the review names.</returns>
		public static bool IsOnlyContactRejection([NotNullWhen(true)] ApplicationReview? Review)
		{
			if (!IsContactRejection(Review))
				return false;

			if (Review.InvalidPhotoDetails?.Length > 0)
				return false;

			foreach (string Photo in Review.InvalidPhotos ?? Array.Empty<string>())
			{
				if (!string.IsNullOrWhiteSpace(Photo))
					return false;
			}

			foreach (string Claim in Review.InvalidClaims ?? Array.Empty<string>())
			{
				if (!string.IsNullOrWhiteSpace(Claim) && !IsContactClaim(Claim))
					return false;
			}

			foreach (ApplicationReviewClaimDetail Detail in Review.InvalidClaimDetails)
			{
				if (Detail is not null && !string.IsNullOrWhiteSpace(Detail.Claim) && !IsContactClaim(Detail.Claim))
					return false;
			}

			return true;
		}

		/// <summary>
		/// Gets if two phone numbers are the same, as the server compares them: character by character, ignoring only spaces
		/// around them. A number written with separators is another number. Two missing numbers are the same.
		/// </summary>
		/// <param name="First">One number.</param>
		/// <param name="Second">The other number.</param>
		/// <returns>If they are the same.</returns>
		public static bool SamePhone(string? First, string? Second)
		{
			return SameExactly(First, Second);
		}

		/// <summary>
		/// Gets if two email addresses are the same, as the server compares them: character by character and with case,
		/// ignoring only spaces around them. Two missing addresses are the same.
		/// </summary>
		/// <param name="First">One address.</param>
		/// <param name="Second">The other address.</param>
		/// <returns>If they are the same.</returns>
		public static bool SameEMail(string? First, string? Second)
		{
			return SameExactly(First, Second);
		}

		/// <summary>
		/// Gets if something kept for an account belongs to the account in use. Both must be known; an account that is not
		/// known never matches.
		/// </summary>
		/// <param name="Kept">The account it was kept for.</param>
		/// <param name="Current">The account in use, as its bare address.</param>
		/// <returns>If they are the same account.</returns>
		public static bool SameAccount(string? Kept, string? Current)
		{
			if (string.IsNullOrWhiteSpace(Kept) || string.IsNullOrWhiteSpace(Current))
				return false;

			return string.Equals(Kept.Trim(), Current.Trim(), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Writes what the phone keeps about one phone number or email address, or about a rejection: the time, the account,
		/// and the number or address.
		/// </summary>
		/// <param name="Account">The account in use, as its bare address, or an empty string when it is not known.</param>
		/// <param name="Value">The phone number or email address, or an empty string.</param>
		/// <param name="Utc">When it was confirmed or rejected.</param>
		/// <returns>The text to keep.</returns>
		public static string Encode(string? Account, string? Value, DateTime Utc)
		{
			return ToUtc(Utc).Ticks.ToString(CultureInfo.InvariantCulture) + valueSeparator + AccountPartOf(Account) + valueSeparator +
				(Value?.Trim() ?? string.Empty);
		}

		/// <summary>
		/// Reads what the phone kept about one phone number or email address, or about a rejection (<see cref="Encode"/>).
		/// </summary>
		/// <param name="Kept">The text kept, if any.</param>
		/// <param name="Account">The account it was kept for, or an empty string.</param>
		/// <param name="Value">The phone number or email address, or an empty string.</param>
		/// <param name="Utc">When it was confirmed or rejected, in UTC.</param>
		/// <returns>If the text could be read.</returns>
		public static bool TryDecode(string? Kept, out string Account, out string Value, out DateTime Utc)
		{
			Account = string.Empty;
			Value = string.Empty;
			Utc = default;

			if (string.IsNullOrEmpty(Kept))
				return false;

			int First = Kept.IndexOf(valueSeparator);
			if (First <= 0)
				return false;

			int Second = Kept.IndexOf(valueSeparator, First + 1);
			if (Second < 0)
				return false;

			if (!long.TryParse(Kept.AsSpan(0, First), NumberStyles.None, CultureInfo.InvariantCulture, out long Ticks) ||
				Ticks < DateTime.MinValue.Ticks ||
				Ticks > DateTime.MaxValue.Ticks)
			{
				return false;
			}

			Utc = new DateTime(Ticks, DateTimeKind.Utc);
			Account = Kept[(First + 1)..Second];
			Value = Kept[(Second + 1)..];
			return true;
		}

		/// <summary>
		/// Puts together what the phone kept about the phone number and the email address, for the account in use. Both must
		/// have been kept for that account; the time is then the earlier of the two.
		/// </summary>
		/// <param name="KeptPhone">What was kept about the phone number, if anything.</param>
		/// <param name="KeptEMail">What was kept about the email address, if anything.</param>
		/// <param name="Account">The account in use, as its bare address.</param>
		/// <returns>The phone number and email address with their time, or null when either is missing, can't be read or was
		/// kept for another account.</returns>
		public static KycContactConfirmation? Combine(string? KeptPhone, string? KeptEMail, string? Account)
		{
			if (!TryDecode(KeptPhone, out string PhoneAccount, out string Phone, out DateTime PhoneUtc) ||
				!TryDecode(KeptEMail, out string EMailAccount, out string EMail, out DateTime EMailUtc) ||
				!SameAccount(PhoneAccount, AccountPartOf(Account)) ||
				!SameAccount(EMailAccount, AccountPartOf(Account)))
			{
				return null;
			}

			return new KycContactConfirmation(Phone, EMail, PhoneUtc < EMailUtc ? PhoneUtc : EMailUtc);
		}

		/// <summary>
		/// Reads when the server last rejected an application of the account in use because its phone number or email address
		/// could not be confirmed (<see cref="Encode"/>).
		/// </summary>
		/// <param name="Kept">The text kept, if any.</param>
		/// <param name="Account">The account in use, as its bare address.</param>
		/// <returns>The time, in UTC, or null when none is kept for that account.</returns>
		public static DateTime? RejectionOf(string? Kept, string? Account)
		{
			if (!TryDecode(Kept, out string KeptAccount, out _, out DateTime Utc) || !SameAccount(KeptAccount, AccountPartOf(Account)))
				return null;

			return Utc;
		}

		/// <summary>
		/// Gets the later of the time a rejection was already known and the time of a rejection seen now.
		/// </summary>
		/// <param name="KnownUtc">The rejection already known, if any.</param>
		/// <param name="SeenUtc">The rejection seen now.</param>
		/// <returns>The later of the two, in UTC.</returns>
		public static DateTime LaterRejection(DateTime? KnownUtc, DateTime SeenUtc)
		{
			DateTime Seen = ToUtc(SeenUtc);
			if (!KnownUtc.HasValue)
				return Seen;

			DateTime Known = ToUtc(KnownUtc.Value);
			return Known > Seen ? Known : Seen;
		}

		/// <summary>
		/// Gets a moment in UTC. A moment without a time zone is taken to be in UTC already, as the server sends it.
		/// </summary>
		/// <param name="Value">The moment.</param>
		/// <returns>The moment in UTC.</returns>
		public static DateTime ToUtc(DateTime Value)
		{
			return Value.Kind switch
			{
				DateTimeKind.Utc => Value,
				DateTimeKind.Local => Value.ToUniversalTime(),
				_ => DateTime.SpecifyKind(Value, DateTimeKind.Utc)
			};
		}

		/// <summary>
		/// Gets if a detail of an application is its phone number or its email address.
		/// </summary>
		/// <param name="Claim">The detail's name.</param>
		/// <returns>If it is the phone number or the email address.</returns>
		private static bool IsContactClaim([NotNullWhen(true)] string? Claim)
		{
			if (Claim is null)
				return false;

			string Name = Claim.Trim();
			return string.Equals(Name, PhoneClaim, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(Name, EMailClaim, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if a reason code is the one the server gives a phone number or email address that could not be confirmed.
		/// </summary>
		/// <param name="ReasonCode">The reason code, if any.</param>
		/// <returns>If it is <see cref="RejectionCode"/>.</returns>
		private static bool IsRejectionCode(string? ReasonCode)
		{
			return string.Equals(ReasonCode?.Trim(), RejectionCode, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets an account as it is kept: trimmed, and without the separator, which an address may hold in its user name.
		/// </summary>
		/// <param name="Account">The account, as its bare address, if known.</param>
		/// <returns>The account as it is kept, or an empty string.</returns>
		private static string AccountPartOf(string? Account)
		{
			return (Account?.Trim() ?? string.Empty).Replace(valueSeparator, '_');
		}

		/// <summary>
		/// Gets if two values are the same character by character, ignoring only spaces around them.
		/// </summary>
		/// <param name="First">One value.</param>
		/// <param name="Second">The other value.</param>
		/// <returns>If they are the same. Two missing values are the same.</returns>
		private static bool SameExactly(string? First, string? Second)
		{
			return string.Equals(First?.Trim() ?? string.Empty, Second?.Trim() ?? string.Empty, StringComparison.Ordinal);
		}
	}
}
