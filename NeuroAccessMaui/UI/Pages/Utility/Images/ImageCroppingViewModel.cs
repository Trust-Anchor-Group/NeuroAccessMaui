using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.UI.Controls;
using Waher.Content.QR.Serialization;

namespace NeuroAccessMaui.UI.Pages.Utility.Images
{
	/// <summary>
	/// The ViewModel for <see cref="ImageCroppingPage"/>.
	/// Handles cropping commands and navigation logic.
	/// </summary>
	public partial class ImageCroppingViewModel : BaseViewModel
	{
		/// <summary>
		/// The navigation arguments passed when the page was opened.
		/// </summary>
		private readonly ImageCroppingNavigationArgs? args;

		/// <summary>
		/// A direct reference to the ImageCropperView control,
		/// so we can call PerformCrop.
		/// </summary>
		[ObservableProperty]
		private ImageCropperView? imageCropperView;

		/// <summary>
		/// If the cropper is closing, after Continue, Cancel or the phone's back button. Further taps are ignored, so the
		/// cropper closes once and never also closes the page under it.
		/// </summary>
		private bool isClosing;

		/// <summary>
		/// Initializes a new instance of the <see cref="ImageCroppingViewModel"/> class.
		/// </summary>
		/// <param name="args">The navigation args containing the source image, TCS, etc.</param>
		public ImageCroppingViewModel(ImageCroppingNavigationArgs? args)
		{
			this.args = args;
		}

		/// <summary>
		/// Called when the page appears.
		/// Assigns the incoming source to the cropper control.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			if (this.args?.Source is not null && this.ImageCropperView is not null)
			{
				// Assign the incoming source to the cropper control.
				this.ImageCropperView.ImageSource = this.args.Source;
			}

			if (this.args?.OutputResolution is not null && this.ImageCropperView is not null)
			{
				this.ImageCropperView.OutputMaxResolution = this.args.OutputResolution.Value;
			}

			if (this.args?.CropMode is not null && this.ImageCropperView is not null)
			{
				this.ImageCropperView.CropMode = this.args.CropMode;
			}
		}

		/// <summary>
		/// Command to perform the actual crop and return the result.
		/// </summary>
		/// <returns>A task representing the asynchronous crop operation.</returns>
		[RelayCommand]
		private async Task CropAsync()
		{
			if (this.ImageCropperView is null || this.args is null || this.isClosing)
				return;

			this.isClosing = true;

			//Run the crop operation on a background thread.
			await Task.Run(() =>
			{
				// No photo is the answer for Cancel, so a crop that gives none, or fails, is passed on as an error.
				try
				{
					byte[]? CroppedResult = this.ImageCropperView.PerformCrop();
					if (CroppedResult is null)
						this.args.CompletionSource?.TrySetException(new InvalidOperationException("The photo could not be cropped."));
					else
						this.args.CompletionSource?.TrySetResult(CroppedResult);
				}
				catch (Exception Ex)
				{
					this.args.CompletionSource?.TrySetException(Ex);
				}
			});
			// Then pop navigation.
			await base.GoBack();
		}

		/// <summary>
		/// Command to cancel cropping and return a null result.
		/// </summary>
		/// <returns>A task representing the asynchronous cancel operation.</returns>
		[RelayCommand]
		private Task CancelAsync()
		{
			return this.GoBack();
		}

		/// <summary>
		/// Closes the cropper. When no photo was cropped, as with Cancel or the phone's back button, it returns no photo, so
		/// the page that opened the cropper keeps what it had.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		public override async Task GoBack()
		{
			if (this.isClosing)
				return;

			this.isClosing = true;
			this.args?.CompletionSource?.TrySetResult(null);
			await base.GoBack();
		}

		/// <summary>
		/// Returns no photo when the cropper is removed without being closed, such as when the app goes back to its start, so
		/// the page that opened it never waits for ever.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		public override Task OnDisposeAsync()
		{
			this.args?.CompletionSource?.TrySetResult(null);
			return base.OnDisposeAsync();
		}

		/// <summary>
		/// Command to rotate the image by 90 degrees.
		/// </summary>
		/// <returns>A task representing the asynchronous rotate operation.</returns>
		[RelayCommand]
		private Task RotateAsync()
		{
			if (this.ImageCropperView is not null)
			{
				// Increment the rotation angle by 90 degrees.
				double NewRotation = this.ImageCropperView.RotationAngle + 90;
				// Normalize the rotation angle to stay within 0-359 degrees.
				this.ImageCropperView.RotationAngle = NewRotation % 360;
			}
			return Task.CompletedTask;
		}
	}
}
