using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Photos;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Popups.Image
{


	/// <summary>
	/// View model for the popup that shows photos large: the photos of an ID, or those attached to a contract. They are loaded
	/// by <see cref="PhotosLoader"/>, which loads only photos it can check.
	/// </summary>
	public partial class ImagesViewModel : BasePopupViewModel
	{
		private readonly PhotosLoader photosLoader;

		/// <summary>
		/// Creates the view model for showing photos of an ID.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Only">The photos to show, or null for all. Only those the ID itself holds are shown.</param>
		public ImagesViewModel(LegalIdentity Identity, Attachment[]? Only = null)
		{
			this.Photos = new ObservableCollection<Photo>();
			this.photosLoader = new PhotosLoader(this.Photos);
			this.Load(() => this.photosLoader.LoadPhotos(Identity, Only, SignWith.LatestApprovedIdOrCurrentKeys, this.PhotosLoaded));
		}

		/// <summary>
		/// Creates the view model for showing the photos attached to a contract.
		/// </summary>
		/// <param name="Contract">The contract.</param>
		public ImagesViewModel(Contract Contract)
		{
			this.Photos = new ObservableCollection<Photo>();
			this.photosLoader = new PhotosLoader(this.Photos);
			this.Load(() => this.photosLoader.LoadContractPhotos(Contract, SignWith.LatestApprovedIdOrCurrentKeys, this.PhotosLoaded));
		}

		/// <summary>
		/// Holds the list of photos to display.
		/// </summary>
		public ObservableCollection<Photo> Photos { get; set; }

		/// <summary>
		/// Gets or sets whether a user can swipe to see the photos.
		/// </summary>
		[ObservableProperty]
		private bool isSwipeEnabled;

		/// <summary>
		/// Starts loading the photos.
		/// </summary>
		/// <param name="Start">Starts the loading.</param>
		private void Load(Func<Task<Photo?>> Start)
		{
			this.photosLoader.CancelLoadPhotos();
			this.IsSwipeEnabled = false;

			_ = Start();
		}

		/// <summary>
		/// Lets the user swipe once more than one photo is loaded.
		/// </summary>
		private void PhotosLoaded()
		{
			MainThread.BeginInvokeOnMainThread(() => this.IsSwipeEnabled = this.Photos.Count > 1);
		}

		protected override Task OnPopAsync()
		{
			this.photosLoader.CancelLoadPhotos();
			return base.OnPopAsync();
		}
		/// <summary>
		/// Cancels
		/// </summary>
		[RelayCommand]
		private async Task Cancel()
		{
			await ServiceRef.PopupService.PopAsync();
		}
	}
}
