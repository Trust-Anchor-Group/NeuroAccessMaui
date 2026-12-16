using NeuroAccessMaui.Camera;

namespace NeuroAccessMaui.Services.Kyc.Photography;

/// <summary>Adapts the native camera view without changing its capture or permission behavior.</summary>
/// <remarks>
/// The preview stays small, while still photos are taken at about 12 megapixels at JPEG quality 92. The photo is the
/// camera's own file, with its metadata, and is sent to the provider without any change, so its size is set here: a
/// full-sensor photo at the highest quality could be larger than the server accepts.
/// </remarks>
internal sealed class NativeKycPhotoCamera : IKycPhotoCamera
{
	/// <summary>The JPEG quality of still photos.</summary>
	private const int photoJpegQuality = 92;

	/// <summary>The largest still photo size: about 12.6 megapixels, which fits the common 12 megapixel sensor modes.</summary>
	private static readonly Size photoResolution = new Size(4096d, 3072d);

	private readonly CameraView preview;

	internal NativeKycPhotoCamera(CameraView Preview, bool IsSelfie)
	{
		this.preview = Preview;
		this.preview.Options = new CameraOptions
		{
			PreferRearCamera = !IsSelfie,
			FrameDeliveryInterval = TimeSpan.FromMilliseconds(250),
			PreviewScaling = CameraPreviewScaling.Fill,
			TargetFps = 15,
			TargetResolution = new Size(1280d, 720d),
			PhotoResolution = photoResolution,
			JpegQuality = photoJpegQuality
		};
	}

	/// <inheritdoc/>
	public bool IsReady => this.preview.Controller is not null;
	/// <inheritdoc/>
	public bool IsPreviewRunning => this.preview.IsPreviewRunning;
	/// <inheritdoc/>
	public CameraDescriptor? SelectedCamera { get => this.preview.SelectedCamera; set => this.preview.SelectedCamera = value; }
	/// <inheritdoc/>
	public Task<bool> RequestPermissionAsync() => ServiceRef.PermissionService.CheckCameraPermissionAsync();
	/// <inheritdoc/>
	public Task<IReadOnlyList<CameraDescriptor>> GetAvailableCamerasAsync(CancellationToken CancellationToken) => CameraView.GetAvailableCamerasAsync(CancellationToken);
	/// <inheritdoc/>
	public Task StartPreviewAsync(CancellationToken CancellationToken) => this.preview.StartPreviewAsync(CancellationToken);
	/// <inheritdoc/>
	public Task StopPreviewAsync() => this.preview.StopPreviewAsync();
	/// <inheritdoc/>
	public Task ReleaseAsync() => this.preview.ReleaseAsync();
	/// <inheritdoc/>
	public Task<byte[]?> CapturePhotoAsync(CancellationToken CancellationToken) => this.preview.CapturePhotoAsync(CancellationToken);
	/// <inheritdoc/>
	public Task SetTorchAsync(bool IsEnabled, CancellationToken CancellationToken) =>
		this.preview.Controller?.SetTorchAsync(IsEnabled, CancellationToken) ?? Task.CompletedTask;
}
