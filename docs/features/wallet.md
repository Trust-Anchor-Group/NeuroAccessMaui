# Wallet, payments and tokens

A payment can change the balance while the wallet is still loading. The order in which replies arrive matters when you investigate a balance that briefly looks correct and then changes.

## Which balance wins

[BalanceRules](../../NeuroAccessMaui/Services/Wallet/BalanceRules.cs) accepts the first server balance over a value saved before launch. After that it compares server timestamps. An older response cannot overwrite a newer update.

For example, the wallet requests a balance at 10:00. A payment triggers an update stamped 10:01. If the 10:00 reply arrives last, the wallet keeps the 10:01 balance. [BalanceRulesTests](../../tests/NeuroAccessMaui.UnitTests/Wallet/BalanceRulesTests.cs) covers both orders and equal timestamps.

## Follow a payment

| Task | Start in |
| --- | --- |
| Display balances and history | [MyWallet](../../NeuroAccessMaui/UI/Pages/Wallet/MyWallet) and [TransactionHistory](../../NeuroAccessMaui/UI/Pages/Wallet/TransactionHistory) |
| Enter the recipient or amount | [SendPayment](../../NeuroAccessMaui/UI/Pages/Wallet/SendPayment) and [RequestPayment](../../NeuroAccessMaui/UI/Pages/Wallet/RequestPayment) |
| Check progress or a completed payment | [PendingPayment](../../NeuroAccessMaui/UI/Pages/Wallet/PendingPayment) and [PaymentReceipt](../../NeuroAccessMaui/UI/Pages/Wallet/PaymentReceipt) |
| Inspect a token and its history | [TokenDetails](../../NeuroAccessMaui/UI/Pages/Wallet/TokenDetails) and [TokenEvents](../../NeuroAccessMaui/UI/Pages/Wallet/TokenEvents) |

For incoming events, start at [NeuroWalletOrchestratorService](../../NeuroAccessMaui/Services/Wallet/NeuroWalletOrchestratorService.cs). Use the [wallet tests](../../tests/NeuroAccessMaui.UnitTests/Wallet) to check regional amount entry, scanned recipients and failure messages without making a payment.

---

[All documentation](../README.md)
