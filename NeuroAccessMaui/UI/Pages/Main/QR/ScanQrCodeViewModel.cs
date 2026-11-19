using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UI.Pages.Main.QR
{
	/// <summary>
	/// The view model to bind to when scanning a QR code.
	/// </summary>
	public partial class ScanQrCodeViewModel : BaseViewModel, IAsyncDisposable
	{
		private readonly ScanQrCodeNavigationArgs? navigationArgs;
		private bool disposed;
		private bool closing;
		private Task? disposalTask;

		/// <summary>
		/// The view model to bind to when scanning a QR code.
		/// </summary>
		public ScanQrCodeViewModel()
		{
			this.navigationArgs = ServiceRef.NavigationService.PopLatestArgs<ScanQrCodeNavigationArgs>();
			// Default: automatic scan => enable detecting
			this.isAutomaticScan = true; // backing field to avoid recursion
			this.isDetecting = true;

			foreach (ScanCodeKind Kind in this.navigationArgs?.ListedKinds ?? [])
			{
				ScanCodeTypeItem? Item = ScanCodeTypeItem.TryCreate(Kind, this.IsGeneralScan);
				if (Item is not null)
					this.CodeTypes.Add(Item);
			}

			foreach (ScanCodeTypeRow Row in ScanCodeTypeRow.Pair(this.CodeTypes))
				this.CodeTypeRows.Add(Row);
		}

		[RelayCommand(CanExecute = nameof(CanSwitchMode))]
		private void SwitchMode()
		{
			this.IsAutomaticScan = !this.IsAutomaticScan;
		}

		[RelayCommand(CanExecute = nameof(CanSwitchCamera))]
		private void SwitchCamera()
		{
			int Index = this.cameras.FindIndex(Camera => Camera.Id == this.SelectedCamera?.Id);
			this.ResetScannerSession();
			this.SelectedCamera = this.cameras[(Index + 1) % this.cameras.Count];
		}

		[RelayCommand(CanExecute = nameof(CanUseTorch))]
		private void SwitchTorch()
		{
			this.IsTorchOn = !this.IsTorchOn;
		}

		private static bool CanPickPhoto() => false; // Disabled for now

		[RelayCommand(CanExecute = nameof(CanPickPhoto))]
		private async Task PickPhoto()
		{
#if ANDROID
			// Platform-specific implementation previously in page; keep placeholder for future
			await Task.CompletedTask;
#else
			await Task.CompletedTask;
#endif
		}


		/// <inheritdoc />
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			if (this.disposed)
				return;

			LocalizationManager.Current.PropertyChanged += this.LocalizationManagerEventHandler;

		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync() => MainThread.InvokeOnMainThreadAsync(() => this.disposalTask ??= this.DisposeCoreAsync());

		/// <summary>Cancels scanner work and releases subscriptions through the view-model lifecycle.</summary>
		/// <returns>A task representing completion of view-model cleanup.</returns>
		public virtual async ValueTask DisposeAsync()
		{
			await this.OnDisposeAsync();
			GC.SuppressFinalize(this);
		}

		private async Task DisposeCoreAsync()
		{
			this.disposed = true;
			LocalizationManager.Current.PropertyChanged -= this.LocalizationManagerEventHandler;

			this.EndScannerSession();
			this.AttachCamera(null);

			// A scanner that is removed without delivering a result completes its waiter exactly once, with no result.
			TaskCompletionSource<string?>? TaskSource = this.navigationArgs?.QrCodeScanned;
			if (this.navigationArgs is not null)
				this.navigationArgs.QrCodeScanned = null;
			TaskSource?.TrySetResult(null);

			await base.OnDisposeAsync();
		}

		private void LocalizationManagerEventHandler(object? Sender, PropertyChangedEventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.OnPropertyChanged(nameof(this.LocalizedQrPageTitle));
				this.OnPropertyChanged(nameof(this.FeedbackDescription));
				this.OnPropertyChanged(nameof(this.TorchDescription));
				this.OnPropertyChanged(nameof(this.CodeTypesTitle));

				foreach (ScanCodeTypeItem Item in this.CodeTypes)
					Item.RefreshLabel();
			});
		}

		/// <summary>Changes between camera scanning and manual entry.</summary>
		/// <param name="IsAutomaticScan">Whether to use the camera.</param>
		/// <returns>A completed task after updating the mode.</returns>
		public Task DoSwitchMode(bool IsAutomaticScan)
		{
			this.IsAutomaticScan = IsAutomaticScan;
			return Task.CompletedTask;
		}

		/// <summary>Applies the existing acceptance rules, prepares the value, and presents scan feedback.</summary>
		/// <param name="ScannedText">The decoded value.</param>
		/// <returns>A task representing feedback and result delivery.</returns>
		public Task SetScannedText(string? ScannedText) => this.ProcessCandidateAsync(ScannedText);

		/// <summary>
		/// Closes the scan page and then delivers the result to the waiting caller.
		/// </summary>
		/// <remarks>
		/// The result is delivered only once the page is no longer shown. If navigation leaves the page on screen, the waiter
		/// is kept, scanning resumes, and a prepared value can be retried, so the caller still receives exactly one result.
		/// </remarks>
		/// <param name="Url">The accepted value, or <c>null</c> when the scan is cancelled.</param>
		/// <returns>A task representing navigation and result delivery.</returns>
		private async Task TrySetResultAndClosePageAsync(string? Url)
		{
			if (this.closing)
				return;

			this.closing = true;
			string? ScannedValue = this.ScannedText;
			TaskCompletionSource<string?>? TaskSource = this.navigationArgs?.QrCodeScanned;
			if (this.navigationArgs is not null)
				this.navigationArgs.QrCodeScanned = null;

			this.State = QrScannerState.Closing;
			this.EndScannerSession();

			await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				try
				{
					await base.GoBack();
				}
				catch (Exception ex)
				{
					ServiceRef.LogService.LogException(ex);
				}
			});

			if (this.disposed || !ReferenceEquals(ServiceRef.NavigationService.CurrentPage?.BindingContext, this))
			{
				TaskSource?.TrySetResult(Url);
				return;
			}

			ServiceRef.LogService.LogWarning("QrScannerCloseFailed",
				new KeyValuePair<string, object?>("HasResult", Url is not null));

			if (this.navigationArgs is not null)
				this.navigationArgs.QrCodeScanned = TaskSource;

			this.closing = false;
			this.BeginScannerSession();

			if (Url is not null)
			{
				// Keep the prepared value for an explicit retry, and pause before picking the same code up again automatically.
				this.retryCandidate = Url;
				this.SuppressCandidate(ScannedValue, DateTime.UtcNow.Add(unavailableCandidateCooldown));
				this.State = QrScannerState.Unavailable;
			}
		}

		#region Properties

		/// <summary>
		/// The manually typed QR text
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(OpenUrlCommand))]
		private string? manualText;

		/// <summary>
		/// The scanned QR text
		/// </summary>
		[ObservableProperty]
		private string? scannedText;

		/// <summary>
		/// Gets or sets whether the QR scanning is automatic or manual.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowScanLine))]
		private bool isAutomaticScan = true;

		partial void OnIsAutomaticScanChanged(bool value)
		{
			this.ResetScannerSession();
		}

		/// <summary>
		/// If camera should be detecting (bound to view control)
		/// </summary>
		[ObservableProperty]
		private bool isDetecting;

		/// <summary>
		/// Torch state
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(TorchDescription))]
		private bool isTorchOn;

		/// <summary>
		/// What the scanner lists under "You can scan codes to": the symbol of each kind of code it takes, and what scanning it
		/// does.
		/// </summary>
		public ObservableCollection<ScanCodeTypeItem> CodeTypes { get; } = [];

		/// <summary>
		/// The lines of <see cref="CodeTypes"/>, two by two, for the scanner's two-column list.
		/// </summary>
		public ObservableCollection<ScanCodeTypeRow> CodeTypeRows { get; } = [];

		/// <summary>
		/// Gets whether the scanner lists what codes it takes.
		/// </summary>
		public bool HasCodeTypes => this.CodeTypes.Count > 0;

		/// <summary>
		/// Gets whether this is the general scanner, rather than a scan for one kind of code.
		/// </summary>
		public bool IsGeneralScan => this.navigationArgs?.IsGeneralScan ?? false;

		/// <summary>
		/// The heading of the list below the camera: what codes can do in the general scanner, or which codes a scan for one
		/// kind of code takes.
		/// </summary>
		public string CodeTypesTitle => ServiceRef.Localizer[this.IsGeneralScan
			? nameof(AppResources.ScanCanDoTitle) : nameof(AppResources.ScanPurposeTitle)];

		/// <summary>
		/// The localized page title text to display.
		/// </summary>
		public string LocalizedQrPageTitle
		{
			get
			{
				if (this.navigationArgs?.QrTitle is not null)
					return ServiceRef.Localizer[this.navigationArgs.QrTitle];

				return string.Empty;
			}
		}

		/// <summary>
		/// If the scanned code can be opened
		/// </summary>
		public bool CanOpenScanned => this.CanOpen(this.ScannedText);

		/// <summary>
		/// If the manual code can be opened
		/// </summary>
		public bool CanOpenManual => this.CanSwitchMode && this.State != QrScannerState.Validating && this.CanOpen(this.ManualText);

		#endregion

		/// <summary>
		/// Decides what happens with a scanned or typed code, through the QR service that opened the scanner.
		/// </summary>
		/// <param name="Candidate">The trimmed text.</param>
		/// <returns>The decision.</returns>
		private ScanDecision Decide(string Candidate)
		{
			if (this.navigationArgs?.Decide is Func<string, ScanDecision> DecideCode)
				return DecideCode(Candidate);

			return new ScanDecision(this.IsPermittedText(Candidate) ? ScanOutcome.Open : ScanOutcome.NotUsableHere,
				ScanCodeKinds.FromText(Candidate));
		}

		/// <summary>
		/// Checks whether text can be submitted. When the QR service decides on codes, any text can, since the scanner then
		/// says what happens with it.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>Whether the text can be submitted.</returns>
		private bool CanOpen(string? Text)
		{
			string? Url = Text?.Trim();
			if (string.IsNullOrEmpty(Url))
				return false;

			if (this.navigationArgs?.Decide is not null)
				return true;

			return this.IsPermittedText(Url);
		}

		/// <summary>
		/// Checks text against the allowed schemes, for a scanner opened without a decision from the QR service.
		/// </summary>
		/// <param name="Url">The trimmed text.</param>
		/// <returns>Whether the text is accepted.</returns>
		private bool IsPermittedText(string Url)
		{
			if (this.navigationArgs?.AllowedSchemas is null || this.navigationArgs.AllowedSchemas.Length == 0)
				return Url.Length > 0;

			if (System.Uri.TryCreate(Constants.UriSchemes.Normalize(Url), UriKind.Absolute, out Uri? Uri))
			{
				foreach (string Schema in this.navigationArgs.AllowedSchemas)
				{
					if (string.Equals(Uri.Scheme, Schema, StringComparison.OrdinalIgnoreCase))
						return true;
				}
			}

			return false;
		}

		[RelayCommand(CanExecute = nameof(CanOpenManual))]
		private Task OpenUrlAsync()
		{
			return this.ProcessCandidateAsync(this.ManualText);
		}

		/// <inheritdoc/>
		public override Task GoBack()
		{
			return this.TrySetResultAndClosePageAsync(null);
		}
	}
}
