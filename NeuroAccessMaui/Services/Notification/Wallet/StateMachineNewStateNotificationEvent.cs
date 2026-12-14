namespace NeuroAccessMaui.Services.Notification.Wallet
{
	/// <summary>
	/// Contains information about a change in a state-machine associated with a token.
	/// </summary>
	[Obsolete("Token notifications are stored as notification records. Kept so that events stored by earlier versions can be loaded and deleted. Remove in a later release.")]
	public class StateMachineNewStateNotificationEvent : TokenNotificationEvent
	{
		/// <summary>
		/// New state of state-machine.
		/// </summary>
		public string? NewState { get; set; }
	}
}
