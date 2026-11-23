using NeuroAccessMaui.Extensions;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Popups.Photos.Image
{
	/// <summary>
	/// A generic UI component to display an image.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class ImageView
	{
		private const uint durationInMs = 300;

		/// <summary>
		/// Creates a new instance of the <see cref="ImageView"/> class.
		/// </summary>
		public ImageView()
		{
			this.InitializeComponent();
			this.ContentPageModel = new ImageViewModel();
		}

		/// <summary>
		/// Shows the photos of an ID in the current view.
		/// </summary>
		/// <param name="Identity">The ID whose photos to show.</param>
		public void ShowPhotos(LegalIdentity Identity)
		{
			Attachment[]? Attachments = Identity?.Attachments;
			if (Identity is null || Attachments is null || Attachments.Length <= 0)
				return;

			Attachment[] ImageAttachments = Attachments.GetImageAttachments().ToArray();
			if (ImageAttachments.Length <= 0)
				return;

			this.IsVisible = true;

			this.ViewModel<ImageViewModel>().LoadPhotos(Identity);
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				await this.PhotoViewer.FadeToAsync(1d, durationInMs, Easing.SinIn);
			});
		}

		/// <summary>
		/// Hides the photos from view.
		/// </summary>
		public void HidePhotos()
		{
			this.PhotoViewer.Opacity = 0;
			this.ViewModel<ImageViewModel>().ClearPhotos();
			this.IsVisible = false;
		}

		private void CloseIcon_Tapped(object Sender, EventArgs e)
		{
			this.HidePhotos();
		}

		/// <summary>
		/// Gets if photos are showing or not.
		/// </summary>
		/// <returns>If photos are showing</returns>
		public bool PhotosAreShowing()
		{
			return this.PhotoViewer.Opacity > 0 && this.IsVisible;
		}
	}
}
