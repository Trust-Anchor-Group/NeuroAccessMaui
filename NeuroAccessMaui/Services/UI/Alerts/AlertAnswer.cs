namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// How the user answered an alert.
	/// </summary>
	/// <param name="Accepted">If the user tapped the main action. Cancel, Back, a tap outside the sheet and a sheet with
	/// only a close button give <c>false</c>.</param>
	/// <param name="Text">What the user typed, for a prompt they accepted, or null.</param>
	public readonly record struct AlertAnswer(bool Accepted, string? Text)
	{
		/// <summary>
		/// The answer when the user closed the alert without taking its main action.
		/// </summary>
		public static AlertAnswer Cancelled => new(false, null);
	}
}
