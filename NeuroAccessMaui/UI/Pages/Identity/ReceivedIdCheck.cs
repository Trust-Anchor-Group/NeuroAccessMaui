using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Services;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Runtime.Settings;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Checks an ID that arrives from someone else, such as one in a chat message, a scanned code or an answer to a request,
	/// before the app shows, names or stores it as an ID, downloads its files, or offers to send anything to its address.
	/// </summary>
	/// <remarks>
	/// <para>
	/// <see cref="CheckAsync"/> finds out if the ID is authentic, whatever its state: its own and its provider's signatures
	/// check out, and its number and chat address are its provider's (<see cref="AttachedIdRules.IsIssuedBy"/>). Its files are
	/// never downloaded for the check, since a file's address is not signed, and a server that asks the app to sign in for a
	/// file gets a signature with the user's keys. <see cref="IsValidAsync"/> also needs the ID to be approved and valid now.
	/// </para>
	/// <para>
	/// A check that finds the ID authentic is recorded in the app's settings (Waher <see cref="RuntimeSettings"/>, in the app's
	/// own database, key <c>IdChecked.&lt;number&gt;</c>), as the copy's fingerprint and the time, by
	/// <see cref="IdCheckRules"/>. When the app can't check, for example offline, the very same copy then counts as checked
	/// before. A check that fails, or doesn't finish in time, never passes.
	/// </para>
	/// </remarks>
	public static class ReceivedIdCheck
	{
		/// <summary>
		/// How long a check may take before the ID is taken as not checked.
		/// </summary>
		private static readonly TimeSpan checkTimeout = TimeSpan.FromSeconds(20);

		/// <summary>
		/// Finds out if an ID from someone else is authentic, whatever its state, and records it when it is.
		/// </summary>
		/// <param name="Identity">The ID, if any.</param>
		/// <returns>What the check found, and when the copy was last found authentic, or <see cref="DateTime.MinValue"/>.</returns>
		public static async Task<(IdCheck Check, DateTime LastCheckedUtc)> CheckAsync(LegalIdentity? Identity)
		{
			if (Identity is null || !AttachedIdRules.IsIssuedBy(Identity.Id, Identity.Provider, Identity.GetJid()))
				return (IdCheck.NotAuthentic, DateTime.MinValue);

			string Fingerprint = FingerprintOf(Identity);
			bool? SignaturesValid = await SignaturesValidAsync(Identity);

			if (SignaturesValid == true)
			{
				DateTime Now = DateTime.UtcNow;
				await RememberAsync(Identity.Id, Fingerprint, Now);
				return (IdCheck.Checked, Now);
			}

			DateTime LastCheckedUtc = DateTime.MinValue;
			bool CheckedBefore = SignaturesValid is null &&
				IdCheckRules.IsRecordOf(await ReadRecordAsync(Identity.Id), Fingerprint, out LastCheckedUtc);

			return (IdCheckRules.OutcomeOf(SignaturesValid, true, CheckedBefore), LastCheckedUtc);
		}

		/// <summary>
		/// Checks that an ID from someone else is authentic and can be used now: approved, valid now, its signatures check out
		/// with its provider's key as the provider itself gave it, and its number and chat address are its provider's. Its files
		/// are not downloaded.
		/// </summary>
		/// <param name="Identity">The ID, if any.</param>
		/// <returns>If the ID is authentic and current.</returns>
		public static async Task<bool> IsValidAsync(LegalIdentity? Identity)
		{
			if (Identity is null || !AttachedIdRules.IsIssuedBy(Identity.Id, Identity.Provider, Identity.GetJid()))
				return false;

			try
			{
				IdentityStatus Status = await ServiceRef.XmppService.ValidateIdentity(Identity).WaitAsync(checkTimeout);
				return AttachedIdRules.IsGenuine(Status == IdentityStatus.Valid, Identity.Id, Identity.Provider, Identity.GetJid());
			}
			catch (TimeoutException)
			{
				return false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Gets if an ID from someone else is approved and valid now, by its own state and dates. Use it only on an ID found
		/// authentic.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>If it is current.</returns>
		public static bool IsCurrent(LegalIdentity Identity)
		{
			return IdCheckRules.IsCurrent(Identity.State == IdentityState.Approved, Identity.From.ToUniversalTime(),
				Identity.To.ToUniversalTime(), DateTime.UtcNow);
		}

		/// <summary>
		/// Reads an ID by its number from the provider named in the number, over the user's server, never from the copies kept
		/// with the contacts. The provider gives someone else's ID only to those the owner has let see it. The copy is used, and
		/// recorded as checked, only when its signatures check out like any other ID's, as an answer could come from anyone.
		/// </summary>
		/// <param name="LegalId">The ID's number.</param>
		/// <returns>The provider's copy, or null when the provider gives none, or one with another number, or one that doesn't
		/// hold together with it.</returns>
		public static async Task<LegalIdentity?> FromProviderAsync(string? LegalId)
		{
			if (string.IsNullOrEmpty(LegalId) || AttachedIdRules.ProviderOf(LegalId) is null || !ServiceRef.XmppService.IsOnline)
				return null;

			try
			{
				LegalIdentity? Copy = await ServiceRef.XmppService.GetLegalIdentityFromProvider(LegalId).WaitAsync(checkTimeout);
				if (!IsProviderCopy(LegalId, Copy) || await SignaturesValidAsync(Copy) != true)
					return null;

				await RememberAsync(Copy.Id, FingerprintOf(Copy), DateTime.UtcNow);
				return Copy;
			}
			catch (Exception Ex) when (Ex is ForbiddenException or ItemNotFoundException or TimeoutException)
			{
				// Someone else's ID is open to the user only once they have said yes. Normal, so not logged.
				return null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Gets if an ID read from its provider by number is the one asked for: it has that number, and it holds together with
		/// its provider.
		/// </summary>
		/// <param name="LegalId">The number asked for.</param>
		/// <param name="Copy">The ID the provider gave, if any.</param>
		/// <returns>If it is the provider's copy of that ID.</returns>
		public static bool IsProviderCopy(string? LegalId, [NotNullWhen(true)] LegalIdentity? Copy)
		{
			return Copy is not null && !string.IsNullOrEmpty(LegalId) &&
				string.Equals(Copy.Id, LegalId, StringComparison.OrdinalIgnoreCase) &&
				AttachedIdRules.IsIssuedBy(Copy.Id, Copy.Provider, Copy.GetJid());
		}

		/// <summary>
		/// Records that a copy of an ID came from a source the app trusts as the ID's own, such as the user's own provider
		/// listing the user's older IDs, so the copy counts as checked before while the app is offline.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>A task that completes when the record is kept.</returns>
		public static Task RememberCheckedAsync(LegalIdentity Identity)
		{
			return RememberAsync(Identity.Id, FingerprintOf(Identity), DateTime.UtcNow);
		}

		/// <summary>
		/// Gets the fingerprint of a copy of an ID: a hash of everything its signatures cover, and the signatures.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The fingerprint.</returns>
		public static string FingerprintOf(LegalIdentity Identity)
		{
			StringBuilder Xml = new();
			Identity.Serialize(Xml, false, true, true, true, true, true, false);

			return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Xml.ToString())));
		}

		/// <summary>
		/// Checks an ID's own and its provider's signatures, whatever its state and dates.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>True or false when they were checked, or null when the check couldn't run: offline, the provider didn't
		/// answer, or it took too long.</returns>
		private static async Task<bool?> SignaturesValidAsync(LegalIdentity Identity)
		{
			if (!ServiceRef.XmppService.IsOnline)
				return null;

			try
			{
				IdentityStatus Status = await ServiceRef.XmppService.ValidateIdentitySignatures(Identity).WaitAsync(checkTimeout);

				return Status switch
				{
					IdentityStatus.Valid => true,
					IdentityStatus.NoProviderPublicKey or IdentityStatus.NoResponse => null,
					_ => false
				};
			}
			catch (TimeoutException)
			{
				return null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Keeps the record that a copy of an ID was found authentic, unless a fresh record of the same copy is kept already.
		/// </summary>
		/// <param name="LegalId">The ID's number.</param>
		/// <param name="Fingerprint">The copy's fingerprint.</param>
		/// <param name="CheckedUtc">When it was found authentic.</param>
		/// <returns>A task that completes when the record is kept.</returns>
		private static async Task RememberAsync(string LegalId, string Fingerprint, DateTime CheckedUtc)
		{
			try
			{
				if (IdCheckRules.NeedsNewRecord(await ReadRecordAsync(LegalId), Fingerprint, CheckedUtc))
					await RuntimeSettings.SetAsync(IdCheckRules.RecordKeyOf(LegalId), IdCheckRules.RecordOf(Fingerprint, CheckedUtc));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Reads the record kept for an ID, if any.
		/// </summary>
		/// <param name="LegalId">The ID's number.</param>
		/// <returns>The record, or null.</returns>
		private static async Task<string?> ReadRecordAsync(string LegalId)
		{
			try
			{
				return await RuntimeSettings.GetAsync(IdCheckRules.RecordKeyOf(LegalId), string.Empty);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}
	}
}
