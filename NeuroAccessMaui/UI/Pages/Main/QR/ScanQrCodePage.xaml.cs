using System.ComponentModel;
using CommunityToolkit.Maui.Layouts;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Animations;
using NeuroAccessMaui.Camera;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Main.QR
{
	/// <summary>Hosts the application camera and presents automatic and manual QR input.</summary>
	public partial class ScanQrCodePage : IAsyncDisposable
	{
		/// <summary>The share of the page's height the panel below the camera may take before it scrolls.</summary>
		private const double maxPanelHeightShare = 0.5;

		private readonly SemaphoreSlim cameraGate = new SemaphoreSlim(1, 1);
		private CameraView? cameraView;
		private bool pageVisible;
		private bool disposed;
		private Task? disposalTask;
		private int feedbackVersion;
		private int cameraGateUsers;
		private TaskCompletionSource<bool>? cameraGateIdle;

		/// <summary>Initializes the scanner presentation and its view model.</summary>
		public ScanQrCodePage()
		{
			this.BindingContext = new ScanQrCodeViewModel();
			this.InitializeComponent();
			this.LinkEntry.Keyboard = Keyboard.Url;
			this.LinkEntry.IsSpellCheckEnabled = false;
			this.LinkEntry.IsTextPredictionEnabled = false;
			this.ScanFrameHost.SizeChanged += this.ScanFrameHostSizeChanged;
			this.SizeChanged += this.PageSizeChanged;
			this.ScanArea.SizeChanged += this.ScanAreaSizeChanged;
			this.ScanFeedback.SizeChanged += this.ScanFrameMoved;
			this.ScanFrameHost.SizeChanged += this.ScanFrameMoved;
			this.ScanArea.SizeChanged += this.ScanFrameMoved;
			this.CameraHost.SizeChanged += this.ScanFrameMoved;

			// The panel below the camera is a sheet that sits on the bottom edge, so only its top corners are rounded.
			double SheetRadius = KitShapes.Radius("SheetCornerRadius");
			this.CodeTypesPanel.StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(SheetRadius, SheetRadius, 0, 0) };

			StateContainer.SetCurrentState(this.GridWithAnimation, "AutomaticScan");
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();
			await this.Dispatcher.DispatchAsync(async () =>
			{
				if (this.disposed)
					return;
				this.pageVisible = true;
				ScanQrCodeViewModel ViewModel = this.ViewModel<ScanQrCodeViewModel>();
				ViewModel.BeginScannerSession();
				ViewModel.PropertyChanged -= this.ViewModelPropertyChanged;
				ViewModel.PropertyChanged += this.ViewModelPropertyChanged;
				await this.SynchronizePresentationAsync();
			});
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			try
			{
				await this.Dispatcher.DispatchAsync(async () =>
				{
					this.HideScanner();
					if (!await this.EnterCameraGateAsync())
						return;
					try { await this.StopCameraAsync(); }
					finally { this.ExitCameraGate(); }
				});
			}
			finally { await base.OnDisappearingAsync(); }
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync() => this.Dispatcher.DispatchAsync(() => this.disposalTask ??= this.DisposeCoreAsync());

		/// <summary>Releases camera resources through the page's asynchronous lifecycle.</summary>
		/// <returns>A task representing completion of page cleanup.</returns>
		public virtual async ValueTask DisposeAsync()
		{
			await this.OnDisposeAsync();
			GC.SuppressFinalize(this);
		}

		private async Task DisposeCoreAsync()
		{
			this.disposed = true;
			this.ScanFrameHost.SizeChanged -= this.ScanFrameHostSizeChanged;
			this.SizeChanged -= this.PageSizeChanged;
			this.ScanArea.SizeChanged -= this.ScanAreaSizeChanged;
			this.ScanFeedback.SizeChanged -= this.ScanFrameMoved;
			this.ScanFrameHost.SizeChanged -= this.ScanFrameMoved;
			this.ScanArea.SizeChanged -= this.ScanFrameMoved;
			this.CameraHost.SizeChanged -= this.ScanFrameMoved;
			this.HideScanner();
			await this.EnterCameraGateAsync(AllowDisposing: true);
			try
			{
				if (this.cameraView is not null)
				{
					this.cameraView.Loaded -= this.CameraLoaded;
					try
					{
						try { await this.StopCameraAsync(); }
						finally
						{
							this.ViewModel<ScanQrCodeViewModel>().AttachCamera(null);
							await this.cameraView.ReleaseAsync();
						}
					}
					finally
					{
						this.cameraView.Handler?.DisconnectHandler();
						this.CameraHost.Children.Clear();
						this.cameraView = null;
					}
				}
			}
			finally
			{
				this.ExitCameraGate();
				try
				{
					if (this.cameraGateIdle is not null)
						await this.cameraGateIdle.Task;
					this.cameraGate.Dispose();
				}
				finally { await base.OnDisposeAsync(); }
			}
		}

		private void ScanFrameHostSizeChanged(object? Sender, EventArgs e)
		{
			double Size = Math.Max(0, Math.Min(240, Math.Min(this.ScanFrameHost.Width, this.ScanFrameHost.Height)));
			this.ScanFeedback.WidthRequest = Size;
			this.ScanFeedback.HeightRequest = Size;
		}

		/// <summary>Tells the view model where the scan frame is on the preview, so frames are read there first and the camera meters
		/// its exposure there. The preview fills the camera host, which covers the whole scanner. Called whenever the frame or a
		/// view around it is laid out again, as the frame can move without changing size.</summary>
		private void ScanFrameMoved(object? Sender, EventArgs Args)
		{
			double Width = this.CameraHost.Width;
			double Height = this.CameraHost.Height;
			if (Width <= 0 || Height <= 0 || this.ScanFeedback.Width <= 0 || this.ScanFeedback.Height <= 0)
				return;

			// The frame sits in its host, which sits in the scan area, which sits in the same grid as the camera host.
			double X = this.ScanArea.X + this.ScanFrameHost.X + this.ScanFeedback.X;
			double Y = this.ScanArea.Y + this.ScanFrameHost.Y + this.ScanFeedback.Y;

			this.ViewModel<ScanQrCodeViewModel>().SetScanArea(X / Width, Y / Height, this.ScanFeedback.Width / Width,
				this.ScanFeedback.Height / Height, Width, Height);
		}

		/// <summary>Lets the panel below the camera take at most half the page, so the frame keeps its room with large text.</summary>
		private void PageSizeChanged(object? Sender, EventArgs Args)
		{
			if (this.Height > 0)
				this.CodeTypesScroll.MaximumHeightRequest = this.Height * maxPanelHeightShare;
		}

		/// <summary>Lets the hint, feedback and camera texts below the frame take at most the room between the header and the
		/// panel, and scroll there, so large text is never cut off. The frame shrinks to make room.</summary>
		private void ScanAreaSizeChanged(object? Sender, EventArgs Args)
		{
			double Available = this.ScanArea.Height - this.ScanArea.Padding.VerticalThickness - this.ScanArea.RowSpacing;
			if (Available > 0)
				this.StatusScroll.MaximumHeightRequest = Available;
		}

		private void HideScanner()
		{
			this.feedbackVersion++;
			this.pageVisible = false;
			this.ScanFeedback.CancelAnimations();
			this.ManualFeedback.CancelAnimations();
			ScanQrCodeViewModel ViewModel = this.ViewModel<ScanQrCodeViewModel>();
			ViewModel.PropertyChanged -= this.ViewModelPropertyChanged;
			ViewModel.EndScannerSession();
		}

		private async void ViewModelPropertyChanged(object? Sender, PropertyChangedEventArgs e)
		{
			try
			{
				// Apply the completed view-model change, including its dependent properties.
				await Task.Yield();
				await this.Dispatcher.DispatchAsync(async () =>
				{
					if (!this.pageVisible || this.disposed)
						return;
					ScanQrCodeViewModel ViewModel = this.ViewModel<ScanQrCodeViewModel>();
					if (e.PropertyName == nameof(ScanQrCodeViewModel.State))
					{
						if (ViewModel.State is QrScannerState.Starting or QrScannerState.Unavailable or QrScannerState.CameraUnavailable or QrScannerState.Closing)
							await this.SynchronizePresentationAsync();
						await this.AnimateFeedbackAsync();
					}
					else if (e.PropertyName is nameof(ScanQrCodeViewModel.IsAutomaticScan) or
						nameof(ScanQrCodeViewModel.IsTorchOn) or nameof(ScanQrCodeViewModel.SelectedCamera))
						await this.SynchronizePresentationAsync();
				});
			}
			catch (OperationCanceledException) { }
			catch (Exception Ex) { ServiceRef.LogService.LogException(Ex); }
		}

		private async Task AnimateFeedbackAsync()
		{
			int Version = ++this.feedbackVersion;
			this.ScanFeedback.CancelAnimations();
			this.ManualFeedback.CancelAnimations();
			this.ScanFeedback.Scale = 1;
			this.ManualFeedback.Scale = 1;
			if (!this.pageVisible || MotionPreferences.ReduceMotion)
				return;
			ScanQrCodeViewModel ViewModel = this.ViewModel<ScanQrCodeViewModel>();
			VisualElement Feedback = ViewModel.IsAutomaticScan ? this.ScanFeedback : this.ManualFeedback;
			QrScannerState State = ViewModel.State;
			await Feedback.ScaleToAsync(State is QrScannerState.Ready or QrScannerState.Rejected or QrScannerState.Unavailable ? 0.94 : 1, 140, Easing.CubicOut);
			if ((State is QrScannerState.Rejected or QrScannerState.Unavailable) && Version == this.feedbackVersion && this.pageVisible)
				await Feedback.ScaleToAsync(1, 140, Easing.CubicOut);
		}

		private async void CameraLoaded(object? Sender, EventArgs e)
		{
			try { await this.Dispatcher.DispatchAsync(this.SynchronizePresentationAsync); }
			catch (Exception Ex) { ServiceRef.LogService.LogException(Ex); }
		}

		private async Task SynchronizePresentationAsync()
		{
			if (!await this.EnterCameraGateAsync())
				return;
			try
			{
				if (!this.pageVisible || this.disposed)
					return;
				ScanQrCodeViewModel ViewModel = this.ViewModel<ScanQrCodeViewModel>();
				string DesiredState = ViewModel.IsAutomaticScan ? "AutomaticScan" : "ManualScan";
				if (StateContainer.GetCurrentState(this.GridWithAnimation) != DesiredState)
				{
					await this.StopCameraAsync();
					this.LinkEntry.Unfocus();
					if (MotionPreferences.ReduceMotion)
						StateContainer.SetCurrentState(this.GridWithAnimation, DesiredState);
					else
						await StateContainer.ChangeStateWithAnimation(this.GridWithAnimation, DesiredState, CancellationToken.None);
					if (!this.pageVisible || this.disposed || ViewModel.IsAutomaticScan != (DesiredState == "AutomaticScan"))
						return;
					if (!ViewModel.IsAutomaticScan)
						this.LinkEntry.Focus();
				}
				if (!ViewModel.IsAutomaticScan || ViewModel.State is QrScannerState.CameraUnavailable or QrScannerState.Closing)
				{
					await this.StopCameraAsync();
					return;
				}
				if (this.cameraView is null)
				{
					this.cameraView = new CameraView
					{
						HorizontalOptions = LayoutOptions.Fill,
						VerticalOptions = LayoutOptions.Fill,
						Options = new CameraOptions
						{
							PreferRearCamera = true,
							ContinuousAutoFocus = true,
							CloseFocus = true,
							TargetResolution = new Size(1280, 720),
							FrameDeliveryInterval = TimeSpan.FromMilliseconds(200)
						}
					};
					this.cameraView.Loaded += this.CameraLoaded;
					ViewModel.AttachCamera(this.cameraView);
					this.CameraHost.Children.Add(this.cameraView);
				}
				await ViewModel.StartCameraAsync();
				if (!this.pageVisible || !ViewModel.IsAutomaticScan || ViewModel.State is QrScannerState.CameraUnavailable or QrScannerState.Closing)
					await this.StopCameraAsync();
				else if (!await this.TrySetTorchAsync(ViewModel.IsTorchOn) && ViewModel.IsTorchOn)
					ViewModel.IsTorchOn = false; // The light didn't come on, so the light button says so.
			}
			catch (OperationCanceledException) { }
			catch (Exception)
			{
				this.ViewModel<ScanQrCodeViewModel>().HandleCameraFailure();
				await this.StopCameraAsync();
			}
			finally { this.ExitCameraGate(); }
		}

		/// <summary>Tracks admitted camera operations so disposal can wait for all of them.</summary>
		/// <param name="AllowDisposing">Whether this operation performs final camera cleanup.</param>
		/// <returns>Whether the operation entered the camera gate.</returns>
		private async Task<bool> EnterCameraGateAsync(bool AllowDisposing = false)
		{
			// Admission and user counts are confined to the page dispatcher.
			if (this.disposed && !AllowDisposing)
				return false;

			if (this.cameraGateUsers++ == 0)
				this.cameraGateIdle = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			await this.cameraGate.WaitAsync();
			return true;
		}

		/// <summary>Releases the camera gate and signals when all admitted operations have exited.</summary>
		private void ExitCameraGate()
		{
			this.cameraGate.Release();
			if (--this.cameraGateUsers == 0)
				this.cameraGateIdle?.TrySetResult(true);
		}

		private async Task StopCameraAsync()
		{
			if (this.cameraView is null)
				return;
			await this.TrySetTorchAsync(false);
			await this.cameraView.StopPreviewAsync();
		}

		/// <summary>Turns the camera light on or off, only on a camera that reports a flash unit.</summary>
		/// <remarks>Cameras without a flash, such as most front cameras and emulators, fail when asked to change the light, even
		/// to turn it off. A failing light is logged and never counts as a camera failure, so scanning goes on.</remarks>
		/// <param name="IsEnabled">Whether the light should be on.</param>
		/// <returns>Whether the light was changed.</returns>
		private async Task<bool> TrySetTorchAsync(bool IsEnabled)
		{
			CameraView? Camera = this.cameraView;
			if (Camera is null || Camera.SelectedCamera?.SupportsTorch != true || Camera.Controller is not ICameraController Controller)
				return false;

			try
			{
				await Controller.SetTorchAsync(IsEnabled, CancellationToken.None);
				return true;
			}
			catch (OperationCanceledException)
			{
				return false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogWarning("QrScannerTorchFailed",
					new KeyValuePair<string, object?>("Enable", IsEnabled),
					new KeyValuePair<string, object?>("ExceptionType", Ex.GetType().Name));
				return false;
			}
		}
	}
}
