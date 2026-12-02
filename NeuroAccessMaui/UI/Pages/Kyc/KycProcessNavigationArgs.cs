using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Navigation arguments for KYC application pages.
	/// </summary>
	public class KycProcessNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycProcessNavigationArgs"/> class.
		/// </summary>
		public KycProcessNavigationArgs()
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="KycProcessNavigationArgs"/> class.
		/// </summary>
		/// <param name="Reference">The KYC reference to load.</param>
		public KycProcessNavigationArgs(KycReference Reference)
		{
			this.Reference = Reference;
		}

		/// <summary>
		/// Gets the KYC reference to load.
		/// </summary>
		public KycReference? Reference { get; }

		/// <summary>
		/// Gets or sets a value indicating whether the KYC flow should resume in form mode, ignoring a saved summary state.
		/// </summary>
		public bool ForceFormResume { get; init; }

		/// <summary>
		/// Gets or sets a value indicating whether an incomplete travel-document chip attempt should be abandoned.
		/// </summary>
		public bool AbandonTravelDocumentAttempt { get; init; }

		/// <summary>
		/// Gets or sets a value indicating whether the travel-document page should read the chip. Otherwise it only scans the
		/// document details and returns to the form, because the chip read reserves the preview identity with the values the
		/// form holds at that moment.
		/// </summary>
		public bool ReadChip { get; init; }

		/// <summary>
		/// Gets or sets the summary mapping of a detail to open when the form opens, such as one the reviewer asked the user to
		/// change. The form opens the page that holds the detail and brings it into view, when the detail can still be changed.
		/// </summary>
		public string? OpenMapping { get; init; }

		/// <summary>
		/// Gets or sets a value indicating whether the form, once it shows what was sent, starts replacing the application
		/// that waits for review with one without the details that wait for a person to check them. The user confirms it
		/// there, as for any replacement.
		/// </summary>
		public bool SendAgainWithoutOpen { get; init; }
	}
}
