using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// View model of the page that confirms the phone number and the email address an application for an ID sends, with a
	/// code each, right before the application is sent.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The page sends a code by text message to the phone number as it opens, and checks it as soon as all its digits are
	/// typed. Then it does the same for the email address. The codes go to exactly the number and the address the
	/// application sends. Once both are accepted, the phone keeps them as pending, with their times
	/// (<see cref="KycContactStore"/>), the page goes back, and the form sends the application at once. They become the
	/// confirmation only once the application was sent (<see cref="KycContactStore.PromotePendingAsync"/>).
	/// </para>
	/// <para>
	/// Going back at any point, or the page closing any other way, confirms nothing: nothing is kept, and the form sends
	/// nothing and keeps its chip read and reservation. A wrong or expired code says so, and a new code can be asked for after
	/// the same waits as at sign-up (<see cref="CodeEntryRules"/>). A code that could not be checked, as without a
	/// connection, can be checked again.
	/// </para>
	/// </remarks>
	public partial class KycConfirmContactViewModel : BaseViewModel
	{
#if DEBUG
		private const int phoneWaitSeconds = 10;
#else
		private const int phoneWaitSeconds = 300;
#endif
		private const int eMailWaitSeconds = 30;

		private readonly KycConfirmContactNavigationArgs? navigationArgs;
		private readonly List<KycContactKind> steps = [];
		private readonly Dictionary<KycContactKind, DateTime> acceptedUtc = new();
		private int stepIndex;
		private int sendAttempts;
		private bool hasEnded;
		private IDispatcherTimer? countDownTimer;

		/// <summary>
		/// Creates the view model of the page that confirms the phone number and email address of an application.
		/// </summary>
		/// <param name="Args">What to confirm, and where the result goes. Without them, nothing is confirmed.</param>
		public KycConfirmContactViewModel(KycConfirmContactNavigationArgs? Args)
		{
			this.navigationArgs = Args;

			if (!string.IsNullOrWhiteSpace(Args?.Phone))
				this.steps.Add(KycContactKind.Phone);

			if (!string.IsNullOrWhiteSpace(Args?.EMail))
			{
				if (Args?.EMailFirst == true)
					this.steps.Insert(0, KycContactKind.EMail);
				else
					this.steps.Add(KycContactKind.EMail);
			}

			// The first code is sent as the page opens.
			this.IsSendingCode = this.steps.Count > 0;
			this.ApplyStepTexts();
		}

		/// <summary>
		/// The page's title: confirm your phone, or confirm your email.
		/// </summary>
		[ObservableProperty]
		private string titleText = string.Empty;

		/// <summary>
		/// The stable key of the step shown, for the automation id that tells the steps apart: <c>phone</c> or <c>email</c>.
		/// </summary>
		[ObservableProperty]
		private string stepKey = string.Empty;

		/// <summary>
		/// The part of the line under the title before where the code went.
		/// </summary>
		[ObservableProperty]
		private string codeSentBefore = string.Empty;

		/// <summary>
		/// Where the code went, shown in bold: the phone number or the email address.
		/// </summary>
		[ObservableProperty]
		private string codeSentDestination = string.Empty;

		/// <summary>
		/// The part of the line under the title after where the code went.
		/// </summary>
		[ObservableProperty]
		private string codeSentAfter = string.Empty;

		/// <summary>
		/// What comes after this code: the same for the email address, or that the application is sent.
		/// </summary>
		[ObservableProperty]
		private string nextText = string.Empty;

		/// <summary>
		/// The code typed so far. Only digits are kept, at most <see cref="CodeEntryRules.CodeLength"/> of them.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(VerifyCodeCommand))]
		private string codeText = string.Empty;

		/// <summary>
		/// Where the code entry stands.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsChecking), nameof(IsCodeWrong), nameof(IsCodeExpired), nameof(IsCheckFailed), nameof(NeedsNewCode))]
		[NotifyPropertyChangedFor(nameof(IsWaitingForNewCode), nameof(IsNewCodeOffered))]
		[NotifyCanExecuteChangedFor(nameof(VerifyCodeCommand), nameof(SendCodeCommand))]
		private CodeEntryState codeState = CodeEntryState.Entering;

		/// <summary>
		/// The seconds left before another code can be sent.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CountDownText), nameof(IsWaitingForNewCode), nameof(IsNewCodeOffered))]
		[NotifyCanExecuteChangedFor(nameof(SendCodeCommand))]
		private int countDownSeconds;

		/// <summary>
		/// If a code has gone to the phone number or email address of this step.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWaitingForNewCode), nameof(IsNewCodeOffered), nameof(IsSendOffered))]
		[NotifyCanExecuteChangedFor(nameof(VerifyCodeCommand), nameof(SendCodeCommand))]
		private bool isCodeSent;

		/// <summary>
		/// If a code is being sent.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsNewCodeOffered), nameof(IsSendOffered))]
		[NotifyCanExecuteChangedFor(nameof(VerifyCodeCommand), nameof(SendCodeCommand))]
		private bool isSendingCode;

		/// <summary>
		/// If the code is being checked.
		/// </summary>
		public bool IsChecking => this.CodeState == CodeEntryState.Checking;

		/// <summary>
		/// If the code was wrong.
		/// </summary>
		public bool IsCodeWrong => this.CodeState == CodeEntryState.Wrong;

		/// <summary>
		/// If no code was waiting: it was too old or already used.
		/// </summary>
		public bool IsCodeExpired => this.CodeState == CodeEntryState.Expired;

		/// <summary>
		/// If the code couldn't be checked, so it can be checked again.
		/// </summary>
		public bool IsCheckFailed => this.CodeState == CodeEntryState.Failed;

		/// <summary>
		/// If the code typed is of no more use, so the user needs a new one.
		/// </summary>
		public bool NeedsNewCode => CodeEntryRules.NeedsNewCode(this.CodeState);

		/// <summary>
		/// If the user still waits before a new code can be asked for, so the time left is shown instead of the button.
		/// </summary>
		public bool IsWaitingForNewCode => this.IsCodeSent && CodeEntryRules.IsWaitingForNewCode(this.CodeState, this.CountDownSeconds);

		/// <summary>
		/// If the button that asks for a new code is shown.
		/// </summary>
		public bool IsNewCodeOffered => this.IsCodeSent && !this.IsSendingCode && !this.IsWaitingForNewCode &&
			this.CodeState != CodeEntryState.Accepted;

		/// <summary>
		/// If the button that sends the code is shown, after the code could not be sent.
		/// </summary>
		public bool IsSendOffered => !this.IsCodeSent && !this.IsSendingCode;

		/// <summary>
		/// The line that says how long the user waits before a new code can be asked for.
		/// </summary>
		public string CountDownText => ServiceRef.Localizer[nameof(AppResources.SignUpNewCodeIn), CodeEntryRules.FormatWait(this.CountDownSeconds)];

		/// <summary>
		/// The spoken name of the code's boxes, in the app's language. The page adds the digits typed.
		/// </summary>
		public string CodeName => ServiceRef.Localizer[nameof(AppResources.SignUpCodeLabel)];

		/// <summary>
		/// What activating the code's boxes does, for screen readers, in the app's language.
		/// </summary>
		public string CodeHint => ServiceRef.Localizer[nameof(AppResources.SignUpCodeHint)];

		/// <summary>
		/// If the code can be checked now: never while a code is being sent.
		/// </summary>
		public bool CanVerifyCode => !this.hasEnded && this.IsCodeSent && !this.IsSendingCode &&
			CodeEntryRules.CanVerify(this.CodeText, this.CodeState, this.IsBusy);

		/// <summary>
		/// If a code can be sent now: after the code could not be sent, or once the wait for a new code is over.
		/// </summary>
		public bool CanSendCode => !this.hasEnded && !this.IsBusy && !this.IsSendingCode && this.steps.Count > 0 &&
			(!this.IsCodeSent || CodeEntryRules.CanAskForNewCode(this.CodeState, this.CountDownSeconds, false));

		/// <summary>
		/// What the code of this step confirms.
		/// </summary>
		private KycContactKind CurrentKind => this.steps[this.stepIndex];

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			LocalizationManager.Current.PropertyChanged += this.LocalizationManager_PropertyChanged;

			if (App.Current is not null)
			{
				this.countDownTimer = App.Current.Dispatcher.CreateTimer();
				this.countDownTimer.Interval = TimeSpan.FromSeconds(1);
				this.countDownTimer.Tick += this.CountDownTimer_Tick;
			}

			if (this.steps.Count == 0)
			{
				// Nothing can be confirmed, so nothing is, and the form sends nothing. The page leaves once it shows.
				this.End(false);
				return;
			}

			// A code from an earlier try that was left may still wait. Asking with Resend sends that one again rather than
			// counting a failed login; with no code waiting, the service makes a new one.
			await this.SendCodeCoreAsync(true);
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			if (this.steps.Count == 0)
				await ServiceRef.NavigationService.GoBackAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			LocalizationManager.Current.PropertyChanged -= this.LocalizationManager_PropertyChanged;

			if (this.countDownTimer is not null)
			{
				this.countDownTimer.Stop();
				this.countDownTimer.Tick -= this.CountDownTimer_Tick;
				this.countDownTimer = null;
			}

			// A page that closes before every code was accepted confirms nothing.
			this.End(false);

			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		/// <remarks>
		/// Going back confirms nothing, so the form sends nothing and stays as it is.
		/// </remarks>
		public override async Task GoBack()
		{
			this.End(false);
			await base.GoBack();
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs E)
		{
			base.OnPropertyChanged(E);

			if (E.PropertyName == nameof(this.IsBusy))
			{
				this.VerifyCodeCommand.NotifyCanExecuteChanged();
				this.SendCodeCommand.NotifyCanExecuteChanged();
			}
		}

		partial void OnCodeTextChanged(string Value)
		{
			string Cleaned = CodeEntryRules.Clean(Value);
			if (!string.Equals(Cleaned, Value, StringComparison.Ordinal))
			{
				this.CodeText = Cleaned;
				return;
			}

			this.CodeState = CodeEntryRules.AfterTyping(this.CodeState);

			// The code is checked as soon as all its digits are typed or pasted.
			if (this.CanVerifyCode)
				_ = this.VerifyCodeCommand.ExecuteAsync(null);
		}

		/// <summary>
		/// Checks the code typed. Once it is accepted, the next code is sent, or, after the last one, the codes are kept and
		/// the page goes back so the form sends the application.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanVerifyCode))]
		private async Task VerifyCodeAsync()
		{
			if (!this.CanVerifyCode)
				return;

			KycContactKind Kind = this.CurrentKind;
			string Value = this.ValueOf(Kind);
			string Code = this.CodeText;
			CodeCheckResult Result;

			this.CodeState = CodeEntryState.Checking;
			this.IsBusy = true;
			try
			{
				Result = Kind == KycContactKind.Phone
					? await CodeRequests.CheckPhoneAsync(Value, Code, false)
					: await CodeRequests.CheckEMailAsync(Value, Code);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				Result = CodeEntryRules.FromError(null);
			}
			finally
			{
				this.IsBusy = false;
			}

			// An answer that comes after the user went back confirms nothing.
			if (this.hasEnded)
				return;

			this.CodeState = Result.State;

			if (!Result.IsAccepted)
			{
				// A wrong code never shortens the wait, and makes it at least a short while. A code that ran out needs no wait.
				int Wait = CodeEntryRules.SecondsLeftAfterCheck(Result.State, this.CountDownSeconds);
				if (Wait != this.CountDownSeconds)
					this.StartTimer(Wait);

				return;
			}

			this.StopTimer();
			this.acceptedUtc[Kind] = DateTime.UtcNow;

			if (this.stepIndex + 1 < this.steps.Count)
			{
				this.stepIndex++;
				this.IsCodeSent = false;
				this.ResetCodeEntry();
				this.ApplyStepTexts();
				await this.SendCodeCoreAsync(true);
				return;
			}

			await this.FinishAsync();
		}

		/// <summary>
		/// Sends a code again: the code waiting, while the user hasn't tried it, or a new one after a wrong or expired code.
		/// After a code could not be sent, it tries again.
		/// </summary>
		/// <returns>A task that completes when the code was sent, or the user was told why not.</returns>
		[RelayCommand(CanExecute = nameof(CanSendCode))]
		private Task SendCodeAsync()
		{
			bool Resend = !this.IsCodeSent || CodeEntryRules.ShouldResend(this.CodeState);
			return this.SendCodeCoreAsync(Resend);
		}

		/// <summary>
		/// Asks the verification service to send a code to the phone number or email address of this step, and shows the code
		/// entry once it is sent.
		/// </summary>
		/// <param name="Resend">If the service sends the code waiting again, rather than making a new one.</param>
		/// <returns>A task that completes when the code was sent, or the user was told why not.</returns>
		private async Task SendCodeCoreAsync(bool Resend)
		{
			if (this.hasEnded || this.steps.Count == 0)
				return;

			KycContactKind Kind = this.CurrentKind;

			if (!ServiceRef.NetworkService.IsOnline)
			{
				this.IsSendingCode = false;
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertNoConnectionTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertKycCodeOfflineBody)]);
				return;
			}

			int Step = this.stepIndex;
			int Attempt = ++this.sendAttempts;
			bool Sent = false;
			Exception? Failure = null;

			this.IsSendingCode = true;
			try
			{
				string Value = this.ValueOf(Kind);
				Sent = Kind == KycContactKind.Phone
					? await CodeRequests.SendToPhoneAsync(Value, Resend)
					: await CodeRequests.SendToEMailAsync(Value, Resend);
			}
			catch (Exception Ex)
			{
				Failure = Ex;
			}

			// An answer for a step that has passed, for a request a newer one replaced, or after the user went back, changes
			// nothing.
			if (this.hasEnded || Step != this.stepIndex || Attempt != this.sendAttempts)
			{
				if (Failure is not null)
					ServiceRef.LogService.LogException(Failure);

				return;
			}

			this.IsSendingCode = false;

			if (Sent)
			{
				this.ResetCodeEntry();
				this.IsCodeSent = true;
				this.StartTimer(WaitSecondsOf(Kind));
			}
			else
			{
				await this.ShowSendFailedAsync(Kind, Failure);
			}
		}

		/// <summary>
		/// Keeps the phone number and email address as pending, now that every code was accepted, and goes back so the form
		/// sends the application at once. They become the confirmation only once the application was sent. An application that
		/// sends only one of them keeps the other empty, as it sends it.
		/// </summary>
		/// <returns>A task that completes when the page has gone back.</returns>
		private async Task FinishAsync()
		{
			DateTime FirstAcceptedUtc = DateTime.UtcNow;
			foreach (DateTime AcceptedUtc in this.acceptedUtc.Values)
			{
				if (AcceptedUtc < FirstAcceptedUtc)
					FirstAcceptedUtc = AcceptedUtc;
			}

			DateTime PhoneUtc = this.acceptedUtc.TryGetValue(KycContactKind.Phone, out DateTime Phone) ? Phone : FirstAcceptedUtc;
			DateTime EMailUtc = this.acceptedUtc.TryGetValue(KycContactKind.EMail, out DateTime EMail) ? EMail : FirstAcceptedUtc;

			await KycContactStore.SavePendingPhoneAsync(this.ValueOf(KycContactKind.Phone), PhoneUtc);
			await KycContactStore.SavePendingEMailAsync(this.ValueOf(KycContactKind.EMail), EMailUtc);

			if (this.hasEnded)
				return;

			this.End(true);
			await ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Ends the confirmation once: tells the form if every code was accepted, and stops the wait between codes.
		/// </summary>
		/// <param name="Confirmed">If every code was accepted and kept as pending.</param>
		private void End(bool Confirmed)
		{
			if (this.hasEnded)
				return;

			this.hasEnded = true;
			this.countDownTimer?.Stop();
			this.navigationArgs?.TrySetConfirmed(Confirmed);
			this.VerifyCodeCommand.NotifyCanExecuteChanged();
			this.SendCodeCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Tells the user that a code could not be sent. When the service refuses for now, after too many failed logins, its
		/// own text says until when. Nothing is said once the user has gone back.
		/// </summary>
		/// <param name="Kind">What the code was for.</param>
		/// <param name="Ex">What went wrong, or null when the service said no without an error.</param>
		/// <returns>A task that completes when the user has closed the message.</returns>
		private async Task ShowSendFailedAsync(KycContactKind Kind, Exception? Ex)
		{
			if (Ex is not null)
				ServiceRef.LogService.LogException(Ex);

			if (this.hasEnded)
				return;

			string Title = Kind == KycContactKind.Phone
				? ServiceRef.Localizer[nameof(AppResources.AlertKycPhoneCodeNotSentTitle)]
				: ServiceRef.Localizer[nameof(AppResources.AlertKycEMailCodeNotSentTitle)];
			string Message = ServiceRef.Localizer[nameof(AppResources.AlertKycCodeNotSentBody)];

			// The service's own words name this network's address, so the app says it in its own words.
			if (Ex is Waher.Content.Getters.WebException WebError && CodeEntryRules.IsRefusedForNow((int)WebError.StatusCode))
			{
				ServerRefusal Refusal = await ServiceRef.XmppService.InterpretRefusalAsync(WebError.Message, Constants.Domains.IdDomain);
				Message = ServerRefusalTexts.CodesText(Refusal);
			}

			await ServiceRef.AlertService.ShowErrorAsync(Title, Message);
		}

		/// <summary>
		/// Shows the title, where the code goes, and what comes after it, for the step shown.
		/// </summary>
		private void ApplyStepTexts()
		{
			if (this.steps.Count == 0)
				return;

			KycContactKind Kind = this.CurrentKind;
			this.StepKey = Kind == KycContactKind.Phone ? "phone" : "email";
			this.TitleText = Kind == KycContactKind.Phone
				? ServiceRef.Localizer[nameof(AppResources.KycConfirmPhoneTitle)]
				: ServiceRef.Localizer[nameof(AppResources.KycConfirmEmailTitle)];

			(string Before, string After) = SignUpText.SplitAroundPlaceholder(ServiceRef.Localizer[nameof(AppResources.KycConfirmCodeSent)]);
			this.CodeSentBefore = Before;
			this.CodeSentDestination = this.DisplayOf(Kind);
			this.CodeSentAfter = After;

			this.NextText = this.stepIndex + 1 < this.steps.Count
				? ServiceRef.Localizer[nameof(AppResources.KycConfirmThenEmail), this.DisplayOf(this.steps[this.stepIndex + 1])]
				: ServiceRef.Localizer[nameof(AppResources.KycConfirmThenSend)];
		}

		/// <summary>
		/// Gets the phone number or email address the application sends.
		/// </summary>
		/// <param name="Kind">Which of the two.</param>
		/// <returns>The number or address, or an empty string when the application sends none.</returns>
		private string ValueOf(KycContactKind Kind)
		{
			return Kind == KycContactKind.Phone
				? this.navigationArgs?.Phone ?? string.Empty
				: this.navigationArgs?.EMail ?? string.Empty;
		}

		/// <summary>
		/// Gets the phone number or email address as the user reads it: a phone number with its country's dialling code apart.
		/// </summary>
		/// <param name="Kind">Which of the two.</param>
		/// <returns>The number or address to show.</returns>
		private string DisplayOf(KycContactKind Kind)
		{
			string Value = this.ValueOf(Kind);
			if (Kind != KycContactKind.Phone)
				return Value;

			string? DialCode = ISO_3166_1.TryGetCountryByPhone(Value, out ISO_3166_Country? Country) ? Country.DialCode : null;
			return SignUpText.GroupPhoneNumber(Value, DialCode);
		}

		/// <summary>
		/// Gets the seconds the user waits before another code can be sent, as at sign-up: longer for a text message.
		/// </summary>
		/// <param name="Kind">What the code is for.</param>
		/// <returns>The seconds.</returns>
		private static int WaitSecondsOf(KycContactKind Kind)
		{
			return Kind == KycContactKind.Phone ? phoneWaitSeconds : eMailWaitSeconds;
		}

		private void ResetCodeEntry()
		{
			this.CodeState = CodeEntryState.Entering;
			this.CodeText = string.Empty;
		}

		private void StartTimer(int Seconds)
		{
			this.CountDownSeconds = Math.Max(Seconds, 0);

			if (this.countDownTimer is null)
				return;

			if (Seconds > 0)
			{
				if (!this.countDownTimer.IsRunning)
					this.countDownTimer.Start();
			}
			else
			{
				this.countDownTimer.Stop();
			}
		}

		private void StopTimer()
		{
			this.countDownTimer?.Stop();
			this.CountDownSeconds = 0;
		}

		private void CountDownTimer_Tick(object? Sender, EventArgs E)
		{
			if (this.countDownTimer is null)
				return;

			if (this.CountDownSeconds > 0)
				this.CountDownSeconds--;
			else
				this.countDownTimer.Stop();
		}

		private void LocalizationManager_PropertyChanged(object? Sender, PropertyChangedEventArgs E)
		{
			this.ApplyStepTexts();
			this.OnPropertyChanged(nameof(this.CountDownText));
			this.OnPropertyChanged(nameof(this.CodeName));
			this.OnPropertyChanged(nameof(this.CodeHint));
		}
	}
}
