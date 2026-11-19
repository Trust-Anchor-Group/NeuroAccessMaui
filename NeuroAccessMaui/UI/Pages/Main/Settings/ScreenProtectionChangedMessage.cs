namespace NeuroAccessMaui.UI.Pages.Main.Settings
{
	/// <summary>
	/// Sent when screenshots and screen recording of the app become blocked or allowed, also when blocking comes back on its
	/// own after allowing has run out, so Profile shows the real state.
	/// </summary>
	/// <param name="Blocked">If screenshots and screen recording are blocked now.</param>
	public sealed record ScreenProtectionChangedMessage(bool Blocked);
}
