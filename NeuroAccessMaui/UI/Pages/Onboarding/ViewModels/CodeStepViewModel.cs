using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.Xmpp;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The base of the onboarding steps that confirm a phone number or an email address with a code. The step first asks for
	/// the number or address and sends a code to it, and then shows the code entry on the same step, where the user types the
	/// code, can ask for a new one, or goes back to change the number or address.
	/// </summary>
	/// <remarks>
	/// <see cref="CodeEntryRules"/> decides what the user can do while entering the code, and when a code can be sent. Every
	/// code can be checked once, so a wrong code is never sent again: the user waits a short while and gets a new one. The
	/// code is checked as soon as all its digits are typed into the shown entry; setting the code while the entry is hidden
	/// never starts a check.
	/// <para>
	/// After too many failed attempts from this network, the service refuses to send codes for a while, or until support
	/// lifts a block. The step then says so in the app's own words, never the service's, and holds back Send code until the
	/// pause is over or the phone changes network.
	/// </para>
	/// </remarks>
	public abstract partial class CodeStepViewModel : BaseOnboardingStepViewModel
	{
		private CancellationTokenSource? refusalWait;

		/// <summary>
		/// Creates the view model of a step that confirms something with a code.
		/// </summary>
		/// <param name="Step">The step.</param>
		protected CodeStepViewModel(OnboardingStep Step)
			: base(Step)
		{
		}

		/// <summary>
		/// If a code has been sent, so the code entry is shown instead of the phone number or email address.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsDestinationShown))]
		private bool isCodeSent;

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
		[NotifyPropertyChangedFor(nameof(IsWaitingForNewCode), nameof(IsNewCodeOffered), nameof(IsBackToCodeOffered))]
		[NotifyCanExecuteChangedFor(nameof(VerifyCodeCommand), nameof(ResendCodeCommand))]
		private CodeEntryState codeState = CodeEntryState.Entering;

		/// <summary>
		/// The seconds left before another code can be sent to the same number or address.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CountDownText), nameof(IsWaitingForNewCode), nameof(IsNewCodeOffered))]
		[NotifyPropertyChangedFor(nameof(IsSendHeldBack), nameof(IsBackToCodeOffered))]
		[NotifyCanExecuteChangedFor(nameof(ResendCodeCommand))]
		private int countDownSeconds;

		/// <summary>
		/// The timer that counts down <see cref="CountDownSeconds"/>.
		/// </summary>
		[ObservableProperty]
		private IDispatcherTimer? countDownTimer;

		/// <summary>
		/// What the code service said no to, when it paused or blocked codes for this network, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsCodesPaused), nameof(IsCodesBlocked), nameof(IsCodesRefused), nameof(IsSendCodeShown))]
		[NotifyPropertyChangedFor(nameof(CodesRefusalText))]
		[NotifyCanExecuteChangedFor(nameof(ResendCodeCommand))]
		private ServerRefusal? codesRefusal;

		/// <summary>
		/// If the code service paused codes for this network for a while.
		/// </summary>
		public bool IsCodesPaused => this.CodesRefusal?.Kind == ServerRefusalKind.Paused;

		/// <summary>
		/// If the code service blocked codes for this network until support lifts the block.
		/// </summary>
		public bool IsCodesBlocked => this.CodesRefusal?.Kind == ServerRefusalKind.Blocked;

		/// <summary>
		/// If the code service refuses to send codes to this network for now.
		/// </summary>
		public bool IsCodesRefused => this.CodesRefusal is not null;

		/// <summary>
		/// If Send code shows. It is gone while codes are blocked for this network.
		/// </summary>
		public bool IsSendCodeShown => !this.IsCodesBlocked;

		/// <summary>
		/// What the step says while the code service refuses codes, such as "Too many wrong codes from this network. You can
		/// ask for a new code later today.", or an empty string.
		/// </summary>
		public string CodesRefusalText => this.CodesRefusal is null ? string.Empty : ServerRefusalTexts.CodesText(this.CodesRefusal);

		/// <summary>
		/// If the phone number or email address is asked for, rather than the code.
		/// </summary>
		public bool IsDestinationShown => !this.IsCodeSent;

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
		/// If the code couldn't be checked.
		/// </summary>
		public bool IsCheckFailed => this.CodeState == CodeEntryState.Failed;

		/// <summary>
		/// If the code typed is of no more use, so the user needs a new one.
		/// </summary>
		public bool NeedsNewCode => CodeEntryRules.NeedsNewCode(this.CodeState);

		/// <summary>
		/// If the user still waits before a new code can be asked for, so the time left is shown instead of the button.
		/// </summary>
		public bool IsWaitingForNewCode => CodeEntryRules.IsWaitingForNewCode(this.CodeState, this.CountDownSeconds);

		/// <summary>
		/// If the button that asks for a new code is shown.
		/// </summary>
		public bool IsNewCodeOffered => !this.IsWaitingForNewCode && this.CodeState != CodeEntryState.Accepted;

		/// <summary>
		/// The line that says how long the user waits before a new code can be asked for, such as "You can ask for a new code
		/// in 0:45".
		/// </summary>
		public string CountDownText => ServiceRef.Localizer[nameof(AppResources.SignUpNewCodeIn), CodeEntryRules.FormatWait(this.CountDownSeconds)];

		/// <summary>
		/// If sending a code to the number or address typed now waits for the wait between codes: it is where the last code
		/// went. A different one can have a code at once.
		/// </summary>
		public bool IsSendHeldBack => CodeEntryRules.IsSendHeldBack(this.CurrentDestination, this.SentTo, this.CountDownSeconds);

		/// <summary>
		/// If the number or address offers a way back to the code entry, while the wait runs for the code that went there.
		/// </summary>
		public bool IsBackToCodeOffered => CodeEntryRules.OffersBackToCode(this.CurrentDestination, this.SentTo, this.CountDownSeconds, this.CodeState);

		/// <summary>
		/// The part of the line under the code entry's title before where the code went.
		/// </summary>
		public string CodeSentBefore => SignUpText.SplitAroundPlaceholder(this.CodeSentTemplate).Before;

		/// <summary>
		/// Where the code went, shown in bold.
		/// </summary>
		public string CodeSentDestination => this.SentToDisplay;

		/// <summary>
		/// The part of the line under the code entry's title after where the code went.
		/// </summary>
		public string CodeSentAfter => SignUpText.SplitAroundPlaceholder(this.CodeSentTemplate).After;

		/// <summary>
		/// The text of the link that goes back to change the phone number or email address.
		/// </summary>
		public abstract string ChangeDestinationText { get; }

		/// <summary>
		/// The spoken name of the code's boxes, in the app's language. The code entry adds the digits typed.
		/// </summary>
		public string CodeName => ServiceRef.Localizer[nameof(AppResources.SignUpCodeLabel)];

		/// <summary>
		/// What activating the code's boxes does, for screen readers, in the app's language.
		/// </summary>
		public string CodeHint => ServiceRef.Localizer[nameof(AppResources.SignUpCodeHint)];

		/// <summary>
		/// If the code entry offers to change the phone number or email address. It doesn't when the number or address on file
		/// is confirmed as it is.
		/// </summary>
		public virtual bool CanChangeDestination => true;

		/// <summary>
		/// If the code can be checked now.
		/// </summary>
		public bool CanVerifyCode => CodeEntryRules.CanVerify(this.CodeText, this.CodeState, this.IsBusy);

		/// <summary>
		/// If a new code can be asked for now.
		/// </summary>
		public bool CanResendCode => CodeEntryRules.CanAskForNewCode(this.CodeState, this.CountDownSeconds, this.IsBusy) &&
			this.CodesRefusal is null;

		/// <summary>
		/// The phone number or email address the last code was sent to, or an empty string.
		/// </summary>
		protected string SentTo { get; set; } = string.Empty;

		/// <summary>
		/// The phone number or email address typed now, in the form a code is sent to.
		/// </summary>
		protected abstract string CurrentDestination { get; }

		/// <summary>
		/// Where the last code went, as it is shown to the user.
		/// </summary>
		protected abstract string SentToDisplay { get; }

		/// <summary>
		/// The localized line under the code entry's title, with <c>{0}</c> where the code went.
		/// </summary>
		protected abstract string CodeSentTemplate { get; }

		/// <summary>
		/// What the user is told when a code could not be sent.
		/// </summary>
		protected abstract string SendFailedText { get; }

		/// <summary>
		/// The seconds the user waits before another code can be sent.
		/// </summary>
		protected abstract int CodeWaitSeconds { get; }

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			LocalizationManager.Current.PropertyChanged += this.LocalizationManager_PropertyChanged;
			ServiceRef.NetworkService.ConnectivityChanged += this.NetworkService_ConnectivityChanged;

			if (App.Current is not null)
			{
				this.CountDownTimer = App.Current.Dispatcher.CreateTimer();
				this.CountDownTimer.Interval = TimeSpan.FromSeconds(1);
				this.CountDownTimer.Tick += this.CountDownTimer_Tick;
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			LocalizationManager.Current.PropertyChanged -= this.LocalizationManager_PropertyChanged;
			ServiceRef.NetworkService.ConnectivityChanged -= this.NetworkService_ConnectivityChanged;
			this.StopRefusalWait();

			if (this.CountDownTimer is not null)
			{
				this.CountDownTimer.Stop();
				this.CountDownTimer.Tick -= this.CountDownTimer_Tick;
				this.CountDownTimer = null;
			}

			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		internal override Task OnActivatedAsync()
		{
			// A step shown again starts with the phone number or email address. The wait between codes goes on.
			this.ResetCodeEntry();
			this.IsCodeSent = false;
			return base.OnActivatedAsync();
		}

		/// <inheritdoc/>
		internal override Task OnBackAsync()
		{
			this.IsCodeSent = false;
			return base.OnBackAsync();
		}

		/// <summary>
		/// Sends a code to the phone number or email address the last code was sent to.
		/// </summary>
		/// <param name="Resend">If the request asks the service to send the code waiting again, which it doesn't count as a
		/// failed login. Without a code waiting, the service makes a new one.</param>
		/// <returns>If the code was sent.</returns>
		protected abstract Task<bool> RequestCodeAsync(bool Resend);

		/// <summary>
		/// Asks the verification service if a code is right.
		/// </summary>
		/// <param name="Code">The code, <see cref="CodeEntryRules.CodeLength"/> digits.</param>
		/// <returns>What the service answered.</returns>
		protected abstract Task<CodeCheckResult> CheckCodeAsync(string Code);

		/// <summary>
		/// Saves what the code confirmed and moves on.
		/// </summary>
		/// <param name="Result">The accepted result.</param>
		/// <returns>A task that completes when the step has moved on.</returns>
		protected abstract Task OnCodeAcceptedAsync(CodeCheckResult Result);

		/// <summary>
		/// Called when the wait between codes, or the number or address typed, changes, so steps can update what depends on
		/// them, such as their Send code button.
		/// </summary>
		protected virtual void OnCountDownChanged()
		{
		}

		/// <summary>
		/// Called when the step becomes busy or idle, so steps can update their commands.
		/// </summary>
		protected virtual void OnBusyChanged()
		{
		}

		/// <summary>
		/// Called when the app's language changes, so steps can update their texts.
		/// </summary>
		protected virtual void OnLanguageChanged()
		{
		}

		/// <summary>
		/// Tells the step that the phone number or email address typed has changed, so the wait and the way back to the code
		/// are worked out again.
		/// </summary>
		protected void OnDestinationChanged()
		{
			this.OnPropertyChanged(nameof(this.IsSendHeldBack));
			this.OnPropertyChanged(nameof(this.IsBackToCodeOffered));
			this.OnCountDownChanged();
		}

		/// <summary>
		/// Gets if a code sent to the number or address typed now goes as a resend of the code waiting there: it is where the
		/// last code went, and the user hasn't tried that code.
		/// </summary>
		/// <returns>If the request says <c>Resend</c>.</returns>
		protected bool ShouldResendTo()
		{
			return CodeEntryRules.IsSameDestination(this.CurrentDestination, this.SentTo) && CodeEntryRules.ShouldResend(this.CodeState);
		}

		/// <summary>
		/// Shows the code entry for a code that has just been sent, and starts the wait before another can be sent.
		/// </summary>
		protected void ShowCodeEntry()
		{
			this.ResetCodeEntry();
			this.IsCodeSent = true;
			this.StartTimer(this.CodeWaitSeconds);
			this.RaiseCodeSentText();
		}

		/// <summary>
		/// Stops the wait between codes, once the code is accepted.
		/// </summary>
		protected void StopTimer()
		{
			this.CountDownTimer?.Stop();
			this.CountDownSeconds = 0;
		}

		/// <summary>
		/// Tells the user that a code could not be sent. When the service refuses for now, after too many failed attempts from
		/// this network, the step says so in its own words, with the number or address, instead of a message.
		/// </summary>
		/// <param name="Ex">What went wrong, or null when the service said no without an error.</param>
		/// <returns>A task that completes when the user has been told.</returns>
		protected async Task ShowSendFailedAsync(Exception? Ex)
		{
			if (Ex is not null)
				ServiceRef.LogService.LogException(Ex);

			if (Ex is Waher.Content.Getters.WebException WebError && CodeEntryRules.IsRefusedForNow((int)WebError.StatusCode))
			{
				ServerRefusal Refusal = await ServiceRef.XmppService.InterpretRefusalAsync(WebError.Message, Constants.Domains.IdDomain);
				this.ShowCodesRefusal(Refusal);
				return;
			}

			await ServiceRef.AlertService.ShowErrorAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertOnboardingCodeNotSentTitle)],
				this.SendFailedText,
				SupportDetails: Ex is null ? null : AlertRules.SupportText(Ex));
		}

		/// <summary>
		/// Shows that the code service refuses codes for this network, with the number or address, where Send code is, until
		/// the pause is over, a while has passed, or the phone changes network. Attempts during a pause or a block don't count
		/// as failed, so trying again then is safe.
		/// </summary>
		/// <param name="Refusal">What the code service said no to.</param>
		private void ShowCodesRefusal(ServerRefusal Refusal)
		{
			this.StopRefusalWait();

			this.IsCodeSent = false;
			this.SetCodesRefusal(Refusal);

			DateTime Next = Refusal.NextAttemptUtc ?? DateTime.UtcNow + ServerRefusal.BlockedRetryInterval;
			TimeSpan Wait = Next - DateTime.UtcNow;
			if (Wait < TimeSpan.Zero)
				Wait = TimeSpan.Zero;

			CancellationTokenSource Cancel = new();
			this.refusalWait = Cancel;
			_ = this.EndRefusalAfterAsync(Wait, Cancel.Token);
		}

		/// <summary>
		/// Lets the user ask for codes again after a wait, unless the wait is cut short.
		/// </summary>
		/// <param name="Wait">How long to wait.</param>
		/// <param name="Cancel">Cuts the wait short.</param>
		/// <returns>A task that completes when the wait is over.</returns>
		private async Task EndRefusalAfterAsync(TimeSpan Wait, CancellationToken Cancel)
		{
			try
			{
				await Task.Delay(Wait, Cancel);
				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (!Cancel.IsCancellationRequested)
						this.SetCodesRefusal(null);
				});
			}
			catch (TaskCanceledException)
			{
				// The step closed, the phone changed network, or a new refusal came.
			}
		}

		/// <summary>
		/// Stops waiting for the end of a refusal.
		/// </summary>
		private void StopRefusalWait()
		{
			this.refusalWait?.Cancel();
			this.refusalWait?.Dispose();
			this.refusalWait = null;
		}

		private void NetworkService_ConnectivityChanged(object? Sender, ConnectivityChangedEventArgs E)
		{
			// A new network may have a new address, which the code service hasn't paused or blocked.
			MainThread.BeginInvokeOnMainThread(() =>
			{
				if (this.CodesRefusal is null)
					return;

				this.StopRefusalWait();
				this.SetCodesRefusal(null);
			});
		}

		/// <summary>
		/// Notes what the code service said no to, or that it no longer does, and lets the step update Send code.
		/// </summary>
		/// <param name="Refusal">The refusal, or null.</param>
		private void SetCodesRefusal(ServerRefusal? Refusal)
		{
			this.CodesRefusal = Refusal;
			this.OnCountDownChanged();
		}

		/// <summary>
		/// Opens a mail to support, with the details of the refusal.
		/// </summary>
		/// <returns>A task that completes when the mail app has opened.</returns>
		[RelayCommand]
		private Task EmailSupportAsync()
		{
			return this.CodesRefusal is null ? Task.CompletedTask : ServerRefusalTexts.EmailSupportAsync(this.CodesRefusal);
		}

		/// <summary>
		/// Copies the details of the refusal for support.
		/// </summary>
		/// <returns>A task that completes when the details are copied.</returns>
		[RelayCommand]
		private Task CopyDetailsAsync()
		{
			return this.CodesRefusal is null ? Task.CompletedTask : ServerRefusalTexts.CopyDetailsAsync(this.CodesRefusal);
		}

		/// <summary>
		/// Posts a request to the verification service, and reads its answer.
		/// </summary>
		/// <param name="Resource">The resource, such as <c>SendVerificationMessage.ws</c>.</param>
		/// <param name="Request">The fields of the request.</param>
		/// <returns>The answer.</returns>
		/// <exception cref="Exception">If the service could not be reached or refused the request.</exception>
		protected static Task<Dictionary<string, object>?> PostToServiceAsync(string Resource, Dictionary<string, object> Request)
		{
			return CodeRequests.PostAsync(Resource, Request);
		}

		/// <summary>
		/// Asks the verification service to check a code, and reads what the answer means.
		/// </summary>
		/// <param name="Request">The fields of the request, with the code.</param>
		/// <param name="NeedsProvider">If an accepted answer must name a provider, as it does for a phone number.</param>
		/// <returns>The result. A refusal because no code was waiting means the code expired; other problems mean the check
		/// failed.</returns>
		protected static Task<CodeCheckResult> PostCheckAsync(Dictionary<string, object> Request, bool NeedsProvider)
		{
			return CodeRequests.CheckAsync(Request, NeedsProvider);
		}

		/// <summary>
		/// Turns a code into the number the verification service expects.
		/// </summary>
		/// <param name="Code">The code, <see cref="CodeEntryRules.CodeLength"/> digits.</param>
		/// <returns>The number.</returns>
		protected static int CodeToNumber(string Code)
		{
			return CodeRequests.CodeToNumber(Code);
		}

		/// <summary>
		/// The fields every request to send a code has, besides the phone number or email address.
		/// </summary>
		/// <param name="Resend">If the service sends the code waiting again, rather than making a new one.</param>
		/// <returns>The fields.</returns>
		protected static Dictionary<string, object> CreateSendRequest(bool Resend)
		{
			return CodeRequests.CreateSendRequest(Resend);
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs E)
		{
			base.OnPropertyChanged(E);

			if (E.PropertyName == nameof(this.IsBusy))
			{
				this.VerifyCodeCommand.NotifyCanExecuteChanged();
				this.ResendCodeCommand.NotifyCanExecuteChanged();
				this.OnBusyChanged();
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

			// The code is checked as soon as all its digits are typed or pasted into the shown entry.
			if (this.IsCodeSent && this.CanVerifyCode)
				_ = this.VerifyCodeCommand.ExecuteAsync(null);
		}

		partial void OnCountDownSecondsChanged(int Value)
		{
			this.OnCountDownChanged();
		}

		/// <summary>
		/// Checks the code typed.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanVerifyCode))]
		private async Task VerifyCodeAsync()
		{
			if (!this.CanVerifyCode)
				return;

			string Code = this.CodeText;
			CodeCheckResult Result;

			this.CodeState = CodeEntryState.Checking;
			this.IsBusy = true;
			try
			{
				Result = await this.CheckCodeAsync(Code);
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

			this.CodeState = Result.State;

			if (!Result.IsAccepted)
			{
				// A wrong code never shortens the wait, and makes it at least a short while, since each new code is a text
				// message. A code that ran out needs no wait.
				int Wait = CodeEntryRules.SecondsLeftAfterCheck(Result.State, this.CountDownSeconds);
				if (Wait != this.CountDownSeconds)
					this.StartTimer(Wait);

				return;
			}

			this.StopTimer();

			try
			{
				await this.OnCodeAcceptedAsync(Result);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				this.CodeState = CodeEntryState.Failed;
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertOnboardingCodeStepFailedTitle)]);
			}
		}

		/// <summary>
		/// Sends a new code, or the code the user hasn't tried again, and clears what was typed.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanResendCode))]
		private async Task ResendCodeAsync()
		{
			if (!ServiceRef.NetworkService.IsOnline)
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertNoConnectionTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertOnboardingNoCodeOfflineBody)]);
				return;
			}

			this.IsBusy = true;
			try
			{
				if (await this.RequestCodeAsync(CodeEntryRules.ShouldResend(this.CodeState)))
				{
					this.ResetCodeEntry();
					this.StartTimer(this.CodeWaitSeconds);
				}
				else
				{
					await this.ShowSendFailedAsync(null);
				}
			}
			catch (Exception Ex)
			{
				await this.ShowSendFailedAsync(Ex);
			}
			finally
			{
				this.IsBusy = false;
			}
		}

		/// <summary>
		/// Goes back from the code entry to change the phone number or email address. The code typed is kept, in case the user
		/// comes back to it.
		/// </summary>
		[RelayCommand]
		private void ChangeDestination()
		{
			this.IsCodeSent = false;
			this.OnDestinationChanged();
		}

		/// <summary>
		/// Goes back from the phone number or email address to the code entry for the code that went there.
		/// </summary>
		[RelayCommand]
		private void BackToCode()
		{
			this.IsCodeSent = true;
		}

		private void ResetCodeEntry()
		{
			this.CodeState = CodeEntryState.Entering;
			this.CodeText = string.Empty;
		}

		private void StartTimer(int Seconds)
		{
			this.CountDownSeconds = Seconds;

			if (this.CountDownTimer is null)
				return;

			if (Seconds > 0)
			{
				if (!this.CountDownTimer.IsRunning)
					this.CountDownTimer.Start();
			}
			else
			{
				this.CountDownTimer.Stop();
			}
		}

		private void CountDownTimer_Tick(object? Sender, EventArgs E)
		{
			if (this.CountDownTimer is null)
				return;

			if (this.CountDownSeconds > 0)
				this.CountDownSeconds--;
			else
				this.CountDownTimer.Stop();
		}

		private void RaiseCodeSentText()
		{
			this.OnPropertyChanged(nameof(this.CodeSentBefore));
			this.OnPropertyChanged(nameof(this.CodeSentDestination));
			this.OnPropertyChanged(nameof(this.CodeSentAfter));
		}

		private void LocalizationManager_PropertyChanged(object? Sender, PropertyChangedEventArgs E)
		{
			this.OnPropertyChanged(nameof(this.CountDownText));
			this.OnPropertyChanged(nameof(this.ChangeDestinationText));
			this.OnPropertyChanged(nameof(this.CodeName));
			this.OnPropertyChanged(nameof(this.CodeHint));
			this.OnPropertyChanged(nameof(this.CodesRefusalText));
			this.RaiseCodeSentText();
			this.OnLanguageChanged();
		}
	}
}
