namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// The parts of the user's latest application for a Personal ID that the server holds and that are withdrawn when the
	/// user stops using a Personal ID or reports an ID as misused: the application that was sent and waits for a decision,
	/// and the preview ID reserved for an application that is not sent yet.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Made by <see cref="OwnIdLifecycleRules.RunningApplicationOf"/>.
	/// </remarks>
	/// <param name="SentId">The number of the sent application that waits for a decision, or null when there is none.</param>
	/// <param name="ReservedId">The number of the preview ID reserved for an application that is not sent, or null when
	/// there is none.</param>
	public sealed record RunningApplication(string? SentId, string? ReservedId)
	{
		/// <summary>
		/// No application runs.
		/// </summary>
		public static readonly RunningApplication None = new(null, null);

		/// <summary>
		/// If anything of an application is on the server and is withdrawn.
		/// </summary>
		public bool IsRunning => this.SentId is not null || this.ReservedId is not null;
	}
}
