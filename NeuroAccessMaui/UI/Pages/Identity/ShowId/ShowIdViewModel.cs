using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Identity.IdentityCard;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity.ShowId
{
	/// <summary>
	/// View model for Show my ID: the user's ID for a person in front of them, who checks it by looking. It shows the ID card
	/// Your ID shows, with a large picture; every detail in the ID under Show more; and the code of the ID, which a tap makes
	/// bigger. "See all details" opens Your ID. Nothing on the page sends, signs or changes anything. The page closes by itself
	/// after a minute.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The pages that open it go through <see cref="OwnIdActions.ShowMyIdAsync"/>. The card and the details are worked out by
	/// <see cref="IdentityCardBuilder"/> and <see cref="IdentityDetailGroups"/>, as on Your ID, so the two always match.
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

		/// <summary>
		/// If Your ID opened the page, so "See all details" goes back to it.
		/// </summary>
		private readonly bool openedFromYourId;

		private IDispatcherTimer? timer;
		private int secondsLeft;
		private int loadVersion;

		/// <summary>
		/// If the page is shown: it has appeared, and not disappeared since. Only read and written on the main thread.
		/// </summary>
		private bool isShown;

		/// <summary>
		/// The ID's picture, once loaded, which the card shows.
		/// </summary>
		private ImageSource? profilePhoto;

		/// <summary>
		/// The ID whose picture <see cref="profilePhoto"/> is, so the picture of another ID is never shown.
		/// </summary>
		private string? photoIdentityId;

		/// <summary>
		/// Creates the view model for Show my ID.
		/// </summary>
		public ShowIdViewModel()
			: base()
		{
			this.idCardService = ServiceRef.Provider.GetRequiredService<IIdCardService>();
			this.openedFromYourId = ServiceRef.NavigationService.PopLatestArgs<ShowIdNavigationArgs>()?.OpenedFromYourId ?? false;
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
		/// Shows the user's ID, if it can be shown, and starts the count to closing. Show more is closed and the code is at its
		/// normal size each time the page opens. The ID card, the details and the picture are read afterwards, without holding
		/// up the page. Runs on the main thread.
		/// </summary>
		private void Show()
		{
			// A page that was already left, or closed, while it was being opened is not on top, and starts nothing.
			if (!this.IsOnTop())
				return;

			this.isShown = true;
			this.IsShowingMore = false;
			this.ShowsLargeCode = false;

			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			int Version = Interlocked.Increment(ref this.loadVersion);

			if (Identity is null || !CanBeShown(Identity))
			{
				// Only an approved ID that has not expired is shown, also if the page was opened some other way.
				this.RemoveQrCode();
				this.CanShowId = false;
				this.CardFace = null;
				this.ShowDetails(null);
				this.KeepsScreenBright = false;
				this.StopTimer();
				return;
			}

			if (!string.Equals(Identity.Id, this.photoIdentityId, StringComparison.Ordinal))
			{
				this.profilePhoto = null;
				this.photoIdentityId = Identity.Id;
			}

			this.CanShowId = true;
			this.GenerateQrCode(Constants.UriSchemes.CreateIdUri(Identity.Id));

			// The card shows at once from the ID itself, and again once the ID card is read, as Your ID shows it.
			this.ShowFace(IdentityCardBuilder.Build(Identity, IdentityViewer.Own, null, IdCheck.Checked, DateTime.UtcNow).Face);

			this.StartTimer();
			this.KeepsScreenBright = true;

			_ = this.LoadAsync(Identity, Version);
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
		/// What the ID card shows, the same as on Your ID, or null while there is nothing to show.
		/// </summary>
		[ObservableProperty]
		private IdentityCardFace? cardFace;

		/// <summary>
		/// If Show more is open, so every detail in the ID shows.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(MoreText))]
		[NotifyPropertyChangedFor(nameof(MoreStateText))]
		private bool isShowingMore;

		/// <summary>
		/// If the code is shown large, over the whole page.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsPage))]
		private bool showsLargeCode;

		/// <summary>
		/// If the ID holds personal details.
		/// </summary>
		[ObservableProperty]
		private bool hasPersonalFields;

		/// <summary>
		/// If the ID holds details about an organization.
		/// </summary>
		[ObservableProperty]
		private bool hasOrganizationFields;

		/// <summary>
		/// If the ID holds other details.
		/// </summary>
		[ObservableProperty]
		private bool hasOtherFields;

		/// <summary>
		/// If the ID says who issued it or when it was approved.
		/// </summary>
		[ObservableProperty]
		private bool hasAboutFields;

		/// <summary>
		/// If the ID holds technical details.
		/// </summary>
		[ObservableProperty]
		private bool hasTechnicalFields;

		/// <summary>
		/// The personal details in the ID, such as the name, date of birth and address.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> PersonalFields { get; } = [];

		/// <summary>
		/// The details about an organization in the ID.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> OrganizationFields { get; } = [];

		/// <summary>
		/// The other details in the ID.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> OtherFields { get; } = [];

		/// <summary>
		/// Who issued the ID and when it was approved.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> AboutFields { get; } = [];

		/// <summary>
		/// The technical details of the ID, such as its number and chat address.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> TechnicalFields { get; } = [];

		/// <summary>
		/// If the user's ID can't be shown now, so the page says so instead of showing a code.
		/// </summary>
		public bool CantShowId => !this.CanShowId;

		/// <summary>
		/// If the page shows, rather than the code made large over it.
		/// </summary>
		public bool ShowsPage => !this.ShowsLargeCode;

		/// <summary>
		/// What the button that opens and closes the details says: "Show more" or "Show less".
		/// </summary>
		public string MoreText => this.IsShowingMore
			? ServiceRef.Localizer[nameof(AppResources.IdShowLess)].Value
			: ServiceRef.Localizer[nameof(AppResources.IdShowMore)].Value;

		/// <summary>
		/// If the details show, as screen readers say it: expanded or collapsed.
		/// </summary>
		public string MoreStateText => this.IsShowingMore
			? ServiceRef.Localizer[nameof(AppResources.Expanded)].Value
			: ServiceRef.Localizer[nameof(AppResources.Collapsed)].Value;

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
		/// Shows the ID card, with the ID's picture once it is loaded. The line that tells the user what the state means is for
		/// the user, not for the one who checks the ID, so it is left out here.
		/// </summary>
		/// <param name="Face">What the card shows.</param>
		private void ShowFace(IdentityCardFace Face)
		{
			this.CardFace = Face with { Body = null, Photo = this.profilePhoto };
		}

		/// <summary>
		/// Lists what the ID holds, for Show more, grouped and named as on Your ID. A group the ID has nothing in is hidden.
		/// </summary>
		/// <param name="Details">What the ID holds, or null to list nothing.</param>
		private void ShowDetails(IdentityDetailGroups? Details)
		{
			Fill(this.PersonalFields, Details?.Personal);
			Fill(this.OrganizationFields, Details?.Organization);
			Fill(this.OtherFields, Details?.Other);
			Fill(this.AboutFields, Details?.About);
			Fill(this.TechnicalFields, Details?.Technical);

			this.HasPersonalFields = this.PersonalFields.Count > 0;
			this.HasOrganizationFields = this.OrganizationFields.Count > 0;
			this.HasOtherFields = this.OtherFields.Count > 0;
			this.HasAboutFields = this.AboutFields.Count > 0;
			this.HasTechnicalFields = this.TechnicalFields.Count > 0;
		}

		/// <summary>
		/// Puts details in a list the page shows.
		/// </summary>
		/// <param name="Target">The list.</param>
		/// <param name="Items">The details, or null for none.</param>
		private static void Fill(ObservableCollection<IdentityFieldItem> Target, IEnumerable<IdentityFieldItem>? Items)
		{
			Target.Clear();

			foreach (IdentityFieldItem Item in Items ?? [])
				Target.Add(Item);
		}

		/// <summary>
		/// Reads the ID card, and what the ID holds, and shows them, as Your ID shows them.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <param name="Version">The reading this belongs to.</param>
		private async Task LoadAsync(LegalIdentity Identity, int Version)
		{
			try
			{
				IdCard? OwnCard = await this.ReadIdCardAsync();
				IdentityCardFace Face = IdentityCardBuilder.Build(Identity, IdentityViewer.Own, OwnCard, IdCheck.Checked, DateTime.UtcNow).Face;
				IdentityDetailGroups Details = IdentityDetailGroups.Of(Identity);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version != Volatile.Read(ref this.loadVersion))
						return;

					this.ShowFace(Face);
					this.ShowDetails(Details);
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Reads the user's ID card. A card that can't be read leaves the page to show the state from the ID alone.
		/// </summary>
		/// <returns>The card, or null if it could not be read.</returns>
		private async Task<IdCard?> ReadIdCardAsync()
		{
			try
			{
				return await this.idCardService.GetAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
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
					if (Version != Volatile.Read(ref this.loadVersion))
						return;

					this.profilePhoto = Loaded.Source;
					this.photoIdentityId = Identity.Id;

					if (this.CardFace is not null)
						this.CardFace = this.CardFace with { Photo = Loaded.Source };
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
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
		/// Counts down, and closes the page when the minute is up, also while the code is shown large. The screen may sleep from
		/// then on, also while a sheet over the page keeps it open. The page is closed only while it is shown and is the one on
		/// top; while a sheet is open over it, it waits for the sheet to close.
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
						await this.CloseAsync();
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

		/// <summary>
		/// Closes the page, also while the code is shown large.
		/// </summary>
		/// <returns>A task that completes when the page is closed.</returns>
		private async Task CloseAsync()
		{
			this.ShowsLargeCode = false;
			await base.GoBack();
		}

		#endregion

		#region Commands

		/// <summary>
		/// Back closes the code shown large first, and then the page.
		/// </summary>
		/// <returns>A task that completes when the code or the page is closed.</returns>
		public override async Task GoBack()
		{
			if (this.ShowsLargeCode)
			{
				this.ShowsLargeCode = false;
				return;
			}

			await base.GoBack();
		}

		/// <summary>
		/// Shares the user's ID with the same sheet as Profile: it lists what the other person gets, with the phone's share menu
		/// and a link to copy, each of which asks the user to confirm who they are. The page stays open while the sheet does.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShareIdAsync()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null || !this.CanShowId)
				return;

			try
			{
				await ShareIdSheet.ShowAsync(Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdShareFailedTitle)]);
			}
		}

		/// <summary>
		/// Opens or closes Show more, and tells screen reader users which it did.
		/// </summary>
		[RelayCommand]
		private void ToggleMore()
		{
			this.IsShowingMore = !this.IsShowingMore;
			ScreenReader.Announce(this.MoreStateText);
		}

		/// <summary>
		/// Shows the code large, over the whole page, when it is tapped.
		/// </summary>
		[RelayCommand]
		private void ShowLargeCode()
		{
			if (this.CanShowId && this.HasQrCode)
				this.ShowsLargeCode = true;
		}

		/// <summary>
		/// Closes the code shown large, when it is tapped or Close is.
		/// </summary>
		[RelayCommand]
		private void HideLargeCode()
		{
			this.ShowsLargeCode = false;
		}

		/// <summary>
		/// Opens Your ID, with every detail and the actions on the ID. Opened from Your ID, the page goes back to it. Otherwise
		/// Your ID takes the place of this page once the user has confirmed who they are, as Profile asks, so Back from it goes
		/// where the user came from.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task SeeAllDetailsAsync()
		{
			try
			{
				if (this.openedFromYourId)
				{
					if (this.IsOnTop())
						await this.CloseAsync();

					return;
				}

				if (!await ServiceRef.AuthenticationService.AuthenticateUserAsync(AuthenticationPurpose.ViewId))
					return;

				if (this.IsOnTop())
					await this.CloseAsync();

				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdNotOpenedTitle)]);
			}
		}

		#endregion

		#region ILinkableView

		/// <inheritdoc/>
		public override Task<string> Title => Task.FromResult(ServiceRef.Localizer[nameof(AppResources.IdCardShowMyId)].Value);

		#endregion
	}
}
