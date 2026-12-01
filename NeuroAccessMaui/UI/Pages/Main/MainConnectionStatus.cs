using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// Decides what the connection bar above the tabs shows, from the phone's network access and what the connection to the
	/// server has done so far, and remembers what the bar shows.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The rules, in order:
	/// </para>
	/// <list type="number">
	/// <item><description>The server turned the account off, or the phone lost access: that, even while connected, since a
	/// session the server turned off can stay open.</description></item>
	/// <item><description>Connected to the server: the bar is hidden, even when the phone reports no internet, as on a
	/// local network or behind a sign-in page.</description></item>
	/// <item><description>No internet: <see cref="ConnectionBarState.Offline"/>. Earlier failures are forgotten, so the
	/// first attempt after the network returns starts fresh.</description></item>
	/// <item><description>The server paused or blocked this network: <see cref="ConnectionBarState.Paused"/> or
	/// <see cref="ConnectionBarState.Blocked"/>, never "can't reach", since the server answered.</description></item>
	/// <item><description>A failed attempt, which is an error, or offline right after connecting:
	/// <see cref="ConnectionBarState.Unreachable"/>. It stays through the automatic attempts that follow, until the app
	/// connects or the phone goes offline, so the bar does not flip each time the app tries again.</description></item>
	/// <item><description>Otherwise, connecting or not started yet, as after a return from the background:
	/// <see cref="ConnectionBarState.Connecting"/>.</description></item>
	/// </list>
	/// <para>
	/// While the bar is hidden, a problem shows only when it lasts <see cref="GraceDelay"/>, so short drops and quick
	/// reconnects show nothing. Once the bar shows, it changes at once.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it together with <see cref="ConnectionBarState"/>,
	/// <see cref="MainServerState"/> and <see cref="ServerRefusalKind"/>.
	/// </para>
	/// </remarks>
	public sealed class MainConnectionStatus
	{
		/// <summary>
		/// How long a problem must last before the hidden bar shows it.
		/// </summary>
		public static readonly TimeSpan GraceDelay = TimeSpan.FromSeconds(2);

		private MainServerState server = MainServerState.Offline;
		private bool isAttempting;
		private bool hasFailed;

		/// <summary>
		/// What the bar shows now. It is hidden, <see cref="ConnectionBarState.Connected"/>, until something else is shown.
		/// </summary>
		public ConnectionBarState Shown { get; private set; } = ConnectionBarState.Connected;

		/// <summary>
		/// Forgets what the connection did, for a fresh start such as a return from the background. What the bar shows is
		/// kept.
		/// </summary>
		public void Reset()
		{
			this.server = MainServerState.Offline;
			this.isAttempting = false;
			this.hasFailed = false;
		}

		/// <summary>
		/// Records the current state of the connection to the server.
		/// </summary>
		/// <param name="State">The state.</param>
		public void OnServerState(MainServerState State)
		{
			switch (State)
			{
				case MainServerState.Connecting:
					this.isAttempting = true;
					break;

				case MainServerState.Connected:
					this.isAttempting = false;
					this.hasFailed = false;
					break;

				case MainServerState.Failed:
					this.isAttempting = false;
					this.hasFailed = true;
					break;

				case MainServerState.Offline:
					// Offline right after an attempt means the attempt failed. Offline after being connected, or before the
					// first attempt, does not: the app connects again on its own.
					if (this.isAttempting)
						this.hasFailed = true;

					this.isAttempting = false;
					break;
			}

			this.server = State;
		}

		/// <summary>
		/// Decides what the bar should show now.
		/// </summary>
		/// <param name="HasInternet">If the phone reports internet access.</param>
		/// <returns>The state to show.</returns>
		public ConnectionBarState Evaluate(bool HasInternet)
		{
			return this.Evaluate(HasInternet, ServerRefusalKind.None);
		}

		/// <summary>
		/// Decides what the bar should show now, also when the server said no.
		/// </summary>
		/// <param name="HasInternet">If the phone reports internet access.</param>
		/// <param name="Refusal">What the server last said no to, or <see cref="ServerRefusalKind.None"/>.</param>
		/// <returns>The state to show.</returns>
		public ConnectionBarState Evaluate(bool HasInternet, ServerRefusalKind Refusal)
		{
			switch (Refusal)
			{
				case ServerRefusalKind.TurnedOff:
					return ConnectionBarState.TurnedOff;

				case ServerRefusalKind.LostAccess:
					return ConnectionBarState.LostAccess;
			}

			if (this.server == MainServerState.Connected)
				return ConnectionBarState.Connected;

			if (!HasInternet)
			{
				this.hasFailed = false;
				return ConnectionBarState.Offline;
			}

			return Refusal switch
			{
				ServerRefusalKind.Paused => ConnectionBarState.Paused,
				ServerRefusalKind.Blocked => ConnectionBarState.Blocked,
				_ => this.hasFailed ? ConnectionBarState.Unreachable : ConnectionBarState.Connecting
			};
		}

		/// <summary>
		/// Checks if the bar waits <see cref="GraceDelay"/> before it shows a state: only when it is hidden and a problem
		/// starts.
		/// </summary>
		/// <param name="State">The state to show.</param>
		/// <returns>If the bar waits before showing it.</returns>
		public bool WaitsBeforeShowing(ConnectionBarState State)
		{
			return this.Shown == ConnectionBarState.Connected && State != ConnectionBarState.Connected;
		}

		/// <summary>
		/// Records that the bar shows a state.
		/// </summary>
		/// <param name="State">The state the bar shows.</param>
		/// <returns>If this ends a problem the bar showed, so the app can say that it is connected again.</returns>
		public bool Show(ConnectionBarState State)
		{
			bool Reconnected = this.Shown != ConnectionBarState.Connected && State == ConnectionBarState.Connected;
			this.Shown = State;
			return Reconnected;
		}
	}
}
