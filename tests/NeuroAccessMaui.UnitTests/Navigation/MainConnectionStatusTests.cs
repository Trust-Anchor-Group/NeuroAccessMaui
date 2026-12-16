using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Main;

namespace NeuroAccessMaui.UnitTests.Navigation;

/// <summary>Checks what the connection bar above the tabs shows for the network and the server connection.</summary>
[TestClass, TestCategory("Unit")]
public sealed class MainConnectionStatusTests
{
	/// <summary>Hides the bar while the app is connected, also when the phone reports no internet, as on a local network.</summary>
	[TestMethod]
	public void Test_01_Connected_Hidden()
	{
		MainConnectionStatus Status = WithStates(MainServerState.Connecting, MainServerState.Connected);

		Assert.AreEqual(ConnectionBarState.Connected, Status.Evaluate(true));
		Assert.AreEqual(ConnectionBarState.Connected, Status.Evaluate(false));
	}

	/// <summary>Says the phone is offline without internet when the app is not connected.</summary>
	[TestMethod]
	public void Test_02_NoInternet_Offline()
	{
		Assert.AreEqual(ConnectionBarState.Offline, WithStates(MainServerState.Offline).Evaluate(false));
		Assert.AreEqual(ConnectionBarState.Offline, WithStates(MainServerState.Connecting).Evaluate(false));
		Assert.AreEqual(ConnectionBarState.Offline, WithStates(MainServerState.Connecting, MainServerState.Failed).Evaluate(false));
	}

	/// <summary>Says the app is connecting before the first attempt, as after a return from the background, and not that
	/// the server can't be reached.</summary>
	[TestMethod]
	public void Test_03_NotStarted_Connecting()
	{
		Assert.AreEqual(ConnectionBarState.Connecting, new MainConnectionStatus().Evaluate(true));
		Assert.AreEqual(ConnectionBarState.Connecting, WithStates(MainServerState.Offline).Evaluate(true));
		Assert.AreEqual(ConnectionBarState.Connecting, WithStates(MainServerState.Connecting).Evaluate(true));
	}

	/// <summary>Says the app is connecting when a connection drops, or when the app closes it, since it connects again.</summary>
	[TestMethod]
	public void Test_04_OfflineAfterConnected_Connecting()
	{
		MainConnectionStatus Status = WithStates(MainServerState.Connecting, MainServerState.Connected, MainServerState.Offline);

		Assert.AreEqual(ConnectionBarState.Connecting, Status.Evaluate(true));
	}

	/// <summary>Says the server can't be reached after an error, or after an attempt that ended offline.</summary>
	[TestMethod]
	public void Test_05_FailedAttempt_Unreachable()
	{
		Assert.AreEqual(ConnectionBarState.Unreachable, WithStates(MainServerState.Connecting, MainServerState.Failed).Evaluate(true));
		Assert.AreEqual(ConnectionBarState.Unreachable, WithStates(MainServerState.Connecting, MainServerState.Offline).Evaluate(true));
		Assert.AreEqual(ConnectionBarState.Unreachable, WithStates(MainServerState.Failed).Evaluate(true));
	}

	/// <summary>Keeps saying the server can't be reached while the app tries again on its own, until it connects.</summary>
	[TestMethod]
	public void Test_06_Unreachable_KeptThroughAttempts()
	{
		MainConnectionStatus Status = WithStates(MainServerState.Connecting, MainServerState.Failed);

		for (int i = 0; i < 3; i++)
		{
			Status.OnServerState(MainServerState.Connecting);
			Assert.AreEqual(ConnectionBarState.Unreachable, Status.Evaluate(true));
			Status.OnServerState(MainServerState.Failed);
			Assert.AreEqual(ConnectionBarState.Unreachable, Status.Evaluate(true));
		}

		Status.OnServerState(MainServerState.Connecting);
		Status.OnServerState(MainServerState.Connected);
		Assert.AreEqual(ConnectionBarState.Connected, Status.Evaluate(true));

		Status.OnServerState(MainServerState.Connecting);
		Assert.AreEqual(ConnectionBarState.Connecting, Status.Evaluate(true));
	}

