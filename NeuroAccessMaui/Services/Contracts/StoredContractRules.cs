namespace NeuroAccessMaui.Services.Contracts
{
	/// <summary>
	/// Identifies the user's signatures on a saved contract, including signatures made before an ID renewal.
	/// </summary>
	internal static class StoredContractRules
	{
		/// <summary>
		/// Matches a signer by legal ID or by the account that signed.
		/// </summary>
		/// <param name="LegalId">The signer's legal ID.</param>
		/// <param name="BareJid">The signer's account.</param>
		/// <param name="MyLegalId">The user's current legal ID.</param>
		/// <param name="MyBareJid">The user's account.</param>
		/// <returns>Whether either identifier matches.</returns>
		internal static bool IsMySignature(string? LegalId, string? BareJid, string? MyLegalId, string? MyBareJid)
		{
			return (!string.IsNullOrEmpty(MyLegalId) && string.Equals(LegalId, MyLegalId, StringComparison.OrdinalIgnoreCase)) ||
				(!string.IsNullOrEmpty(MyBareJid) && string.Equals(BareJid, MyBareJid, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Checks a copy before removal. Only a definite negative permits discarding the copy.
		/// </summary>
		/// <param name="Signatures">Signers in the saved XML, or null if the copy could not be read.</param>
		/// <param name="MyLegalId">The user's current legal ID.</param>
		/// <param name="MyBareJid">The user's account.</param>
		/// <returns>True for a match, false for a confirmed absence, or null when ownership is uncertain.</returns>
		internal static bool? SignedByUser(IEnumerable<(string LegalId, string BareJid)>? Signatures, string? MyLegalId, string? MyBareJid)
		{
			if (Signatures is null)
				return null;

			bool Uncertain = false;
			foreach ((string LegalId, string BareJid) in Signatures)
			{
				if (IsMySignature(LegalId, BareJid, MyLegalId, MyBareJid))
					return true;

				if (string.IsNullOrEmpty(MyLegalId) || string.IsNullOrEmpty(MyBareJid) ||
					string.IsNullOrEmpty(LegalId) || string.IsNullOrEmpty(BareJid))
				{
					Uncertain = true;
				}
			}

			return Uncertain ? null : false;
		}
	}
}
