using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Waher.Runtime.Settings;

namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// Keeps, on the phone and for the account in use, the change of the phone number or email address that is under way, so
	/// a change the app was closed in the middle of goes on where it was left. Only one change is kept at a time.
	/// </summary>
	/// <remarks>
	/// The change is kept as JSON in the app's settings (Waher <see cref="RuntimeSettings"/>, key <c>ContactChange.Kept</c>).
	/// A failure to read or write is logged: a change that can't be read is taken as none, and the server still holds the
	/// application.
	/// </remarks>
	public static class ContactChangeStore
	{
		private const string keptSetting = "ContactChange.Kept";

		/// <summary>
		/// Reads the change kept for the account in use.
		/// </summary>
		/// <returns>The change, or null when none is kept for the account in use or it can't be read.</returns>
		public static async Task<KeptContactChange?> LoadAsync()
		{
			try
			{
				string Json = await RuntimeSettings.GetAsync(keptSetting, string.Empty);
				if (string.IsNullOrWhiteSpace(Json))
					return null;

				KeptContactChange? Kept = JsonSerializer.Deserialize<KeptContactChange>(Json);
				if (Kept is null || string.IsNullOrWhiteSpace(Kept.ApplicationId))
					return null;

				return string.Equals(Kept.Account, AccountKey(), StringComparison.OrdinalIgnoreCase) ? Kept : null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "ContactChange.Load"));
				return null;
			}
		}

		/// <summary>
		/// Keeps a change for the account in use, in place of the one kept before.
		/// </summary>
		/// <param name="Kept">The change. Its account is set to the account in use.</param>
		/// <returns>If it was kept. A failure is logged.</returns>
		public static async Task<bool> SaveAsync(KeptContactChange Kept)
		{
			try
			{
				string Json = JsonSerializer.Serialize(Kept with { Account = AccountKey() });
				await RuntimeSettings.SetAsync(keptSetting, Json);
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "ContactChange.Save"));
				return false;
			}
		}

		/// <summary>
		/// Forgets the kept change.
		/// </summary>
		/// <returns>A task that completes when it is forgotten, or the failure was logged.</returns>
		public static async Task ClearAsync()
		{
			try
			{
				await RuntimeSettings.DeleteAsync(keptSetting);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "ContactChange.Clear"));
			}
		}

		/// <summary>
		/// Gets the account in use, as its bare address.
		/// </summary>
		/// <returns>The address, or an empty string when no account is known.</returns>
		private static string AccountKey()
		{
			string? Account = ServiceRef.TagProfile.Account;
			string? Domain = ServiceRef.TagProfile.Domain;
			if (!string.IsNullOrWhiteSpace(Account) && !string.IsNullOrWhiteSpace(Domain))
				return Account.Trim() + "@" + Domain.Trim();

			return ServiceRef.XmppService.BareJid?.Trim() ?? string.Empty;
		}
	}
}
