using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Main.Home;
using NeuroAccessMaui.UI.Pages.Petitions;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity.ShowId
{
	/// <summary>
	/// View model for Show my ID: the code of the user's ID, large, for someone else to scan, with the user's picture, name
	/// and the state of the ID. It says what whoever scans the code can do with it, and lists all that the ID holds. The page
	/// closes by itself after a minute.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The pages that open it go through <see cref="OwnIdActions.ShowMyIdAsync"/>. Copying the link, by tapping the code, goes
	/// through <see cref="OwnIdActions.ShareAsync"/> too.
	/// </para>
	/// <para>
	/// The count to closing runs only while the page is shown: it starts when the page appears, stops when it disappears, and
	/// it never goes back from a page that is not the one on top, so it can never close another page.
	/// </para>
	/// </remarks>
	public partial class ShowIdViewModel : QrXmppViewModel
	{
		/// <summary>
		/// The start of the name of a photo that is the ID's own picture.
		/// </summary>
		private const string profilePhotoPrefix = "ProfilePhoto";

		/// <summary>
		/// The scale of the code's image, so it stays sharp when it fills the width of a phone.
		/// </summary>
		private const int codeResolutionScale = 3;

		private readonly IIdCardService idCardService;
		private readonly PhotosLoader photosLoader = new();
		private IDispatcherTimer? timer;
		private int secondsLeft;
		private int loadVersion;

		/// <summary>
		/// If the page is shown: it has appeared, and not disappeared since. Only read and written on the main thread.
		/// </summary>
		private bool isShown;

		/// <summary>
		/// Creates the view model for Show my ID.
		/// </summary>
		public ShowIdViewModel()
			: base()
		{
			this.idCardService = ServiceRef.Provider.GetRequiredService<IIdCardService>();
			this.QrResolutionScale = codeResolutionScale;
		}

		#region Lifecycle

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();
			await MainThread.InvokeOnMainThreadAsync(this.Show);
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			await MainThread.InvokeOnMainThreadAsync(this.Hide);
			await base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.Hide();

				if (this.timer is not null)
				{
					this.timer.Tick -= this.Timer_Tick;
					this.timer = null;
				}
			});

			this.photosLoader.CancelLoadPhotos();
			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Shows the code of the user's ID, if it can be shown, and starts the count to closing. The card and the picture are
		/// read afterwards, without holding up the page. Runs on the main thread.
		/// </summary>
		private void Show()
		{
			// A page that was already left, or closed, while it was being opened is not on top, and starts nothing.
			if (!this.IsOnTop())
				return;

			this.isShown = true;

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			int Version = Interlocked.Increment(ref this.loadVersion);

			if (Identity is null || !CanBeShown(Identity))
			{
				// Only an approved ID that has not expired is shown, also if the page was opened some other way.
				this.RemoveQrCode();
				this.CanShowId = false;
				this.KeepsScreenBright = false;
				this.StopTimer();
				return;
			}

			this.CanShowId = true;
			this.ShowIdentity(Identity);
			this.StartTimer();
			this.KeepsScreenBright = true;

			_ = this.LoadCardAsync(Version);
			_ = this.LoadPhotoAsync(Identity, Version);
		}

		/// <summary>
		/// Notes that the page is no longer shown, and stops the count to closing. Runs on the main thread.
		/// </summary>
		private void Hide()
		{
			this.isShown = false;
			this.KeepsScreenBright = false;
			this.StopTimer();
		}

		#endregion

		#region The ID

		/// <summary>
		/// If the screen is kept on at full brightness, so the code scans well: while the page is shown with a code, and at most
		/// for the minute the page stays open, also while a sheet over it keeps the page from closing. The page applies it.
		/// </summary>
		[ObservableProperty]
		private bool keepsScreenBright;

		/// <summary>
		/// If the user's ID can be shown: it is approved and has not expired. While it can't, the page shows no code and says
		/// why.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CantShowId))]
		private bool canShowId = true;

		/// <summary>
		/// The name under the picture: the person's name, or else the phone number or email address the ID holds.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasDisplayName))]
		private string? displayName;

		/// <summary>
		/// The name the picture's initials are made from, or null to show a person.
		/// </summary>
		[ObservableProperty]
		private string? personName;

		/// <summary>
		/// The stable key that picks the colour of the picture: the user's chat address.
		/// </summary>
		[ObservableProperty]
		private string? colorKey;

		/// <summary>
		/// The ID's picture, or null to show the initials.
		/// </summary>
		[ObservableProperty]
		private ImageSource? profilePhoto;

		/// <summary>
		/// The state of the ID, in the words Home uses.
		/// </summary>
		[ObservableProperty]
		private HomeIdCard? card;

		/// <summary>
		/// The state of the ID in words, under the name: who verified it, for a verified ID, or else the state as Home says
		/// it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasStatus))]
		private string? statusText;

		/// <summary>
		/// If the ID is a verified Personal ID, which the line under the name says in the main colour, with a check mark.
		/// </summary>
		[ObservableProperty]
		private bool isVerified;

		/// <summary>
		/// The icon before the state of the ID, or null for none.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasStatusIcon))]
		private Geometry? statusIcon;

		/// <summary>
		/// If the list of what the other person gets shows.
		/// </summary>
		[ObservableProperty]
		private bool hasSharedDetails;

		/// <summary>
		/// What the other person gets: everything the ID holds.
		/// </summary>
		public ObservableCollection<IdDetail> SharedDetails { get; } = [];

		/// <summary>
		/// If the user's ID can't be shown now, so the page says so instead of showing a code.
		/// </summary>
		public bool CantShowId => !this.CanShowId;

		/// <summary>
		/// If the name shows.
		/// </summary>
		public bool HasDisplayName => !string.IsNullOrEmpty(this.DisplayName);

		/// <summary>
		/// If the state of the ID shows.
		/// </summary>
		public bool HasStatus => !string.IsNullOrEmpty(this.StatusText);

		/// <summary>
		/// If an icon shows before the state of the ID.
		/// </summary>
		public bool HasStatusIcon => this.StatusIcon is not null;

		/// <summary>
		/// Gets if an ID can be shown: it is approved and has not passed its last valid moment.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <returns>If the ID can be shown.</returns>
		private static bool CanBeShown(LegalIdentity Identity)
		{
			IdCardFacts Facts = new()
			{
				IdentityStatus = OwnIdActions.StatusOf(Identity),
				IdentityValidTo = Identity.To == DateTime.MinValue || Identity.To == DateTime.MaxValue ? null : IdCardStateMapper.ToUtc(Identity.To),
				Now = DateTime.UtcNow
			};

			return IdCardStateMapper.IsUsable(Facts);
		}

		/// <summary>
		/// Shows the code, the name and what the other person gets.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		private void ShowIdentity(LegalIdentity Identity)
		{
			string FriendlyName = ContactInfo.GetFriendlyName(Identity);
			string? FullName = Identity[Constants.XmppProperties.FullName];
			if (string.IsNullOrWhiteSpace(FullName))
				FullName = ContactInfo.GetFullName(Identity);

			this.GenerateQrCode(Constants.UriSchemes.CreateIdUri(Identity.Id));
			this.PersonName = IdentityViewRules.PersonNameOf(FullName, FriendlyName, Identity.Id);
			this.DisplayName = IdentityViewRules.DisplayNameOf(FullName, FriendlyName, Identity.Id,
				Identity[Constants.XmppProperties.Phone], Identity[Constants.XmppProperties.EMail]);
			this.ColorKey = OwnAddress() ?? Identity.Id;

			this.SharedDetails.Clear();
			foreach (IdDetail Detail in IdDetail.SharedBy(Identity))
				this.SharedDetails.Add(Detail);

			this.HasSharedDetails = this.SharedDetails.Count > 0;
		}

		/// <summary>
		/// Reads the ID card, for the state of the ID.
		/// </summary>
		/// <param name="Version">The reading this belongs to.</param>
		private async Task LoadCardAsync(int Version)
		{
			try
			{
				IdCard Loaded = await this.idCardService.GetAsync();
				HomeIdCard Shown = HomeIdCard.From(Loaded);
				string? Provider = IdentityViewRules.ProviderNameOf(Loaded.Identity?.Provider);
				bool Verified = Loaded.State == IdCardState.Verified;

				string Status = Verified && Provider is not null
					? ServiceRef.Localizer[nameof(AppResources.IdVerifiedBy), Provider].Value
					: Shown.ChipText;

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version != Volatile.Read(ref this.loadVersion))
						return;

					this.Card = Shown;
					this.IsVerified = Verified;
					this.StatusText = Status;
					this.StatusIcon = Verified ? KitIcons.Check : Shown.ChipIcon;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Loads the ID's picture: the photo named as its picture, or else the first photo.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <param name="Version">The reading this belongs to.</param>
		private async Task LoadPhotoAsync(LegalIdentity Identity, int Version)
		{
			try
			{
				Attachment[] Photos = (Identity.Attachments ?? [])
					.Where(Attachment => Attachment.ContentType == Waher.Content.Images.ImageCodec.ContentTypePng ||
						Attachment.ContentType == Waher.Content.Images.ImageCodec.ContentTypeJpg)
					.ToArray();

				Attachment? Picture = Photos.FirstOrDefault(Attachment =>
					Attachment.FileName?.StartsWith(profilePhotoPrefix, StringComparison.OrdinalIgnoreCase) ?? false) ?? Photos.FirstOrDefault();

				if (Picture is null)
					return;

				(byte[]? Binary, string _, int Rotation) = await this.photosLoader.LoadOnePhoto(Identity, Picture,
					SignWith.LatestApprovedIdOrCurrentKeys);
				if (Binary is null)
					return;

				Photo Loaded = new(Binary, Rotation, Picture);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version == Volatile.Read(ref this.loadVersion))
						this.ProfilePhoto = Loaded.Source;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets the user's chat address.
		/// </summary>
		/// <returns>The address, or null if it is not known.</returns>
		private static string? OwnAddress()
		{
			string? Account = ServiceRef.TagProfile.Account;
			string? Domain = ServiceRef.TagProfile.Domain;

			return string.IsNullOrEmpty(Account) || string.IsNullOrEmpty(Domain) ? null : Account + "@" + Domain;
		}

		#endregion

		#region Closing by itself

		/// <summary>
		/// Starts the count to closing the page by itself, from a full minute, so the code is not left on the screen. Runs on
		/// the main thread, and only while the page is shown.
		/// </summary>
		private void StartTimer()
		{
			if (!this.isShown)
				return;

			this.secondsLeft = Convert.ToInt32(Constants.Timeouts.IdentityAllowedWatch.TotalSeconds);
			this.ResumeTimer();
		}

		/// <summary>
		/// Runs the count to closing the page. Runs on the main thread, and does nothing while the page is not shown or has no
		/// code.
		/// </summary>
		private void ResumeTimer()
		{
			if (!this.isShown || !this.CanShowId)
				return;

			if (this.timer is null)
			{
				this.timer = Application.Current?.Dispatcher.CreateTimer();
				if (this.timer is null)
					return;

				this.timer.Interval = TimeSpan.FromSeconds(1);
				this.timer.Tick += this.Timer_Tick;
			}

			this.timer.Start();
		}

		/// <summary>
		/// Stops the count to closing the page. Runs on the main thread.
		/// </summary>
		private void StopTimer()
		{
			this.timer?.Stop();
		}

		/// <summary>
		/// Counts down, and closes the page when the minute is up. The screen may sleep from then on, also while a sheet over
		/// the page keeps it open. The page is closed only while it is shown and is the one on top; while a sheet is open over
		/// it, it waits for the sheet to close.
		/// </summary>
		private void Timer_Tick(object? Sender, EventArgs Args)
		{
			if (!this.isShown)
			{
				this.StopTimer();
				return;
			}

			if (--this.secondsLeft > 0)
				return;

			this.KeepsScreenBright = false;

			if (!this.IsOnTop())
			{
				this.StopTimer();
				return;
			}

			if (ServiceRef.PopupService.HasOpenPopups)
			{
				this.secondsLeft = 1;
				return;
			}

			this.StopTimer();
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					// Checked again, as the user may have left the page meanwhile.
					if (this.isShown && this.IsOnTop() && !ServiceRef.PopupService.HasOpenPopups)
						await this.GoBack();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});
		}

		/// <summary>
		/// Gets if this page is the one on top, so going back closes it and nothing else.
		/// </summary>
		/// <returns>If the page is on top.</returns>
		private bool IsOnTop()
		{
			return ReferenceEquals(ServiceRef.NavigationService.CurrentPage?.BindingContext, this);
		}

		#endregion

		#region Commands

		/// <summary>
		/// Copies the link to the ID, when the code is tapped, once the user has confirmed who they are, and says so. The count
		/// to closing goes on meanwhile, but the page waits for the PIN sheet to close before it closes.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task CopyLinkAsync()
		{
			string? Link = this.QrCodeUri;
			if (!this.isShown || !this.CanShowId || string.IsNullOrEmpty(Link))
				return;

			try
			{
				await OwnIdActions.ShareAsync(OwnIdShareAct.CopyLink, null, async () =>
				{
					await Clipboard.Default.SetTextAsync(Link);
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.IdCopiedSuccessfully)]);
					return true;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens the scanner, for the user to scan the other person's code instead. The scanner's page hides this one, which
		/// stops the count; it starts again from a full minute when this page appears again.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private static async Task ScanTheirCodeAsync()
		{
			try
			{
				await Services.UI.QR.QrCode.ScanQrCodeAndHandleResult();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		#endregion

		#region ILinkableView

		/// <inheritdoc/>
		public override Task<string> Title => Task.FromResult(ServiceRef.Localizer[nameof(AppResources.IdCardShowMyId)].Value);

		#endregion
	}
}
