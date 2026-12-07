using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Identity.ContactChange;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Pages.Kyc;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Popups;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Identity.ChangeContact
{
	/// <summary>
	/// View model for the page that changes the user's phone number or email address. The provider keeps both on the ID, so
	/// the page applies for a new ID that replaces the one in use, and follows it until it is approved or turned down.
	/// </summary>
	/// <remarks>
	/// <para>The new ID's country has to match the calling code of its phone number, so it follows the number: the country
	/// picked with a new number, or the country of the number the user keeps. Where that differs from the country on the ID
	/// in use, the page says so before anything is sent, and where the number's code is shared by several countries, the user
	/// chooses.</para>
	/// <para>The PIN is asked for first, then both the phone number and the email address are confirmed with a code each on
	/// <see cref="KycConfirmContactPage"/>, and then <see cref="ContactChangeService"/> sends the application. The change is
	/// kept on the phone, so the page shows a change that waits, or how one ended, when it opens again.</para>
	/// </remarks>
	public partial class ChangeContactViewModel : BaseViewModel
	{
		/// <summary>
		/// How often the page reads how the change goes, in seconds.
		/// </summary>
		private const int pollSeconds = 2;

		/// <summary>
		/// How many reads go by between two questions to the server, in case its news about the new ID was missed.
		/// </summary>
		private const int readsPerServerQuestion = 5;

		/// <summary>
		/// How long the check of the new ID takes before the page says it takes longer than usual.
		/// </summary>
		private static readonly TimeSpan slowAfter = TimeSpan.FromSeconds(30);

		private readonly ContactChangeKind requestedKind;
		private string currentPhone = string.Empty;
		private string currentEMail = string.Empty;
		private string idCountry = string.Empty;
		private string currentDialCode = string.Empty;
		private string keptPhoneCountry = string.Empty;
		private (string Phone, string EMail, string Country)? lastSent;
		private IDispatcherTimer? pollTimer;
		private int reads;
		private bool isReading;

		/// <summary>
		/// Creates the view model for the page.
		/// </summary>
		/// <param name="Args">What the user changes. Without them, the phone number is changed.</param>
		public ChangeContactViewModel(ChangeContactNavigationArgs? Args)
		{
			this.requestedKind = Args?.Kind ?? ContactChangeKind.Phone;
			this.kind = this.requestedKind;
		}

		#region Properties

		/// <summary>
		/// What the page changes, or what the change it shows changed.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsPhone))]
		[NotifyPropertyChangedFor(nameof(IsEMail))]
		[NotifyPropertyChangedFor(nameof(ShowsCountryChoice))]
		private ContactChangeKind kind;

		/// <summary>
		/// What the page shows.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsForm))]
		[NotifyPropertyChangedFor(nameof(IsBlocked))]
		[NotifyPropertyChangedFor(nameof(IsWorking))]
		[NotifyPropertyChangedFor(nameof(IsSlow))]
		[NotifyPropertyChangedFor(nameof(IsApproved))]
		[NotifyPropertyChangedFor(nameof(IsRejected))]
		[NotifyPropertyChangedFor(nameof(IsFailed))]
		[NotifyPropertyChangedFor(nameof(ShowsIntro))]
		private ContactChangeScreen screen = ContactChangeScreen.Form;

		/// <summary>
		/// The page's title.
		/// </summary>
		[ObservableProperty]
		private string titleText = string.Empty;

		/// <summary>
		/// Why a change gives a new ID, and what that means for the ID in use.
		/// </summary>
		[ObservableProperty]
		private string introText = string.Empty;

		/// <summary>
		/// The phone number or email address the ID has now, or an empty string.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasCurrentText))]
		private string currentText = string.Empty;

		/// <summary>
		/// What comes after Send code: which details get a code.
		/// </summary>
		[ObservableProperty]
		private string codesText = string.Empty;

		/// <summary>
		/// The country of the new phone number.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CountryDescription))]
		private ISO_3166_Country selectedCountry = ISO_3166_1.DefaultCountry;

		/// <summary>
		/// The new phone number, after the calling code.
		/// </summary>
		[ObservableProperty]
		private string phoneDigits = string.Empty;

		/// <summary>
		/// The new email address.
		/// </summary>
		[ObservableProperty]
		private string eMailText = string.Empty;

		/// <summary>
		/// If the user has to choose the country of the phone number they keep, as when its calling code is shared by several
		/// countries.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsCountryChoice))]
		private bool needsCountry;

		/// <summary>
		/// The country the user chose for the phone number they keep, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ChosenCountryText))]
		private ISO_3166_Country? chosenCountry;

		/// <summary>
		/// What is wrong with what was typed, or an empty string.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasError))]
		private string errorText = string.Empty;

		/// <summary>
		/// That the new ID gets another country than the ID in use, or an empty string.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasCountryNotice))]
		private string countryNoticeText = string.Empty;

		/// <summary>
		/// Why nothing can be changed now.
		/// </summary>
		[ObservableProperty]
		private string blockedText = string.Empty;

		/// <summary>
		/// The title of how the change ended.
		/// </summary>
		[ObservableProperty]
		private string resultTitle = string.Empty;

		/// <summary>
		/// What the user is told about how the change ended.
		/// </summary>
		[ObservableProperty]
		private string resultText = string.Empty;

		/// <summary>
		/// If a phone number is changed.
		/// </summary>
		public bool IsPhone => this.Kind == ContactChangeKind.Phone;

		/// <summary>
		/// If an email address is changed.
		/// </summary>
		public bool IsEMail => this.Kind == ContactChangeKind.EMail;

		/// <summary>
		/// If the user chooses the country of the phone number they keep, with a new email address.
		/// </summary>
		public bool ShowsCountryChoice => this.IsEMail && this.NeedsCountry;

		/// <summary>
		/// If the form with Send code shows.
		/// </summary>
		public bool IsForm => this.Screen == ContactChangeScreen.Form;

		/// <summary>
		/// If the page says why nothing can be changed now.
		/// </summary>
		public bool IsBlocked => this.Screen == ContactChangeScreen.Blocked;

		/// <summary>
		/// If the application for the new ID is being sent or checked.
		/// </summary>
		public bool IsWorking => this.Screen is ContactChangeScreen.Working or ContactChangeScreen.Slow;

		/// <summary>
		/// If the check takes longer than usual.
		/// </summary>
		public bool IsSlow => this.Screen == ContactChangeScreen.Slow;

		/// <summary>
		/// If the new ID is in use.
		/// </summary>
		public bool IsApproved => this.Screen == ContactChangeScreen.Approved;

		/// <summary>
		/// If the new ID was turned down.
		/// </summary>
		public bool IsRejected => this.Screen == ContactChangeScreen.Rejected;

		/// <summary>
		/// If the application could not be sent.
		/// </summary>
		public bool IsFailed => this.Screen == ContactChangeScreen.Failed;

		/// <summary>
		/// If the explanation of what a change means shows: with the form, and while nothing can be changed.
		/// </summary>
		public bool ShowsIntro => this.Screen is ContactChangeScreen.Form or ContactChangeScreen.Blocked;

		/// <summary>
		/// If the page says what the ID has now.
		/// </summary>
		public bool HasCurrentText => !string.IsNullOrEmpty(this.CurrentText);

		/// <summary>
		/// If something typed is wrong.
		/// </summary>
		public bool HasError => !string.IsNullOrEmpty(this.ErrorText);

		/// <summary>
		/// If the page says that the new ID gets another country.
		/// </summary>
		public bool HasCountryNotice => !string.IsNullOrEmpty(this.CountryNoticeText);

		/// <summary>
		/// What screen readers say for the country button.
		/// </summary>
		public string CountryDescription => ServiceRef.Localizer[nameof(AppResources.SignUpCountryCode), this.SelectedCountry.DialCode];

		/// <summary>
		/// The country chosen for the phone number the user keeps, or a request to choose one.
		/// </summary>
		public string ChosenCountryText => this.ChosenCountry?.FlagAndName ?? ServiceRef.Localizer[nameof(AppResources.ChangeContactChooseCountry)];

		#endregion

		#region Lifecycle

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (App.Current is not null)
			{
				this.pollTimer = App.Current.Dispatcher.CreateTimer();
				this.pollTimer.Interval = TimeSpan.FromSeconds(pollSeconds);
				this.pollTimer.Tick += this.PollTimer_Tick;
			}

			await this.ShowFormAsync();
			await this.ShowKeptAsync();

			// A change left before it was decided, or before the old ID was marked, goes on from where it was.
			if (this.pollTimer is not null && this.Screen is ContactChangeScreen.Working or ContactChangeScreen.Slow or ContactChangeScreen.Approved)
				await this.ReadAsync(true);
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			if (this.pollTimer is not null)
			{
				this.pollTimer.Stop();
				this.pollTimer.Tick -= this.PollTimer_Tick;
				this.pollTimer = null;
			}

			// The user has seen how the change ended.
			if (this.Screen is ContactChangeScreen.Approved or ContactChangeScreen.Rejected)
				await ContactChangeService.ForgetEndedAsync();

			await base.OnDisposeAsync();
		}

		#endregion

		#region Form

		partial void OnKindChanged(ContactChangeKind value)
		{
			this.ApplyKindTexts();
			this.UpdateCountryNotice();
		}

		partial void OnSelectedCountryChanged(ISO_3166_Country value)
		{
			this.ErrorText = string.Empty;
			this.UpdateCountryNotice();
		}

		partial void OnPhoneDigitsChanged(string value)
		{
			this.ErrorText = string.Empty;
		}

		partial void OnEMailTextChanged(string value)
		{
			this.ErrorText = string.Empty;
		}

		partial void OnChosenCountryChanged(ISO_3166_Country? value)
		{
			this.UpdateCountryNotice();
		}

		/// <summary>
		/// Lets the user choose the country of the new phone number.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task SelectPhoneCodeAsync()
		{
			ISO_3166_Country? Country = await PickCountryAsync();
			if (Country is not null)
				this.SelectedCountry = Country;
		}

		/// <summary>
		/// Lets the user choose the country of the phone number they keep. A country whose calling code the number does not
		/// start with is not taken.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ChooseCountryAsync()
		{
			ISO_3166_Country? Country = await PickCountryAsync();
			if (Country is null)
				return;

			if (!string.IsNullOrEmpty(this.currentPhone) && !ContactChangeRules.MatchesDialCode(this.currentPhone, Country.DialCode))
			{
				this.ErrorText = ServiceRef.Localizer[nameof(AppResources.ChangeContactCountryMismatch), Country.DialCode];
				return;
			}

			this.ErrorText = string.Empty;
			this.ChosenCountry = Country;
		}

		/// <summary>
		/// Checks what was typed, asks for the PIN, confirms the phone number and the email address with a code each, and then
		/// sends the application for the new ID.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task SendCodeAsync()
		{
			try
			{
				(string Phone, string EMail, string Country)? Details = this.CheckForm();
				if (Details is null)
					return;

				if (!await IsOnlineAsync())
					return;

				(string Phone, string EMail, string Country) New = Details.Value;
				string ChangedTo = this.IsPhone ? New.Phone : New.EMail;
				if (!await ConfirmUserAsync(ChangedTo))
					return;

				if (!await ConfirmContactAsync(New.Phone, New.EMail, this.IsEMail))
					return;

				await this.SendChangeAsync(New);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, this.NotChangedTitle());
			}
		}

		/// <summary>
		/// Gets the title of an alert that says the phone number or email address was not changed.
		/// </summary>
		/// <returns>The title.</returns>
		private string NotChangedTitle()
		{
			return this.IsPhone
				? ServiceRef.Localizer[nameof(AppResources.ChangeContactRejectedPhoneTitle)]
				: ServiceRef.Localizer[nameof(AppResources.ChangeContactRejectedEMailTitle)];
		}

		/// <summary>
		/// Checks what was typed, and gets the details of the new ID.
		/// </summary>
		/// <returns>The phone number, email address and country of the new ID, or null when something is wrong. What is wrong
		/// is shown.</returns>
		private (string Phone, string EMail, string Country)? CheckForm()
		{
			string? Error;
			(string Phone, string EMail, string Country) New;

			if (this.IsPhone)
			{
				string Digits = new(this.PhoneDigits.Where(Character => !char.IsWhiteSpace(Character)).ToArray());
				New = (ContactChangeRules.FullPhoneNumber(this.SelectedCountry.DialCode, Digits), this.currentEMail, this.SelectedCountry.Alpha2);

				if (!ContactChangeRules.IsDigitsOnly(Digits))
					Error = ServiceRef.Localizer[nameof(AppResources.PhoneValidationDigits)];
				else if (!ContactChangeRules.IsLongEnough(Digits))
					Error = ServiceRef.Localizer[nameof(AppResources.PhoneValidationLength)];
				else if (ContactChangeRules.IsSameValue(ContactChangeKind.Phone, New.Phone, this.currentPhone))
					Error = ServiceRef.Localizer[nameof(AppResources.ChangeContactSamePhone)];
				else
					Error = null;
			}
			else
			{
				string EMail = this.EMailText.Trim();
				New = (this.currentPhone, EMail, this.KeptPhoneCountry());

				if (!ContactChangeRules.IsEMail(EMail))
					Error = ServiceRef.Localizer[nameof(AppResources.EmailValidationFormat)];
				else if (ContactChangeRules.IsSameValue(ContactChangeKind.EMail, EMail, this.currentEMail))
					Error = ServiceRef.Localizer[nameof(AppResources.ChangeContactSameEMail)];
				else if (string.IsNullOrEmpty(New.Country))
					Error = ServiceRef.Localizer[nameof(AppResources.ChangeContactCountryHint)];
				else
					Error = null;
			}

			this.ErrorText = Error ?? string.Empty;
			return Error is null ? New : null;
		}

		/// <summary>
		/// Gets the country of the new ID when the phone number stays: the one worked out from the number, or the one the user
		/// chose.
		/// </summary>
		/// <returns>The country's two-letter code, or an empty string when the user has yet to choose.</returns>
		private string KeptPhoneCountry()
		{
			return this.NeedsCountry ? this.ChosenCountry?.Alpha2 ?? string.Empty : this.keptPhoneCountry;
		}

		/// <summary>
		/// Gets the country the new ID would get, as the form stands.
		/// </summary>
		/// <returns>The country's two-letter code, or an empty string when it is not known yet.</returns>
		private string NewCountry()
		{
			return this.IsPhone ? this.SelectedCountry.Alpha2 : this.KeptPhoneCountry();
		}

		/// <summary>
		/// Says, before anything is sent, when the new ID gets another country than the ID in use.
		/// </summary>
		private void UpdateCountryNotice()
		{
			string New = this.NewCountry();

			this.CountryNoticeText = ContactChangeRules.ChangesCountry(New, this.idCountry)
				? ServiceRef.Localizer[nameof(AppResources.ChangeContactCountryNotice), CountryName(New)]
				: string.Empty;
		}

		#endregion

		#region Sending and following

		/// <summary>
		/// Sends the application for the new ID, and follows it.
		/// </summary>
		/// <param name="New">The phone number, email address and country of the new ID.</param>
		/// <returns>A task that completes when it was sent, or could not be.</returns>
		private async Task SendChangeAsync((string Phone, string EMail, string Country) New)
		{
			this.lastSent = New;
			await MainThread.InvokeOnMainThreadAsync(() => this.Screen = ContactChangeScreen.Working);

			bool Sent = await ContactChangeService.SendAsync(this.Kind, New.Phone, New.EMail, New.Country);
			KeptContactChange? Kept = await this.ShowKeptAsync();

			if (!Sent && (Kept is null || !ContactChangeRules.IsWaiting(Kept.Stage)))
				await MainThread.InvokeOnMainThreadAsync(() => this.Screen = ContactChangeScreen.Failed);
			else
				this.StartPolling();
		}

		/// <summary>
		/// Sends the application again after it could not be sent, with the codes already confirmed. When the provider no
		/// longer accepts them, the new ID is turned down and the user gets new codes from the form.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task SendAgainAsync()
		{
			try
			{
				if (this.lastSent is null)
				{
					await this.ShowFormAsync();
					return;
				}

				if (!await IsOnlineAsync())
					return;

				(string Phone, string EMail, string Country) New = this.lastSent.Value;
				if (!await ConfirmUserAsync(this.IsPhone ? New.Phone : New.EMail))
					return;

				await this.SendChangeAsync(New);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, this.NotChangedTitle());
			}
		}

		/// <summary>
		/// Starts over after the new ID was turned down: the form shows again, with what was sent.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task TryAgainAsync()
		{
			KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
			await ContactChangeService.ForgetEndedAsync();
			await this.ShowFormAsync();

			if (Kept is not null)
				await MainThread.InvokeOnMainThreadAsync(() => this.FillForm(Kept));
		}

		/// <summary>
		/// Stops a change that waits: the application for the new ID is withdrawn, and the ID in use stays as it is.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task StopAsync()
		{
			try
			{
				bool Stopped = await ContactChangeService.StopAsync();
				KeptContactChange? Kept = await this.ShowKeptAsync();

				if (!Stopped && Kept is not null && ContactChangeRules.IsWaiting(Kept.Stage))
				{
					if (await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertChangeContactNotStoppedTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertChangeContactNotStoppedBody)],
						ServiceRef.Localizer[nameof(AppResources.TryAgain)]))
					{
						await this.StopAsync();
					}
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertChangeContactNotStoppedTitle)]);
			}
		}

		/// <summary>
		/// Leaves the page once the user has seen how the change ended.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task DoneAsync()
		{
			await ContactChangeService.ForgetEndedAsync();
			await this.GoBack();
		}

		/// <summary>
		/// Shows the empty form again, or why nothing can be changed.
		/// </summary>
		/// <returns>A task that completes when it shows.</returns>
		private async Task ShowFormAsync()
		{
			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.lastSent = null;
				this.Kind = this.requestedKind;
				this.ReadCurrentDetails();
				this.PhoneDigits = string.Empty;
				this.EMailText = string.Empty;
				this.ErrorText = string.Empty;
				this.Screen = ContactChangeRules.ScreenOf(HasApprovedId(), HasWaitingApplication(), null, false);
			});
		}

		/// <summary>
		/// Fills the form with what a turned down change sent, so it can be sent again with new codes.
		/// </summary>
		/// <param name="Kept">The change that was turned down.</param>
		private void FillForm(KeptContactChange Kept)
		{
			if (Kept.Kind != this.Kind)
				return;

			if (this.IsEMail)
			{
				this.EMailText = Kept.EMail;
				return;
			}

			if (ISO_3166_1.TryGetCountryByCode(Kept.Country, out ISO_3166_Country? Country) &&
				ContactChangeRules.MatchesDialCode(Kept.Phone, Country.DialCode))
			{
				this.SelectedCountry = Country;
				this.PhoneDigits = Kept.Phone[(Country.DialCode.Length + 1)..];
			}
		}

		/// <summary>
		/// Reads the kept change and shows it: how far it has come, or how it ended. Without one, the form shows, or why
		/// nothing can be changed.
		/// </summary>
		/// <returns>The kept change, or null.</returns>
		private async Task<KeptContactChange?> ShowKeptAsync()
		{
			KeptContactChange? Kept = await ContactChangeStore.LoadAsync();

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				// The form keeps what is being typed, and the Failed screen stays until the user tries again.
				if (Kept is null && this.Screen is ContactChangeScreen.Form or ContactChangeScreen.Failed)
					return;

				if (Kept is not null)
					this.Kind = Kept.Kind;

				bool IsSlow = Kept is not null && DateTime.UtcNow - Kept.SentUtc > slowAfter;
				this.Screen = ContactChangeRules.ScreenOf(HasApprovedId(), HasWaitingApplication(), Kept?.Stage, IsSlow);

				if (Kept is not null)
					this.ApplyResultTexts(Kept);

				if (this.Screen is ContactChangeScreen.Form or ContactChangeScreen.Blocked)
					this.ReadCurrentDetails();
			});

			return Kept;
		}

		/// <summary>
		/// Starts reading how the change goes, while the page shows it.
		/// </summary>
		private void StartPolling()
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.reads = 0;
				if (this.pollTimer is not null && !this.pollTimer.IsRunning)
					this.pollTimer.Start();
			});
		}

		private void PollTimer_Tick(object? Sender, EventArgs E)
		{
			_ = this.ReadAsync(false);
		}

		/// <summary>
		/// Reads how the change goes, and now and then asks the server, in case its news about the new ID was missed. Reading
		/// stops once the change has ended.
		/// </summary>
		/// <param name="AskServer">If the server is asked now.</param>
		/// <returns>A task that completes when the page shows what was read.</returns>
		private async Task ReadAsync(bool AskServer)
		{
			if (this.isReading)
				return;

			this.isReading = true;
			try
			{
				this.reads++;
				if (AskServer || this.reads % readsPerServerQuestion == 0)
					await ContactChangeService.RefreshAsync();

				KeptContactChange? Kept = await this.ShowKeptAsync();
				bool GoesOn = Kept is not null && (ContactChangeRules.IsWaiting(Kept.Stage) || Kept.Stage == ContactChangeStage.Approved);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (GoesOn)
					{
						if (this.pollTimer is not null && !this.pollTimer.IsRunning)
							this.pollTimer.Start();
					}
					else
					{
						this.pollTimer?.Stop();
					}
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				this.isReading = false;
			}
		}

		#endregion

		#region Texts

		/// <summary>
		/// Reads what the ID in use has, and works out the country of the phone number the user keeps.
		/// </summary>
		private void ReadCurrentDetails()
		{
			(this.currentPhone, this.currentEMail, this.idCountry) = ContactChangeService.CurrentDetails();

			string IdDialCode = ISO_3166_1.TryGetCountryByCode(this.idCountry, out ISO_3166_Country? IdCountry) ? IdCountry.DialCode : string.Empty;
			IEnumerable<KeyValuePair<string, string>> DialCodes = ISO_3166_1.Countries.Select(Country => new KeyValuePair<string, string>(Country.Alpha2, Country.DialCode));
			IReadOnlyList<string> PhoneCountries = ContactChangeRules.CountriesOf(this.currentPhone, DialCodes);

			this.currentDialCode = PhoneCountries.Count > 0 && ISO_3166_1.TryGetCountryByCode(PhoneCountries[0], out ISO_3166_Country? Current)
				? Current.DialCode
				: string.Empty;
			this.keptPhoneCountry = ContactChangeRules.CountryForKeptPhone(this.currentPhone, this.idCountry, IdDialCode, PhoneCountries);
			this.NeedsCountry = string.IsNullOrEmpty(this.keptPhoneCountry);
			this.SelectedCountry = DefaultCountry(IdCountry, PhoneCountries);
			this.ApplyKindTexts();
			this.UpdateCountryNotice();
		}

		/// <summary>
		/// Sets the texts that depend on what is changed.
		/// </summary>
		private void ApplyKindTexts()
		{
			bool Phone = this.IsPhone;
			string Current = Phone ? this.currentPhone : this.currentEMail;
			string Other = Phone ? this.currentEMail : this.currentPhone;

			this.TitleText = ServiceRef.Localizer[Phone ? nameof(AppResources.ChangeContactPhoneTitle) : nameof(AppResources.ChangeContactEMailTitle)];
			this.IntroText = ServiceRef.Localizer[Phone ? nameof(AppResources.ChangeContactPhoneIntro) : nameof(AppResources.ChangeContactEMailIntro)];
			this.CurrentText = string.IsNullOrEmpty(Current)
				? string.Empty
				: ServiceRef.Localizer[Phone ? nameof(AppResources.ChangeContactCurrentPhone) : nameof(AppResources.ChangeContactCurrentEMail),
					Phone ? SignUpText.GroupPhoneNumber(Current, this.currentDialCode) : Current];
			this.CodesText = string.IsNullOrEmpty(Other)
				? ServiceRef.Localizer[nameof(AppResources.ChangeContactCodeNote)]
				: ServiceRef.Localizer[Phone ? nameof(AppResources.ChangeContactCodesNotePhone) : nameof(AppResources.ChangeContactCodesNoteEMail)];
			this.BlockedText = ServiceRef.Localizer[HasApprovedId() ? nameof(AppResources.ChangeContactWaitingApplication) : nameof(AppResources.ChangeContactNotApproved)];
		}

		/// <summary>
		/// Sets the texts of how a change ended.
		/// </summary>
		/// <param name="Kept">The kept change.</param>
		private void ApplyResultTexts(KeptContactChange Kept)
		{
			bool Phone = Kept.Kind == ContactChangeKind.Phone;

			if (Kept.Stage is ContactChangeStage.Approved or ContactChangeStage.Done)
			{
				this.ResultTitle = ServiceRef.Localizer[nameof(AppResources.ChangeContactReadyTitle)];
				this.ResultText = Phone
					? ServiceRef.Localizer[nameof(AppResources.ChangeContactReadyPhone), Kept.Phone]
					: ServiceRef.Localizer[nameof(AppResources.ChangeContactReadyEMail), Kept.EMail];
			}
			else if (Kept.Stage == ContactChangeStage.Rejected)
			{
				this.ResultTitle = ServiceRef.Localizer[Phone ? nameof(AppResources.ChangeContactRejectedPhoneTitle) : nameof(AppResources.ChangeContactRejectedEMailTitle)];
				this.ResultText = Kept.Rejection switch
				{
					ContactChangeRejection.Codes => ServiceRef.Localizer[nameof(AppResources.ChangeContactRejectedCodes)],
					ContactChangeRejection.Country => ServiceRef.Localizer[nameof(AppResources.ChangeContactRejectedCountry), CountryName(Kept.Country)],
					_ => ServiceRef.Localizer[nameof(AppResources.ChangeContactRejectedOther)]
				};
			}
		}

		#endregion

		#region Helpers

		/// <summary>
		/// Gets if the user has an approved ID in use, which a change replaces.
		/// </summary>
		/// <returns>If the ID in use is approved.</returns>
		private static bool HasApprovedId()
		{
			return ServiceRef.TagProfile.LegalIdentity?.State == IdentityState.Approved;
		}

		/// <summary>
		/// Gets if an application for another ID waits for its provider. A change would compete with it, so none starts then.
		/// </summary>
		/// <returns>If an application waits.</returns>
		private static bool HasWaitingApplication()
		{
			return ServiceRef.TagProfile.IdentityApplication?.State == IdentityState.Created;
		}

		/// <summary>
		/// Gets the country the new phone number starts with: the country of the ID in use, else the only country of the
		/// number the user has, else the one chosen at sign-up, else the default.
		/// </summary>
		/// <param name="IdCountry">The country of the ID in use, if known.</param>
		/// <param name="PhoneCountries">The countries the number the user has can belong to.</param>
		/// <returns>The country.</returns>
		private static ISO_3166_Country DefaultCountry(ISO_3166_Country? IdCountry, IReadOnlyList<string> PhoneCountries)
		{
			if (IdCountry is not null)
				return IdCountry;

			if (PhoneCountries.Count == 1 && ISO_3166_1.TryGetCountryByCode(PhoneCountries[0], out ISO_3166_Country? PhoneCountry))
				return PhoneCountry;

			if (ISO_3166_1.TryGetCountryByCode(ServiceRef.TagProfile.SelectedCountry, out ISO_3166_Country? SignUpCountry))
				return SignUpCountry;

			return ISO_3166_1.DefaultCountry;
		}

		/// <summary>
		/// Gets a country's name from its two-letter code.
		/// </summary>
		/// <param name="Code">The code.</param>
		/// <returns>The name, or the code when it is not known.</returns>
		private static string CountryName(string Code)
		{
			return ISO_3166_1.TryGetCountryByCode(Code, out ISO_3166_Country? Country) ? Country.Name : Code;
		}

		/// <summary>
		/// Lets the user pick a country from the list of countries and their calling codes.
		/// </summary>
		/// <returns>The country, or null when none was picked.</returns>
		private static async Task<ISO_3166_Country?> PickCountryAsync()
		{
			SelectPhoneCodePopup Popup = new();
			await ServiceRef.PopupService.PushAsync(Popup);
			return await Popup.Result;
		}

		/// <summary>
		/// Gets if the phone is online, and says so when it is not.
		/// </summary>
		/// <returns>If it is online.</returns>
		private static async Task<bool> IsOnlineAsync()
		{
			if (ServiceRef.NetworkService.IsOnline)
				return true;

			await ServiceRef.AlertService.ShowErrorAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertNoConnectionTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertChangeContactOfflineBody)]);
			return false;
		}

		/// <summary>
		/// Asks for the PIN, since the new ID is signed with the user's keys. The PIN sheet says what the new ID has.
		/// </summary>
		/// <param name="ChangedTo">The new phone number or email address.</param>
		/// <returns>If the user confirmed who they are.</returns>
		private static Task<bool> ConfirmUserAsync(string ChangedTo)
		{
			IAuthenticationService Auth = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
			return Auth.AuthenticateUserAsync(AuthenticationPurpose.SignApplication, true,
				ServiceRef.Localizer[nameof(AppResources.ChangeContactPinDetails), ChangedTo]);
		}

		/// <summary>
		/// Confirms the phone number and the email address of the new ID with a code each, on their own page. The codes go to
		/// exactly what the new ID carries.
		/// </summary>
		/// <param name="Phone">The phone number of the new ID.</param>
		/// <param name="EMail">The email address of the new ID.</param>
		/// <param name="EMailFirst">If the email address gets its code first, as when it is the one changed.</param>
		/// <returns>If every code was accepted. When the user went back, or the page could not open or show, nothing was
		/// confirmed.</returns>
		private static async Task<bool> ConfirmContactAsync(string Phone, string EMail, bool EMailFirst)
		{
			KycConfirmContactNavigationArgs Args = new(Phone, EMail) { EMailFirst = EMailFirst };
			await ServiceRef.NavigationService.GoToAsync(nameof(KycConfirmContactPage), Args, BackMethod.Pop);

			// A page that never showed can never answer, so the change is let go instead of waiting for good.
			Task<bool> Confirmed = Args.Confirmed;
			Task<bool> Shown = Args.NavigationCompletionSource.Task;
			if (await Task.WhenAny(Confirmed, Shown) == Shown && !await Shown && !Confirmed.IsCompleted)
			{
				ServiceRef.LogService.LogWarning("Contact change confirmation page did not show.");
				return false;
			}

			return await Confirmed;
		}

		#endregion
	}
}
