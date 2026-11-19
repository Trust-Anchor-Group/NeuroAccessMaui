using System.Globalization;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks how payments, payments waiting to be picked up and payment codes are shown in the wallet.</summary>
[TestClass, TestCategory("Unit")]
public sealed class WalletEntryDisplayTests
{
	private static readonly DateTime expires = new(2026, 11, 20);

	/// <summary>Keeps a payment waiting until its expiry date starts, and expires it at midnight at the start of that date, as
	/// the code reader and the server do.</summary>
	[TestMethod]
	public void Test_01_PendingPayment_ExpiresWhenDateStarts()
	{
		Assert.AreEqual(WalletEntryState.Waiting, WalletEntryDisplay.ForPendingPayment(expires, new DateTime(2026, 11, 19, 12, 4, 0)));
		Assert.AreEqual(WalletEntryState.Waiting, WalletEntryDisplay.ForPendingPayment(expires, new DateTime(2026, 11, 19, 23, 59, 59)));
		Assert.AreEqual(WalletEntryState.Expired, WalletEntryDisplay.ForPendingPayment(expires, new DateTime(2026, 11, 20)));
		Assert.AreEqual(WalletEntryState.Expired, WalletEntryDisplay.ForPendingPayment(expires, new DateTime(2026, 11, 20, 12, 4, 0)));
	}

	/// <summary>Tells money in, money out and unchanged balances apart by the change.</summary>
	[TestMethod]
	public void Test_02_AccountEvent_ByChange()
	{
		Assert.AreEqual(WalletEntryState.Received, WalletEntryDisplay.ForAccountEvent(250m));
		Assert.AreEqual(WalletEntryState.Sent, WalletEntryDisplay.ForAccountEvent(-45m));
		Assert.AreEqual(WalletEntryState.Unchanged, WalletEntryDisplay.ForAccountEvent(0m));
	}

	/// <summary>Lets a valid code be accepted only while connected, and says an expired code is expired also offline.</summary>
	[TestMethod]
	public void Test_03_PaymentCode_State()
	{
		DateTime Valid = new(2026, 11, 19, 21, 40, 0);
		DateTime Late = new(2026, 11, 20);

		Assert.AreEqual(PaymentCodeState.Ready, WalletEntryDisplay.ForPaymentCode(expires, Valid, true));
		Assert.AreEqual(PaymentCodeState.Offline, WalletEntryDisplay.ForPaymentCode(expires, Valid, false));
		Assert.AreEqual(PaymentCodeState.Expired, WalletEntryDisplay.ForPaymentCode(expires, Late, true));
		Assert.AreEqual(PaymentCodeState.Expired, WalletEntryDisplay.ForPaymentCode(expires, Late, false));
	}

	/// <summary>Gives each state its tint.</summary>
	[TestMethod]
	public void Test_04_TintOf()
	{
		Assert.AreEqual(Tint.Blue, WalletEntryDisplay.TintOf(WalletEntryState.Waiting));
		Assert.AreEqual(Tint.Orange, WalletEntryDisplay.TintOf(WalletEntryState.Expired));
		Assert.AreEqual(Tint.Teal, WalletEntryDisplay.TintOf(WalletEntryState.Received));
		Assert.AreEqual(Tint.Grey, WalletEntryDisplay.TintOf(WalletEntryState.Sent));
		Assert.AreEqual(Tint.Grey, WalletEntryDisplay.TintOf(WalletEntryState.Unchanged));
	}

	/// <summary>Writes a payment waiting to be picked up as money out, and events with the sign of their change.</summary>
	[TestMethod]
	public void Test_05_SignedAmountOf()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("-120.00", WalletEntryDisplay.SignedAmountOf(WalletEntryState.Waiting, 120m, Culture));
		Assert.AreEqual("-120.00", WalletEntryDisplay.SignedAmountOf(WalletEntryState.Expired, 120m, Culture));
		Assert.AreEqual("+250.00", WalletEntryDisplay.SignedAmountOf(WalletEntryState.Received, 250m, Culture));
		Assert.AreEqual("-45.00", WalletEntryDisplay.SignedAmountOf(WalletEntryState.Sent, -45m, Culture));
	}

	/// <summary>Counts only money that came in as incoming.</summary>
	[TestMethod]
	public void Test_06_IsIncoming()
	{
		Assert.IsTrue(WalletEntryDisplay.IsIncoming(WalletEntryState.Received));
		Assert.IsFalse(WalletEntryDisplay.IsIncoming(WalletEntryState.Sent));
		Assert.IsFalse(WalletEntryDisplay.IsIncoming(WalletEntryState.Waiting));
	}
}
