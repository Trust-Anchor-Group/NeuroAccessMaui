using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Wallet.AddMoney;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UI.Pages.Wallet
{
	/// <summary>
	/// Loads payment providers for Add money and Cash out and handles reconnects and ID requirements.
	/// </summary>
	public abstract partial class PaymentServicesViewModel : XmppViewModel
	{
		private bool isLoading;
		private bool hasLoaded;
		private bool hasFailed;

		/// <summary>
		/// Why payment services can't be used, when the user's ID or account is the reason, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsAccessProblem))]
		[NotifyPropertyChangedFor(nameof(ShowsGetId))]
		[NotifyPropertyChangedFor(nameof(GetIdText))]
		[NotifyPropertyChangedFor(nameof(ShowsFailed))]
		private string? accessProblemText;

		/// <summary>
		/// If getting an ID solves the access problem.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsGetId))]
		[NotifyPropertyChangedFor(nameof(GetIdText))]
		private bool accessProblemNeedsId;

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
		/// The providers available for the current operation.
		/// </summary>
		public ObservableCollection<PaymentServiceItem> Services { get; } = [];

		/// <summary>
		/// What the list of payment services shows.
		/// </summary>
		public WalletLoadState ServicesState => WalletLoadStates.Evaluate(this.isLoading, this.hasLoaded, this.hasFailed, this.IsConnected,
			this.Services.Count);

		/// <summary>
		/// If the list shows that it is loading.
		/// </summary>
		public bool ShowsLoading => this.ServicesState == WalletLoadState.Loading;

		/// <summary>
		/// If the list shows the payment services.
		/// </summary>
		public bool ShowsServices => this.ServicesState == WalletLoadState.Loaded;

		/// <summary>
		/// Whether the provider list is empty.
		/// </summary>
		public bool ShowsEmpty => this.ServicesState == WalletLoadState.Empty;

		/// <summary>
		/// If the list shows that the services couldn't be loaded.
		/// </summary>
		public bool ShowsFailed => this.ServicesState == WalletLoadState.Failed && !this.ShowsAccessProblem;

		/// <summary>
		/// If the list shows that the phone is offline.
		/// </summary>
		public bool ShowsOffline => this.ServicesState == WalletLoadState.Offline;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			_ = this.ReloadAsync();
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.IsConnected))
			{
				this.NotifyState();

				if (this.IsConnected && this.hasFailed && !this.isLoading)
					_ = this.ReloadAsync();
			}
		}

		/// <summary>
		/// Loads the balance and providers for the current operation and updates the page on the main thread.
		/// </summary>
		/// <returns>A task that completes when the page has the latest data.</returns>
		protected abstract Task LoadServicesAsync();

		/// <summary>
		/// Opens the ID application when a payment service requires one.
		/// </summary>
		/// <returns>A task that completes when navigation finishes.</returns>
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
		/// Refreshes the list. Only a failed load is retried when the connection returns.
		/// </summary>
		/// <returns>A task that completes after updating the list or reporting a failure.</returns>
		[RelayCommand]
		private async Task ReloadAsync()
		{
			if (this.isLoading)
				return;

			this.isLoading = true;
			this.NotifyState();

			try
			{
				if (!await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect))
					throw new TimeoutException();

				await this.LoadServicesAsync();
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.isLoading = false;
					this.hasLoaded = true;
					this.hasFailed = false;
					this.NotifyState();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				// The user's ID or account is shown as its own state, and an unknown reason as an error message. A timeout
				// while offline shows as offline.
				PaymentProblem Problem = WalletTexts.ProblemOf(Ex, PaymentContext.Service);
				bool IsAccessProblem = PaymentProblems.IsAccessProblem(Problem);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (IsAccessProblem)
					{
						this.AccessProblemNeedsId = PaymentProblems.NeedsId(Problem);
						this.AccessProblemText = WalletTexts.Problem(Problem);
					}

					this.isLoading = false;
					this.hasFailed = true;
					this.NotifyState();
				});

				if (!IsAccessProblem && Ex is not TimeoutException)
					await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletServicesNotLoadedTitle)]);
			}
		}

		/// <summary>
		/// Tells the page that the list's state may have changed.
		/// </summary>
		private void NotifyState()
		{
			this.OnPropertyChanged(nameof(this.ServicesState));
			this.OnPropertyChanged(nameof(this.ShowsLoading));
			this.OnPropertyChanged(nameof(this.ShowsServices));
			this.OnPropertyChanged(nameof(this.ShowsEmpty));
			this.OnPropertyChanged(nameof(this.ShowsFailed));
			this.OnPropertyChanged(nameof(this.ShowsOffline));
		}
	}
}
