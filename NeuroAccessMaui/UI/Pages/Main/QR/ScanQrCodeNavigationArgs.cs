using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UI.Pages.Main.QR
{
	/// <summary>
	/// Holds navigation parameters specific to views scanning a QR code.
	/// </summary>
	/// <param name="QrTitle">Title to present</param>
	/// <param name="AllowedSchemas">Schemas permitted.</param>
	public class ScanQrCodeNavigationArgs(string? QrTitle, string[] AllowedSchemas) : NavigationArgs
	{
		/// <summary>
		/// Creates an instance of the <see cref="ScanQrCodeNavigationArgs"/> class.
		/// </summary>
		public ScanQrCodeNavigationArgs() : this(string.Empty, []) { }

		/// <summary>
		/// Creates an instance of the <see cref="ScanQrCodeNavigationArgs"/> class whose scanned text is prepared before the scanner closes.
		/// </summary>
		/// <param name="QrTitle">Title to present</param>
		/// <param name="AllowedSchemas">Schemas permitted.</param>
		/// <param name="PrepareAsync">Prepares scanned text that passed the schema check, or <c>null</c> to accept it as it is.</param>
		public ScanQrCodeNavigationArgs(string? QrTitle, string[] AllowedSchemas,
			Func<string, CancellationToken, Task<PreparationStatus>>? PrepareAsync)
			: this(QrTitle, AllowedSchemas)
		{
			this.PrepareAsync = PrepareAsync;
		}

		/// <summary>
		/// Creates an instance of the <see cref="ScanQrCodeNavigationArgs"/> class whose scanned codes are decided on by the
		/// QR service, and prepared before the scanner closes.
		/// </summary>
		/// <param name="QrTitle">Title to present</param>
		/// <param name="AllowedSchemas">Schemas permitted.</param>
		/// <param name="Decide">Decides what happens with a scanned or typed code.</param>
		/// <param name="ListedKinds">What the scanner lists below the camera, in order.</param>
		/// <param name="IsGeneralScan">Whether this is the general scanner, which lists what codes do, rather than a scan for
		/// one kind of code, which lists what codes it takes.</param>
		/// <param name="PrepareAsync">Prepares scanned text that opens, or <c>null</c> to accept it as it is.</param>
		public ScanQrCodeNavigationArgs(string? QrTitle, string[] AllowedSchemas, Func<string, ScanDecision>? Decide,
			IReadOnlyList<ScanCodeKind> ListedKinds, bool IsGeneralScan,
			Func<string, CancellationToken, Task<PreparationStatus>>? PrepareAsync)
			: this(QrTitle, AllowedSchemas, PrepareAsync)
		{
			this.Decide = Decide;
			this.ListedKinds = ListedKinds;
			this.IsGeneralScan = IsGeneralScan;
		}

		/// <summary>
		/// The page title.
		/// </summary>
		public string? QrTitle { get; } = QrTitle;

		/// <summary>
		/// The allowed schema to display.
		/// </summary>
		public string[] AllowedSchemas { get; } = AllowedSchemas;

		/// <summary>
		/// Gets what decides what happens with a scanned or typed code, or <c>null</c> to accept codes whose scheme is in
		/// <see cref="AllowedSchemas"/>, and any text when it is empty.
		/// </summary>
		public Func<string, ScanDecision>? Decide { get; }

		/// <summary>
		/// Gets what the scanner lists below the camera, in order.
		/// </summary>
		public IReadOnlyList<ScanCodeKind> ListedKinds { get; } = [];

		/// <summary>
		/// Gets whether this is the general scanner, which lists what codes do ("You can scan codes to"), rather than a scan
		/// for one kind of code, which lists what codes it takes ("Codes you can scan here").
		/// </summary>
		public bool IsGeneralScan { get; }

		/// <summary>
		/// Gets the operation that prepares scanned text before the scanner accepts it, or <c>null</c> when no preparation is needed.
		/// </summary>
		/// <remarks>
		/// The operation must not execute the scanned content's action. The scanner stays open until it returns
		/// <see cref="PreparationStatus.Ready"/>, and shows other outcomes so the user can scan again or retry.
		/// </remarks>
		public Func<string, CancellationToken, Task<PreparationStatus>>? PrepareAsync { get; }

		/// <summary>
		/// Gets whether the user chose to go to their ID from the scanner, which opens it once the scanner has closed.
		/// </summary>
		public bool OpensIdAfterClosing { get; internal set; }

		/// <summary>
		/// Task completion source; can be used to wait for a result.
		/// </summary>
		/// <remarks>
		/// It completes exactly once: with the accepted text after the scanner has closed, or with <c>null</c> if the scan is cancelled.
		/// Take it before navigating to the scanner, since the scanner clears it while delivering the result.
		/// </remarks>
		public TaskCompletionSource<string?>? QrCodeScanned { get; internal set; } =
			new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
	}
}