	/// <summary>Forgets a failure once the phone is offline, so the first attempt after the network returns says
	/// connecting.</summary>
	[TestMethod]
	public void Test_07_NoInternet_ForgetsFailure()
	{
		MainConnectionStatus Status = WithStates(MainServerState.Connecting, MainServerState.Failed);

		Assert.AreEqual(ConnectionBarState.Offline, Status.Evaluate(false));
		Status.OnServerState(MainServerState.Connecting);
		Assert.AreEqual(ConnectionBarState.Connecting, Status.Evaluate(true));
	}

	/// <summary>Forgets a failure on a fresh start, such as a return from the background, but keeps what the bar shows.</summary>
	[TestMethod]
	public void Test_08_Reset_ForgetsFailure()
	{
		MainConnectionStatus Status = WithStates(MainServerState.Connecting, MainServerState.Failed);
		Status.Show(ConnectionBarState.Unreachable);

		Status.Reset();
		Status.OnServerState(MainServerState.Offline);

		Assert.AreEqual(ConnectionBarState.Connecting, Status.Evaluate(true));
		Assert.AreEqual(ConnectionBarState.Unreachable, Status.Shown);
	}

	/// <summary>Waits before a problem shows only while the bar is hidden.</summary>
	[TestMethod]
	public void Test_09_WaitsBeforeShowing_OnlyWhileHidden()
	{
		MainConnectionStatus Status = new();

		Assert.IsTrue(Status.WaitsBeforeShowing(ConnectionBarState.Offline));
		Assert.IsTrue(Status.WaitsBeforeShowing(ConnectionBarState.Connecting));
		Assert.IsTrue(Status.WaitsBeforeShowing(ConnectionBarState.Unreachable));
		Assert.IsFalse(Status.WaitsBeforeShowing(ConnectionBarState.Connected));

		Status.Show(ConnectionBarState.Offline);
		Assert.IsFalse(Status.WaitsBeforeShowing(ConnectionBarState.Connecting));
		Assert.IsFalse(Status.WaitsBeforeShowing(ConnectionBarState.Unreachable));
		Assert.IsTrue(MainConnectionStatus.GraceDelay > TimeSpan.Zero);
	}

	/// <summary>Reports a reconnection only when a problem the bar showed ends.</summary>
	[TestMethod]
	public void Test_10_Show_ReportsReconnection()
	{
		MainConnectionStatus Status = new();

		Assert.IsFalse(Status.Show(ConnectionBarState.Connected));
		Assert.IsFalse(Status.Show(ConnectionBarState.Unreachable));
		Assert.IsFalse(Status.Show(ConnectionBarState.Offline));
		Assert.IsTrue(Status.Show(ConnectionBarState.Connected));
		Assert.AreEqual(ConnectionBarState.Connected, Status.Shown);
	}

	/// <summary>Says what the server said no to instead of "can't reach": a paused or blocked network unless the phone is
	/// offline or connected, and a turned-off account or a phone that lost access always, even in a session that stays open.</summary>
	[TestMethod]
	public void Test_11_Refusal_ShownInsteadOfUnreachable()
	{
		MainConnectionStatus Failed = WithStates(MainServerState.Connecting, MainServerState.Failed);
		MainConnectionStatus Connected = WithStates(MainServerState.Connecting, MainServerState.Connected);

		Assert.AreEqual(ConnectionBarState.Paused, Failed.Evaluate(true, ServerRefusalKind.Paused));
		Assert.AreEqual(ConnectionBarState.Blocked, Failed.Evaluate(true, ServerRefusalKind.Blocked));
		Assert.AreEqual(ConnectionBarState.Offline, Failed.Evaluate(false, ServerRefusalKind.Paused));
		Assert.AreEqual(ConnectionBarState.Connected, Connected.Evaluate(true, ServerRefusalKind.Blocked));
		Assert.AreEqual(ConnectionBarState.TurnedOff, Failed.Evaluate(false, ServerRefusalKind.TurnedOff));
		Assert.AreEqual(ConnectionBarState.TurnedOff, Connected.Evaluate(true, ServerRefusalKind.TurnedOff));
		Assert.AreEqual(ConnectionBarState.LostAccess, Failed.Evaluate(true, ServerRefusalKind.LostAccess));
		Assert.AreEqual(ConnectionBarState.Unreachable,
			WithStates(MainServerState.Connecting, MainServerState.Failed).Evaluate(true, ServerRefusalKind.None));
	}

	private static MainConnectionStatus WithStates(params MainServerState[] States)
	{
		MainConnectionStatus Status = new();

		foreach (MainServerState State in States)
			Status.OnServerState(State);

		return Status;
	}
}
