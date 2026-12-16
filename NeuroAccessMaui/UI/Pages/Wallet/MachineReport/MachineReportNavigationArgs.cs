using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Pages.Wallet.MachineReport.Reports;

namespace NeuroAccessMaui.UI.Pages.Wallet.MachineReport
{
	/// <summary>
	/// Holds navigation parameters specific to a report from a state-machine.
	/// </summary>
	public class MachineReportNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates a new instance of the <see cref="MachineReportNavigationArgs"/> class.
		/// </summary>
		public MachineReportNavigationArgs()
		{
		}

		/// <summary>
		/// Creates a new instance of the <see cref="MachineReportNavigationArgs"/> class.
		/// </summary>
		/// <param name="Report">Report to display.</param>
		/// <param name="Title">Title shown instead of the report's own, such as the token's name, or null for the report's.</param>
		/// <param name="ShowsSource">If a report that is one picture says under its title when it came from the server.</param>
		public MachineReportNavigationArgs(TokenReport Report, string? Title = null, bool ShowsSource = true)
		{
			this.Report = Report;
			this.Title = Title;
			this.ShowsSource = ShowsSource;
		}

		/// <summary>
		/// Report to display.
		/// </summary>
		public TokenReport? Report { get; }

		/// <summary>
		/// Title shown instead of the report's own, such as the token's name when the report is the token's picture, or null
		/// for the report's own title.
		/// </summary>
		public string? Title { get; }

		/// <summary>
		/// If a report that is one picture says under its title when it came from the server.
		/// </summary>
		public bool ShowsSource { get; } = true;
	}
}
