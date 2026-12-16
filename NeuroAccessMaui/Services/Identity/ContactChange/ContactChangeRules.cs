using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// Decides how a change of the phone number or email address works: how the new phone number is written, which country
	/// the new ID gets, what the page shows, and what the app does next with a change it kept.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can link it.</para>
	/// <para>The provider approves a new basic ID by itself only when its phone number starts with the calling code of its
	/// country, and when the phone number and email address were confirmed with codes from the network the account last
	/// signed in from. So the new ID's country follows the phone number, and both details get fresh codes.</para>
	/// </remarks>
	public static class ContactChangeRules
	{
		/// <summary>
		/// The fewest digits a phone number has, after its calling code.
		/// </summary>
		public const int MinPhoneDigits = 4;

		/// <summary>
		/// The code the provider gives when the phone number or email address could not be confirmed with the codes.
		/// </summary>
		public const string CodesReasonCode = "EMailOrPhoneInvalid";

		/// <summary>
		/// The code the provider gives when it gives no IDs for the country.
		/// </summary>
		public const string CountryReasonCode = "CountryNotSupported";

		/// <summary>
		/// Sweden's calling code. Swedish numbers are often typed with the leading zero of the domestic form, which is dropped.
		/// </summary>
		private const string swedishDialCode = "46";

		private static readonly Regex eMailFormat = new("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

		/// <summary>
		/// Gets a phone number in international form, as sign-up writes it: a plus, the calling code and the digits. The
		/// leading zero of a Swedish number is dropped.
		/// </summary>
		/// <param name="DialCode">The country's calling code, without a plus.</param>
		/// <param name="Digits">The digits typed after the calling code.</param>
		/// <returns>The number.</returns>
		public static string FullPhoneNumber(string DialCode, string Digits)
		{
			string Clean = Digits?.Trim() ?? string.Empty;
			if (DialCode == swedishDialCode)
				Clean = Clean.TrimStart('0');

			return "+" + DialCode + Clean;
		}

		/// <summary>
		/// Gets if what was typed after the calling code is only digits.
		/// </summary>
		/// <param name="Digits">What was typed.</param>
		/// <returns>If it is only digits.</returns>
		public static bool IsDigitsOnly(string Digits)
		{
			return Digits.All(char.IsAsciiDigit);
		}

		/// <summary>
		/// Gets if what was typed after the calling code is long enough.
		/// </summary>
		/// <param name="Digits">What was typed.</param>
		/// <returns>If it has at least <see cref="MinPhoneDigits"/> characters.</returns>
		public static bool IsLongEnough(string Digits)
		{
			return Digits.Length >= MinPhoneDigits;
		}

		/// <summary>
		/// Gets if an email address has the form sign-up accepts.
		/// </summary>
		/// <param name="EMail">The address.</param>
		/// <returns>If it looks like an email address.</returns>
		public static bool IsEMail(string EMail)
		{
			return eMailFormat.IsMatch(EMail.Trim());
		}

		/// <summary>
		/// Gets if a phone number starts with a calling code, as the provider checks it against the ID's country.
		/// </summary>
		/// <param name="Phone">The number, in international form.</param>
		/// <param name="DialCode">The calling code, without a plus.</param>
		/// <returns>If the number starts with a plus and the code.</returns>
		public static bool MatchesDialCode(string Phone, string DialCode)
		{
			return !string.IsNullOrEmpty(DialCode) && Phone.StartsWith("+" + DialCode, StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets the countries a phone number can belong to by its calling code. Several countries can share a code, such as
		/// +1, so all of them that have the longest matching code are given.
		/// </summary>
		/// <param name="Phone">The number, in international form.</param>
		/// <param name="DialCodes">Each country's two-letter code, with its calling code.</param>
		/// <returns>The two-letter codes of the countries, in the order given, or none.</returns>
		public static IReadOnlyList<string> CountriesOf(string Phone, IEnumerable<KeyValuePair<string, string>> DialCodes)
		{
			int Longest = 0;
			List<string> Found = [];

			foreach (KeyValuePair<string, string> Country in DialCodes)
			{
				if (!MatchesDialCode(Phone, Country.Value))
					continue;

				if (Country.Value.Length > Longest)
				{
					Longest = Country.Value.Length;
					Found.Clear();
				}

				if (Country.Value.Length == Longest)
					Found.Add(Country.Key);
			}

			return Found;
		}

		/// <summary>
		/// Decides the country of the new ID when the phone number stays as it is, as when only the email address changes. The
		/// ID's country is kept when the number starts with its calling code, and else the number's country is used. When the
		/// number's code is shared by several countries, or the number has none, the user chooses.
		/// </summary>
		/// <param name="Phone">The phone number the new ID carries, or an empty string.</param>
		/// <param name="IdCountry">The country of the ID in use, or an empty string.</param>
		/// <param name="IdCountryDialCode">The calling code of the ID's country, or an empty string.</param>
		/// <param name="PhoneCountries">The countries the phone number can belong to, from <see cref="CountriesOf"/>.</param>
		/// <returns>The two-letter code of the country, or an empty string when the user has to choose.</returns>
		public static string CountryForKeptPhone(string Phone, string IdCountry, string IdCountryDialCode, IReadOnlyList<string> PhoneCountries)
		{
			if (string.IsNullOrEmpty(Phone))
				return IdCountry;

			if (!string.IsNullOrEmpty(IdCountry) && MatchesDialCode(Phone, IdCountryDialCode))
				return IdCountry;

			return PhoneCountries.Count == 1 ? PhoneCountries[0] : string.Empty;
		}

		/// <summary>
		/// Gets if the new ID gets another country than the ID in use, so the user is told before anything is sent.
		/// </summary>
		/// <param name="NewCountry">The new ID's country.</param>
		/// <param name="IdCountry">The country of the ID in use, or an empty string when it has none.</param>
		/// <returns>If both are known and differ.</returns>
		public static bool ChangesCountry(string NewCountry, string IdCountry)
		{
			return !string.IsNullOrEmpty(NewCountry) && !string.IsNullOrEmpty(IdCountry) &&
				!string.Equals(NewCountry, IdCountry, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if the new phone number or email address is the one the ID already has, so there is nothing to change.
		/// </summary>
		/// <param name="Kind">What is changed.</param>
		/// <param name="New">The new value. A phone number is in international form.</param>
		/// <param name="Current">The ID's value, or an empty string.</param>
		/// <returns>If they are the same. Email addresses are compared without regard to case.</returns>
		public static bool IsSameValue(ContactChangeKind Kind, string New, string Current)
		{
			StringComparison Comparison = Kind == ContactChangeKind.EMail ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
			return string.Equals(New.Trim(), Current.Trim(), Comparison);
		}

		/// <summary>
		/// Gets if the approved new ID carries exactly the details the change applied for, so it can be taken into use.
		/// </summary>
		/// <param name="Kept">The kept change.</param>
		/// <param name="Phone">The phone number on the approved ID, or null.</param>
		/// <param name="EMail">The email address on the approved ID, or null.</param>
		/// <param name="Country">The country on the approved ID, or null.</param>
		/// <returns>If all three match.</returns>
		public static bool MatchesApplied(KeptContactChange Kept, string? Phone, string? EMail, string? Country)
		{
			return string.Equals(Kept.Phone, Phone?.Trim() ?? string.Empty, StringComparison.Ordinal) &&
				string.Equals(Kept.EMail, EMail?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase) &&
				string.Equals(Kept.Country, Country?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if a kept change still waits for the provider, so no other change can start and Profile says what the details
		/// are changing to.
		/// </summary>
		/// <param name="Stage">How far the change has come.</param>
		/// <returns>If the application was not yet decided.</returns>
		public static bool IsWaiting(ContactChangeStage Stage)
		{
			return Stage is ContactChangeStage.Applied or ContactChangeStage.Sent;
		}

		/// <summary>
		/// Decides what the app does next with a kept change, from how far it came and what the server says about the
		/// application for the new ID.
		/// </summary>
		/// <param name="Stage">How far the change has come.</param>
		/// <param name="Server">What the server says about the application.</param>
		/// <returns>What to do.</returns>
		public static ContactChangeAction ActionOf(ContactChangeStage Stage, ContactChangeServerState Server)
		{
			switch (Stage)
			{
				case ContactChangeStage.Applied:
				case ContactChangeStage.Sent:
					return Server switch
					{
						ContactChangeServerState.Approved => ContactChangeAction.TakeIn,
						ContactChangeServerState.Waiting => Stage == ContactChangeStage.Applied ? ContactChangeAction.MarkReady : ContactChangeAction.None,
						_ => ContactChangeAction.Reject
					};

				case ContactChangeStage.Approved:
					return ContactChangeAction.ReplaceOld;

				default:
					return ContactChangeAction.None;
			}
		}

		/// <summary>
		/// Decides what the page shows.
		/// </summary>
		/// <param name="HasApprovedId">If the user has an approved ID in use.</param>
		/// <param name="HasWaitingApplication">If an application for another ID waits for its provider.</param>
		/// <param name="Stage">How far the change the page follows has come, or null when there is none.</param>
		/// <param name="IsSlow">If the check has taken longer than usual.</param>
		/// <returns>What to show.</returns>
		public static ContactChangeScreen ScreenOf(bool HasApprovedId, bool HasWaitingApplication, ContactChangeStage? Stage, bool IsSlow)
		{
			return Stage switch
			{
				ContactChangeStage.Applied or ContactChangeStage.Sent => IsSlow ? ContactChangeScreen.Slow : ContactChangeScreen.Working,
				ContactChangeStage.Approved or ContactChangeStage.Done => ContactChangeScreen.Approved,
				ContactChangeStage.Rejected => ContactChangeScreen.Rejected,
				_ => !HasApprovedId || HasWaitingApplication ? ContactChangeScreen.Blocked : ContactChangeScreen.Form
			};
		}

		/// <summary>
		/// Gets the user's IDs to mark as replaced once the new ID is in use, besides the one it replaces: every approved
		/// personal ID of the user's own chat address made before the new one, so none with the old phone number, email
		/// address or country is left for the app to go back to later.
		/// </summary>
		/// <remarks>
		/// A number the list holds twice can't be trusted for either copy, so it is left out. Organization IDs are left out
		/// too: they take a review of their own, and contracts may wait for them.
		/// </remarks>
		/// <param name="Listed">The user's IDs as the server lists them.</param>
		/// <param name="NewId">The new ID's number. It is never given.</param>
		/// <param name="NewCreated">When the new ID was made, in UTC, from the copy in use.</param>
		/// <returns>The numbers, in the order listed.</returns>
		public static IReadOnlyList<string> OlderApprovedIds(IEnumerable<ContactChangeListedId> Listed, string NewId,
			DateTime NewCreated)
		{
			List<ContactChangeListedId> All = Listed.ToList();
			HashSet<string> Seen = new(StringComparer.OrdinalIgnoreCase);
			HashSet<string> Twice = new(StringComparer.OrdinalIgnoreCase);

			foreach (ContactChangeListedId Item in All)
			{
				string Clean = Item.Id?.Trim() ?? string.Empty;
				if (Clean.Length > 0 && !Seen.Add(Clean))
					Twice.Add(Clean);
			}

			List<string> Found = [];

			foreach (ContactChangeListedId Item in All)
			{
				string Clean = Item.Id?.Trim() ?? string.Empty;
				if (Clean.Length == 0 || Twice.Contains(Clean) || !Item.IsApproved || !Item.IsOwnAddress || Item.IsOrganization ||
					Item.Created >= NewCreated || string.Equals(Clean, NewId.Trim(), StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				Found.Add(Clean);
			}

			return Found;
		}

		/// <summary>
		/// Gets why the provider turned the new ID down, from the codes in its review.
		/// </summary>
		/// <param name="ReasonCodes">The codes of the details it found wrong and of its errors.</param>
		/// <returns>The reason the user is told. The country comes first, since new codes don't help with it.</returns>
		public static ContactChangeRejection RejectionOf(IEnumerable<string?> ReasonCodes)
		{
			bool Codes = false;

			foreach (string? Code in ReasonCodes)
			{
				if (string.Equals(Code, CountryReasonCode, StringComparison.OrdinalIgnoreCase))
					return ContactChangeRejection.Country;

				if (string.Equals(Code, CodesReasonCode, StringComparison.OrdinalIgnoreCase))
					Codes = true;
			}

			return Codes ? ContactChangeRejection.Codes : ContactChangeRejection.Other;
		}
	}
}
