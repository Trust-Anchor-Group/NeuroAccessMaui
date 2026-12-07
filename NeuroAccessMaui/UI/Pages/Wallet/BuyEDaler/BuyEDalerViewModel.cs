using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.Wallet;
using NeuroAccessMaui.UI.Pages.Main.Calculator;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UI.Pages.Wallet.BuyEDaler
{
	/// <summary>
	/// View model of the amount page of Add money. The user enters an amount, and the payment service takes the payment,
	/// usually on its own page. The page then shows that the money was added, or why the payment didn't go through.
	/// </summary>
	/// <remarks>
	/// The server reports the amount that was added, which can differ from the amount asked for. There are no limits on
	/// the amount besides it being above zero, and the service's fees are not known to the app. Payment services need an
	/// approved ID with a country; without one, the page offers to get an ID.
	/// </remarks>
	public partial class BuyEDalerViewModel : XmppViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly IBuyEDalerServiceProvider? serviceProvider;
		private readonly int maxDecimals;

		/// <summary>
		/// Creates the view model of the amount page.
		/// </summary>
		/// <param name="Args">The payment service and the wallet's balance.</param>
		public BuyEDalerViewModel(BuyEDalerNavigationArgs? Args)
			: base()
		{
			this.serviceProvider = Args?.ServiceProvider;

			Balance? Balance = Args?.Balance ?? ServiceRef.XmppService.CurrentEDalerBalance;
			this.Currency = Balance?.Currency ?? string.Empty;
			this.maxDecimals = Balance is null ? AmountEntry.DefaultMaxDecimals : AmountEntry.DecimalsFor(Balance.Amount, Balance.Reserved);
			this.ServiceName = this.serviceProvider?.Name ?? string.Empty;
			this.ServiceLogoUrl = this.serviceProvider?.IconUrl;
			this.ServiceLogoWidth = this.serviceProvider?.IconWidth ?? 0;
			this.ServiceLogoHeight = this.serviceProvider?.IconHeight ?? 0;
		}

		#region Properties

		/// <summary>
		/// The amount as the user typed it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(AmountProblemText))]
		[NotifyPropertyChangedFor(nameof(HasAmountProblem))]
		[NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
		private string? amountText;

		/// <summary>
		/// Where adding the money has come.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsEntering))]
		[NotifyPropertyChangedFor(nameof(IsWaiting))]
		[NotifyPropertyChangedFor(nameof(IsDone))]
		[NotifyPropertyChangedFor(nameof(IsFailed))]
		[NotifyPropertyChangedFor(nameof(ShowsOffline))]
		[NotifyPropertyChangedFor(nameof(ShowsContinue))]
		[NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
		private TransferStep step = TransferStep.Entering;

		/// <summary>
		/// What was added, once the payment went through.
		/// </summary>
		[ObservableProperty]
		private string? doneText;

		/// <summary>
		/// Why the payment didn't go through.
		/// </summary>
		[ObservableProperty]
		private string? failedText;

		/// <summary>
		/// Why payment services can't be used, when the user's ID or account is the reason, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsAccessProblem))]
		[NotifyPropertyChangedFor(nameof(ShowsGetId))]
		[NotifyPropertyChangedFor(nameof(GetIdText))]
		[NotifyPropertyChangedFor(nameof(ShowsContinue))]
		[NotifyPropertyChangedFor(nameof(ShowsOffline))]
		[NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
		private string? accessProblemText;

		/// <summary>
		/// If getting an ID solves the access problem.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsGetId))]
		[NotifyPropertyChangedFor(nameof(GetIdText))]
		private bool accessProblemNeedsId;

		/// <summary>
		/// The wallet's currency.
		/// </summary>
		public string Currency { get; }

		/// <summary>
		/// The name of the payment service.
		/// </summary>
		public string ServiceName { get; }

		/// <summary>
		/// The web address of the payment service's logo, or null or empty when it has none. The wallet icon is shown then.
		/// </summary>
		public string? ServiceLogoUrl { get; }

		/// <summary>
		/// The width of the payment service's logo, in pixels, as the service declares it, or 0 when it doesn't.
		/// </summary>
		public int ServiceLogoWidth { get; }

		/// <summary>
		/// The height of the payment service's logo, in pixels, as the service declares it, or 0 when it doesn't.
		/// </summary>
		public int ServiceLogoHeight { get; }

		/// <summary>
		/// A zero amount, written as amounts are, shown in the empty amount field.
		/// </summary>
		public string AmountPlaceholder => AmountFormat.Format(0, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// The amount, and what it is like.
		/// </summary>
		public AmountCheck AmountCheck => AmountEntry.Check(this.AmountText, LocalizationManager.Current.CurrentCulture, null, this.maxDecimals);

		/// <summary>
		/// What is wrong with the amount, or null.
		/// </summary>
		public string? AmountProblemText => WalletTexts.AmountProblem(this.AmountCheck.Status, this.maxDecimals, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// If something is wrong with the amount.
		/// </summary>
		public bool HasAmountProblem => this.AmountCheck.HasProblem;

		/// <summary>
		/// If the user enters the amount.
		/// </summary>
		public bool IsEntering => this.Step == TransferStep.Entering;

		/// <summary>
		/// If the payment service is taking the payment.
		/// </summary>
		public bool IsWaiting => this.Step == TransferStep.Waiting;

		/// <summary>
		/// If the money was added.
		/// </summary>
		public bool IsDone => this.Step == TransferStep.Done;

		/// <summary>
		/// If the payment didn't go through.
		/// </summary>
		public bool IsFailed => this.Step == TransferStep.Failed;

		/// <summary>
		/// If the page shows that payment services can't be used, because of the user's ID or account.
		/// </summary>
		public bool ShowsAccessProblem => this.AccessProblemText is not null;

		/// <summary>
		/// If the page offers to get an ID.
		/// </summary>
		public bool ShowsGetId => this.ShowsAccessProblem && this.AccessProblemNeedsId;

		/// <summary>
		/// The text of the action that opens where the user gets an ID, or null when an ID doesn't help.
		/// </summary>
		public string? GetIdText => this.ShowsGetId ? ServiceRef.Localizer[nameof(AppResources.ScanGetId)].Value : null;

		/// <summary>
		/// If the page shows that the payment can't be started, since the phone is offline.
		/// </summary>
		public bool ShowsOffline => this.IsEntering && !this.IsConnected && !this.ShowsAccessProblem;

		/// <summary>
		/// If the Continue button is shown.
		/// </summary>
		public bool ShowsContinue => this.IsEntering && !this.ShowsAccessProblem;

		/// <summary>
		/// If the payment can be started: a valid amount, while connected.
		/// </summary>
		public bool CanContinue => this.Step == TransferStep.Entering && this.IsConnected && this.AmountCheck.IsValid &&
			this.serviceProvider is not null && !this.ShowsAccessProblem;

		#endregion

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.IsConnected))
			{
				this.OnPropertyChanged(nameof(this.ShowsOffline));
				this.ContinueCommand.NotifyCanExecuteChanged();
			}
		}

		#region Commands

		/// <summary>
		/// Asks the payment service to take the payment, after the user confirms it's them, and waits for the result.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(CanContinue))]
		private async Task ContinueAsync()
		{
			IBuyEDalerServiceProvider? Provider = this.serviceProvider;
			AmountCheck Check = this.AmountCheck;

			if (Provider is null || !Check.IsValid)
				return;

			PaymentTransaction Transaction;

			try
			{
				// The prompt shows the amount and the service, so the user sees what they confirm.
				string Details = ServiceRef.Localizer[nameof(AppResources.WalletConfirmAdd),
					AmountFormat.FormatWithCurrency(Check.Amount, this.Currency, LocalizationManager.Current.CurrentCulture), this.ServiceName].Value;

				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.PayOnline, true, Details))
					return;

				this.Step = TransferStep.Waiting;

				// The payment service only accepts currency codes in capitals.
				Transaction = await ServiceRef.XmppService.InitiateBuyEDaler(Provider.Id, Provider.Type, Check.Amount,
					this.Currency.ToUpperInvariant());
			}
			catch (Exception Ex)
			{
				await this.ShowRequestFailedAsync(Ex);
				return;
			}

			try
			{
				decimal? Added = await Transaction.Wait();
				ServiceRef.TagProfile.HasWallet = true;

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.DoneText = ServiceRef.Localizer[nameof(AppResources.WalletMoneyAdded),
						AmountFormat.FormatWithCurrency(Added ?? Check.Amount, this.Currency, LocalizationManager.Current.CurrentCulture)].Value;
					this.Step = TransferStep.Done;
				});
			}
			catch (Exception Ex)
			{
				// The payment service's own reason, such as a cancelled payment.
				ServiceRef.LogService.LogException(Ex);
				await this.ShowFailedAsync(FailureText(Ex));
			}
		}

		/// <summary>
		/// Opens the calculator, to work out the amount.
		/// </summary>
		[RelayCommand]
		private async Task OpenCalculatorAsync()
		{
			try
			{
				CalculatorNavigationArgs Args = new(this, nameof(this.AmountText));
				await ServiceRef.NavigationService.GoToAsync(nameof(CalculatorPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCalculatorNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Goes back to Add money, to pick another payment service.
		/// </summary>
		[RelayCommand]
		private Task ChangeServiceAsync()
		{
			return this.GoBack();
		}

		/// <summary>
		/// Lets the user change the amount and try again, after the payment didn't go through.
		/// </summary>
		[RelayCommand]
		private void TryAgain()
		{
			this.Step = TransferStep.Entering;
		}

		/// <summary>
		/// Opens where the user gets, renews or follows their ID, when payment services need one.
		/// </summary>
		[RelayCommand]
		private async Task GetIdAsync()
		{
			try
			{
				await ServiceRef.IdentityApplicationGateService.OpenIdApplicationAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletIdNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Goes back to the wallet, after the money was added.
		/// </summary>
		[RelayCommand]
		private async Task DoneAsync()
		{
			try
			{
				await ServiceRef.NavigationService.PopToRootAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		/// <summary>
		/// Gives the calculator the amount in the form it reads, and other properties as they are.
		/// </summary>
		/// <param name="PropertyName">Name of property.</param>
		/// <returns>Property value.</returns>
		public override object? GetValue(string PropertyName)
		{
			if (PropertyName == nameof(this.AmountText))
				return AmountEntry.ForCalculator(this.AmountText, LocalizationManager.Current.CurrentCulture);

			return base.GetValue(PropertyName);
		}

		/// <summary>
		/// Puts the calculator's result in the amount field, written in the phone's language, and sets other properties as
		/// they are.
		/// </summary>
		/// <param name="PropertyName">Name of property.</param>
		/// <param name="Value">The value.</param>
		public override void SetValue(string PropertyName, object? Value)
		{
			if (PropertyName == nameof(this.AmountText))
				this.AmountText = AmountEntry.FromCalculator(Value?.ToString(), LocalizationManager.Current.CurrentCulture);
			else
				base.SetValue(PropertyName, Value);
		}

		/// <summary>
		/// Says why the payment didn't go through: in plain words when the reason is known, else in the payment service's own
		/// words.
		/// </summary>
		/// <param name="Ex">The error.</param>
		/// <returns>The text, or null when there is no reason to show.</returns>
		private static string? FailureText(Exception Ex)
		{
			string? Reason = WalletTexts.Problem(WalletTexts.ProblemOf(Ex, PaymentContext.Service));
			if (Reason is not null)
				return Reason;

			string? ServerText = WalletTexts.ServerTextOf(Ex);
			return ServerText is null ? null : ServiceRef.Localizer[nameof(AppResources.WalletAddMoneyFailedBecause), ServerText].Value;
		}

		/// <summary>
		/// Shows why the server turned down the request. A reason about the user's ID or account is shown on the page, with a
		/// way to get an ID when that helps. Other reasons are shown as the payment that didn't go through, and an unknown
		/// reason is also shown as an error message.
		/// </summary>
		/// <param name="Ex">The error.</param>
		private async Task ShowRequestFailedAsync(Exception Ex)
		{
			ServiceRef.LogService.LogException(Ex);

			PaymentProblem Problem = WalletTexts.ProblemOf(Ex, PaymentContext.Service);

			if (PaymentProblems.IsAccessProblem(Problem))
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.AccessProblemNeedsId = PaymentProblems.NeedsId(Problem);
					this.AccessProblemText = WalletTexts.Problem(Problem);
					this.Step = TransferStep.Entering;
				});
				return;
			}

			string? Reason = FailureText(Ex);
			await this.ShowFailedAsync(Reason);

			if (Reason is null)
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCreditsNotAddedTitle)]);
		}

		/// <summary>
		/// Shows that the payment didn't go through.
		/// </summary>
		/// <param name="Reason">Why, in plain words, or null when it isn't known.</param>
		private Task ShowFailedAsync(string? Reason)
		{
			return MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.FailedText = Reason ?? ServiceRef.Localizer[nameof(AppResources.WalletAddMoneyFailed)].Value;
				this.Step = TransferStep.Failed;
			});
		}
	}
}
