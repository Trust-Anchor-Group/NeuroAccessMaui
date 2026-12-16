# Contracts and signatures

A contract template defines the roles, participants and information people need to supply. For example, a template can ask for a file alongside a name. The app must be able to point to either missing value before a person signs.

## Follow a contract

1. [NewContract](../../NeuroAccessMaui/UI/Pages/Contracts/NewContract) builds the form from the template. Keep the form generic. A template's roles and parameters determine the controls it needs.
2. [InviteParts](../../NeuroAccessMaui/UI/Pages/Contracts/InviteParts) and [ChooseSigner](../../NeuroAccessMaui/UI/Pages/Contracts/ChooseSigner) handle participants. The trust provider usually joins automatically.
3. [ViewContract](../../NeuroAccessMaui/UI/Pages/Contracts/ViewContract) presents the agreement. Check [SigningBlockers](../../NeuroAccessMaui/UI/Pages/Contracts/SigningBlockers) if the user can't sign.
4. [ContractOrchestratorService](../../NeuroAccessMaui/Services/Contracts/ContractOrchestratorService.cs) can open a contract from its ID or an existing contract object. A [notification tap](../notifications.md#trace-a-contract-update) can also start here.

## Check a change

Try two different templates. Leave a required file and an earlier field empty, then correct them one at a time. Check that the count decreases and the next action takes you to the first remaining problem. [ContractFillRulesTests](../../tests/NeuroAccessMaui.UnitTests/Contracts/ContractFillRulesTests.cs) covers the order.

For invitations, use [two Windows profiles](../getting-started.md#windows) with separate test accounts. Open the invitation as the recipient, then compare the updated contract on both sides.

---

[All documentation](../README.md)
