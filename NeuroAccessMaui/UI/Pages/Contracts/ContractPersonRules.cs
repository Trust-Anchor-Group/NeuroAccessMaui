namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// Decides what the sheet about a person in a contract offers, and in which order. Plain .NET, so unit tests can link it.
	/// </summary>
	public static class ContractPersonRules
	{
		/// <summary>
		/// If tapping the person opens a sheet. The user's own row opens Your ID instead.
		/// </summary>
		/// <param name="Facts">What is known about the person.</param>
		/// <returns>If a sheet opens.</returns>
		public static bool OpensSheet(ContractPersonFacts Facts)
		{
			return !Facts.IsMe;
		}

		/// <summary>
		/// The actions the sheet offers, in the order it lists them: the ID first (view it, or ask for it), then the signature
		/// or sending the contract again, then a message and copying the legal ID.
		/// </summary>
		/// <param name="Facts">What is known about the person.</param>
		/// <returns>The actions, or none for the user's own row.</returns>
		public static IReadOnlyList<ContractPersonAction> ActionsFor(ContractPersonFacts Facts)
		{
			List<ContractPersonAction> Actions = new();

			if (Facts.IsMe)
				return Actions;

			if (Facts.HasIdentity)
				Actions.Add(ContractPersonAction.ViewId);
			else if (Facts.CanRequestIdentity && !Facts.IsIdentityRequested)
				Actions.Add(ContractPersonAction.AskForId);

			if (Facts.CanViewSignature)
				Actions.Add(ContractPersonAction.SignatureDetails);
			else if (Facts.CanSendProposal && Facts.CanManageParts)
				Actions.Add(ContractPersonAction.SendAgain);

			if (Facts.HasChatAddress)
				Actions.Add(ContractPersonAction.Message);

			if (Facts.HasLegalId)
				Actions.Add(ContractPersonAction.CopyLegalId);

			return Actions;
		}
	}
}
