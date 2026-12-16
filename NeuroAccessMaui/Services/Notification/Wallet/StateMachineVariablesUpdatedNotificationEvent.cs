namespace NeuroAccessMaui.Services.Notification.Wallet
{
	/// <summary>
	/// Contains information about a change in internal variables of a state-machine associated with a token.
	/// </summary>
	[Obsolete("Token notifications are stored as notification records. Kept so that events stored by earlier versions can be loaded and deleted. Remove in a later release.")]
	public class StateMachineVariablesUpdatedNotificationEvent : TokenNotificationEvent
	{
	}
}
