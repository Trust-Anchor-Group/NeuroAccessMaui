using NeuroAccessMaui.UI.Pages.Identity;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.Services.Contacts
{
	/// <summary>
	/// Keeps the user's yeses to becoming contacts with someone who asked for the user's ID, in the settings, so they last
	/// until the app starts again. The rules are in <see cref="ContactPairingRules"/>.
	/// </summary>
	public static class ContactPairings
	{
		private static readonly SemaphoreSlim gate = new(1, 1);

		/// <summary>
		/// Keeps a yes, given when the user shared their ID with the other person, after confirming who they are.
		/// </summary>
		/// <param name="BareJid">The other person's chat address.</param>
		/// <param name="LegalId">The ID number of the ID that came with their request for the user's ID.</param>
		/// <param name="SharedId">The ID number of the user's own ID, which the user shared with them.</param>
		/// <returns>A task that completes when the yes is kept.</returns>
		public static async Task AddAsync(string BareJid, string LegalId, string SharedId)
		{
			string SettingsKey = "Contacts.Pairings." + ContactStore.Owner;
			await gate.WaitAsync();
			try
			{
				DateTime Now = DateTime.UtcNow;
				List<ContactPairing> Kept = ContactPairingRules.Parse(await ServiceRef.SettingsService.RestoreStringState(SettingsKey));
				List<ContactPairing> Next = ContactPairingRules.Add(Kept, new ContactPairing(BareJid, LegalId, Now, SharedId), Now);

				await ServiceRef.SettingsService.SaveState(SettingsKey, ContactPairingRules.Serialize(Next));
			}
			finally
			{
				gate.Release();
			}
		}

		/// <summary>
		/// Drops the yes for a chat address, if any, as when the user removes or blocks the person, or answers their request
		/// another way.
		/// </summary>
		/// <param name="BareJid">The chat address whose yes goes.</param>
		/// <returns>A task that completes when the yes is dropped.</returns>
		public static async Task RemoveAsync(string BareJid)
		{
			string SettingsKey = "Contacts.Pairings." + ContactStore.Owner;
			await gate.WaitAsync();
			try
			{
				List<ContactPairing> Kept = ContactPairingRules.Parse(await ServiceRef.SettingsService.RestoreStringState(SettingsKey));
				if (Kept.Count == 0)
					return;

				List<ContactPairing> Left = ContactPairingRules.Without(Kept, BareJid, DateTime.UtcNow);
				if (Left.Count != Kept.Count)
					await ServiceRef.SettingsService.SaveState(SettingsKey, ContactPairingRules.Serialize(Left));
			}
			finally
			{
				gate.Release();
			}
		}

		/// <summary>
		/// Takes the yes for a contact request, if there is one: from the same chat address, with the same ID, checked and
		/// current. A yes is used once.
		/// </summary>
		/// <param name="FromBareJid">The chat address the request comes from.</param>
		/// <param name="CheckedIdentity">The ID that came with the request, only if it was checked: signed, and with the
		/// sender's own chat address. Null for none.</param>
		/// <returns>The yes, or null when the request waits for the user.</returns>
		public static async Task<ContactPairing?> TakeAsync(string FromBareJid, LegalIdentity? CheckedIdentity)
		{
			if (CheckedIdentity is null)
				return null;

			bool IsCurrent = ReceivedIdCheck.IsCurrent(CheckedIdentity);

			string SettingsKey = "Contacts.Pairings." + ContactStore.Owner;
			await gate.WaitAsync();
			try
			{
				List<ContactPairing> Kept = ContactPairingRules.Parse(await ServiceRef.SettingsService.RestoreStringState(SettingsKey));
				if (Kept.Count == 0)
					return null;

				ContactPairing? Found = ContactPairingRules.Take(Kept, FromBareJid, CheckedIdentity.Id, IsCurrent, DateTime.UtcNow,
					out List<ContactPairing> Left);

				if (Left.Count != Kept.Count)
					await ServiceRef.SettingsService.SaveState(SettingsKey, ContactPairingRules.Serialize(Left));

				return Found;
			}
			finally
			{
				gate.Release();
			}
		}
	}
}
