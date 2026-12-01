using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NeuroAccessMaui.Services.Identity;
using Waher.Networking.XMPP.Contracts;
using Waher.Runtime.Settings;
using Waher.Security;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Keeps, on the phone and for the account in use, the phone number and email address with the time of the codes the
	/// verification service accepted, first as pending and then, once an application was sent with them, as confirmed; and
	/// when the server last rejected an application because they could not be confirmed. The decisions are made by
	/// <see cref="KycContactRules"/>; this class only reads and writes what is kept.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Pending values are written when the sign-up and reverify steps accept a code, and when both codes asked for right
	/// before an application is sent are accepted. They are promoted to confirmed only after an application with the same
	/// phone number and email address was sent while they were fresh (<see cref="PromotePendingAsync"/>). Nothing else
	/// writes them, and they are never taken from a Personal ID. Everything is kept with the account's bare address, and
	/// what was kept for another account is ignored.
	/// </para>
	/// <para>
	/// A failure to read or write is logged and never stops what the user does: without a confirmation the basic ID's time
	/// is used, or the time is unknown, and an unknown time asks for codes.
	/// </para>
	/// </remarks>
	public static class KycContactStore
	{
		private const string phoneSetting = "KycContact.Phone";
		private const string eMailSetting = "KycContact.EMail";
		private const string pendingPhoneSetting = "KycContact.PendingPhone";
		private const string pendingEMailSetting = "KycContact.PendingEMail";
		private const string rejectedSetting = "KycContact.Rejected";

		/// <summary>
		/// Keeps that a code for a phone number was accepted, as pending.
		/// </summary>
		/// <param name="Phone">The phone number, in international form.</param>
		/// <param name="AcceptedUtc">When the code was accepted.</param>
		/// <returns>A task that completes when it is kept, or the failure was logged.</returns>
		public static Task SavePendingPhoneAsync(string Phone, DateTime AcceptedUtc)
		{
			return SaveAsync(pendingPhoneSetting, Phone, AcceptedUtc);
		}

		/// <summary>
		/// Keeps that a code for an email address was accepted, as pending.
		/// </summary>
		/// <param name="EMail">The email address.</param>
		/// <param name="AcceptedUtc">When the code was accepted.</param>
		/// <returns>A task that completes when it is kept, or the failure was logged.</returns>
		public static Task SavePendingEMailAsync(string EMail, DateTime AcceptedUtc)
		{
			return SaveAsync(pendingEMailSetting, EMail, AcceptedUtc);
		}

		/// <summary>
		/// Reads the confirmed phone number and email address of the account in use: codes that were sent with an application.
		/// </summary>
		/// <returns>The confirmation, or null when none is kept for the account in use or it can't be read.</returns>
		public static Task<KycContactConfirmation?> LoadAsync()
		{
			return LoadPairAsync(phoneSetting, eMailSetting);
		}

		/// <summary>
		/// Reads the pending phone number and email address of the account in use: codes accepted but not yet sent with an
		/// application. Whether they still count is decided by <see cref="KycContactRules.IsPendingFresh"/>.
		/// </summary>
		/// <returns>The pending codes, or null when none are kept for the account in use or they can't be read.</returns>
		public static Task<KycContactConfirmation?> LoadPendingAsync()
		{
			return LoadPairAsync(pendingPhoneSetting, pendingEMailSetting);
		}

		/// <summary>
		/// Makes the pending codes the confirmation, now that an application with the given phone number and email address
		/// was sent, when they are still fresh and confirmed exactly those (<see cref="KycContactRules.PromotionOf"/>). The
		/// pending codes are then let go.
		/// </summary>
		/// <param name="Phone">The phone number the application sent.</param>
		/// <param name="EMail">The email address the application sent.</param>
		/// <returns>A task that completes when the confirmation is kept, nothing was to be kept, or the failure was logged.</returns>
		public static async Task PromotePendingAsync(string? Phone, string? EMail)
		{
			try
			{
				string KeptPhone = await RuntimeSettings.GetAsync(pendingPhoneSetting, string.Empty);
				string KeptEMail = await RuntimeSettings.GetAsync(pendingEMailSetting, string.Empty);
				KycContactConfirmation? Pending = KycContactRules.Combine(KeptPhone, KeptEMail, AccountKey());

				if (KycContactRules.PromotionOf(Pending, Phone, EMail, DateTime.UtcNow) is null)
					return;

				// The pending texts are kept as they are, with their own times and account.
				await RuntimeSettings.SetAsync(phoneSetting, KeptPhone);
				await RuntimeSettings.SetAsync(eMailSetting, KeptEMail);
				await RuntimeSettings.DeleteAsync(pendingPhoneSetting);
				await RuntimeSettings.DeleteAsync(pendingEMailSetting);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ContactPromote"));
			}
		}

		/// <summary>
		/// Keeps that the server rejected an application of the account in use because its phone number or email address
		/// could not be confirmed, so the next application asks for fresh codes until new codes are accepted. A rejection older
		/// than the one already kept changes nothing.
		/// </summary>
		/// <param name="ReviewUtc">When the review that rejected the application was received.</param>
		/// <returns>A task that completes when it is kept, or the failure was logged.</returns>
		public static async Task RecordRejectionAsync(DateTime ReviewUtc)
		{
			try
			{
				DateTime? Known = await LoadRejectionAsync();
				DateTime Later = KycContactRules.LaterRejection(Known, ReviewUtc);
				if (Known.HasValue && Known.Value == Later)
					return;

				await RuntimeSettings.SetAsync(rejectedSetting, KycContactRules.Encode(AccountKey(), string.Empty, Later));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ContactRejection"));
			}
		}

		/// <summary>
		/// Reads when the server last rejected an application of the account in use because its phone number or email address
		/// could not be confirmed.
		/// </summary>
		/// <returns>The time, in UTC, or null when no such rejection is kept for the account in use.</returns>
		public static async Task<DateTime?> LoadRejectionAsync()
		{
			try
			{
				string Kept = await RuntimeSettings.GetAsync(rejectedSetting, string.Empty);
				return KycContactRules.RejectionOf(Kept, AccountKey());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ContactRejection"));
				return null;
			}
		}

		/// <summary>
		/// Gets the confirmation the user's ID gives when it is the basic ID from sign up (<see cref="KycContactRules.BasicIdConfirmation"/>).
		/// </summary>
		/// <param name="Identity">The ID the profile holds, if any.</param>
		/// <returns>The phone number and email address of the basic ID, with the time it was made, or null when the ID is not
		/// the basic ID.</returns>
		public static KycContactConfirmation? BasicIdConfirmation(LegalIdentity? Identity)
		{
			if (Identity is null)
				return null;

			IEnumerable<KeyValuePair<string, string>> Properties = (Identity.Properties ?? Array.Empty<Property>())
				.Where(Item => Item is not null)
				.Select(Item => new KeyValuePair<string, string>(Item.Name ?? string.Empty, Item.Value ?? string.Empty));

			return KycContactRules.BasicIdConfirmation(Identity.State == IdentityState.Approved, Properties, Identity.Created);
		}

		/// <summary>
		/// Decides if an application confirms its phone number and email address with fresh codes before it is sent
		/// (<see cref="KycContactRules.Check"/>), from the pending codes, the confirmation, the basic ID the profile holds when
		/// nothing is confirmed, and the rejections known. A rejection in the application's own review is kept too.
		/// </summary>
		/// <param name="Phone">The phone number the application sends.</param>
		/// <param name="EMail">The email address the application sends.</param>
		/// <param name="Review">The latest review of the application on the phone, if any.</param>
		/// <returns>The decision.</returns>
		public static async Task<KycContactCheck> CheckAsync(string? Phone, string? EMail, ApplicationReview? Review)
		{
			KycContactConfirmation? Pending = await LoadPendingAsync();
			KycContactConfirmation? Kept = await LoadAsync();
			KycContactConfirmation? BasicId = Kept is null ? BasicIdConfirmation(ServiceRef.TagProfile.LegalIdentity) : null;
			DateTime? RejectedUtc = await LoadRejectionAsync();

			if (KycContactRules.IsContactRejection(Review))
			{
				RejectedUtc = KycContactRules.LaterRejection(RejectedUtc, Review.ReceivedUtc);
				await RecordRejectionAsync(Review.ReceivedUtc);
			}

			return KycContactRules.Check(Pending, KycContactRules.LastConfirmation(Kept, BasicId), Phone, EMail, RejectedUtc, DateTime.UtcNow);
		}

		/// <summary>
		/// Gets the account in use, as its bare address: the profile's account and domain, or else the address the chat
		/// client is connected with.
		/// </summary>
		/// <returns>The address, or an empty string when no account is known yet, as during sign-up before the account is made.</returns>
		private static string AccountKey()
		{
			string? Account = ServiceRef.TagProfile.Account;
			string? Domain = ServiceRef.TagProfile.Domain;
			if (!string.IsNullOrWhiteSpace(Account) && !string.IsNullOrWhiteSpace(Domain))
				return Account.Trim() + "@" + Domain.Trim();

			return ServiceRef.XmppService.BareJid?.Trim() ?? string.Empty;
		}

		/// <summary>
		/// Reads a phone number and an email address kept for the account in use.
		/// </summary>
		/// <param name="PhoneKey">The setting the phone number is kept in.</param>
		/// <param name="EMailKey">The setting the email address is kept in.</param>
		/// <returns>The two, with the earlier time, or null when either is missing, can't be read or is another account's.</returns>
		private static async Task<KycContactConfirmation?> LoadPairAsync(string PhoneKey, string EMailKey)
		{
			try
			{
				string KeptPhone = await RuntimeSettings.GetAsync(PhoneKey, string.Empty);
				string KeptEMail = await RuntimeSettings.GetAsync(EMailKey, string.Empty);
				return KycContactRules.Combine(KeptPhone, KeptEMail, AccountKey());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ContactLoad"));
				return null;
			}
		}

		/// <summary>
		/// Keeps one phone number or email address, with the time and the account in use.
		/// </summary>
		/// <param name="Setting">The setting it is kept in.</param>
		/// <param name="Value">The phone number or email address.</param>
		/// <param name="Utc">When its code was accepted.</param>
		/// <returns>A task that completes when it is kept, or the failure was logged.</returns>
		private static async Task SaveAsync(string Setting, string Value, DateTime Utc)
		{
			try
			{
				await RuntimeSettings.SetAsync(Setting, KycContactRules.Encode(AccountKey(), Value, Utc));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ContactSave"));
			}
		}
	}
}
