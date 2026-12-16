using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Toasts;

namespace NeuroAccessMaui.UI.Pages.Identity.TransferIdentity
{
	/// <summary>
	/// The view model to bind to for when displaying identities.
	/// </summary>
	public partial class TransferIdentityViewModel : QrXmppViewModel, IDisposable
	{
		private bool isDisposed;
		private Timer? timer;

		/// <summary>
		/// Creates an instance of the <see cref="TransferIdentityViewModel"/> class.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public TransferIdentityViewModel(TransferIdentityNavigationArgs? Args)
			: base()
		{
			if (Args is not null)
				this.Uri = Args.Uri;
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (this.Uri is not null)
			{
				this.QrCodeWidth = 400;
				this.QrCodeHeight = 400;
				this.GenerateQrCode(this.Uri);
			}

			this.timer = new Timer(this.Timeout, null, 60000, 60000);
		}

		private void Timeout(object? _)
		{
			this.timer?.Dispose();
			this.timer = null;

			MainThread.BeginInvokeOnMainThread(async () =>
			{
				await this.GoBack();
			});
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			this.timer?.Dispose();
			this.timer = null;

			return base.OnDisposeAsync();
		}

		#region Properties

		/// <summary>
		/// Uri date of the identity
		/// </summary>
		[ObservableProperty]
		private string? uri;

		#endregion

		/// <summary>
		/// Copies the link that moves the ID to another phone. It opens the PIN, the ID's keys and the account's password
		/// hash, so it is marked as sensitive.
		/// </summary>
		/// <returns>A task that completes when the link is copied.</returns>
		[RelayCommand]
		private async Task CopyUriToClipboardAsync()
		{
			if (string.IsNullOrEmpty(this.Uri))
				return;

			await SensitiveClipboard.SetTextAsync(this.Uri);
			await ServiceRef.ToastService.ShowDoneAsync(ServiceRef.Localizer[nameof(AppResources.AlertCopied)]);
		}

		#region ILinkableView

		/// <summary>
		/// Title of the current view
		/// </summary>
		public override Task<string> Title => Task.FromResult(ContactInfo.GetFriendlyName(ServiceRef.TagProfile.LegalIdentity!));

		#endregion

		/// <summary>
		/// <see cref="IDisposable.Dispose"/>
		/// </summary>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// <see cref="IDisposable.Dispose"/>
		/// </summary>
		protected virtual void Dispose(bool disposing)
		{
			if (this.isDisposed)
				return;

			if (disposing)
			{
				this.timer?.Dispose();
				this.timer = null;
			}

			this.isDisposed = true;
		}
	}
}
