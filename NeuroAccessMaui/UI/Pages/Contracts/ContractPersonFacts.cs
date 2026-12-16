namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// What is known about a person in a contract, which decides what their sheet offers.
	/// </summary>
	/// <param name="IsMe">If the person is the user.</param>
	/// <param name="HasIdentity">If the user can see the person's ID.</param>
	/// <param name="IsIdentityRequested">If the user has asked to see the person's ID and has no answer yet.</param>
	/// <param name="CanRequestIdentity">If the user can ask to see the person's ID.</param>
	/// <param name="CanViewSignature">If the person has signed, so their signature can be shown.</param>
	/// <param name="CanSendProposal">If the contract can be sent to the person again: they haven't signed and their ID is
	/// known.</param>
	/// <param name="CanManageParts">If the user manages who is in the contract.</param>
	/// <param name="HasChatAddress">If the person's chat address is known.</param>
	/// <param name="HasLegalId">If the person's legal ID is known.</param>
	public sealed record ContractPersonFacts(bool IsMe, bool HasIdentity, bool IsIdentityRequested, bool CanRequestIdentity,
		bool CanViewSignature, bool CanSendProposal, bool CanManageParts, bool HasChatAddress, bool HasLegalId)
	{
		/// <summary>
		/// The actions the sheet offers, in the order it lists them: the ID first (view it, or ask for it), then the signature
		/// or sending the contract again, then a message and copying the legal ID.
		/// </summary>
		/// <returns>The actions, or none for the user's own row.</returns>
		public IReadOnlyList<ContractPersonAction> GetActions()
		{
			List<ContractPersonAction> Actions = new();

			if (this.IsMe)
				return Actions;

			if (this.HasIdentity)
				Actions.Add(ContractPersonAction.ViewId);
			else if (this.CanRequestIdentity && !this.IsIdentityRequested)
				Actions.Add(ContractPersonAction.AskForId);

			if (this.CanViewSignature)
				Actions.Add(ContractPersonAction.SignatureDetails);
			else if (this.CanSendProposal && this.CanManageParts)
				Actions.Add(ContractPersonAction.SendAgain);

			if (this.HasChatAddress)
				Actions.Add(ContractPersonAction.Message);

			if (this.HasLegalId)
				Actions.Add(ContractPersonAction.CopyLegalId);

			return Actions;
		}
	}
}
