using System.ComponentModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Chat;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Main.Calculator;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UI.Pages.Wallet.RequestPayment
{
	/// <summary>
	/// The view model to bind to for requesting a payment.
	/// </summary>
	public partial class RequestPaymentViewModel : QrXmppViewModel
	{
		private readonly RequestPaymentPage page;
		private readonly int maxDecimals;

		/// <summary>
		/// The view model to bind to for requesting a payment.
		/// </summary>
		/// <param name="Page">Page reference</param>
		/// <param name="Args">Navigation arguments</param>
		public RequestPaymentViewModel(RequestPaymentPage Page, EDalerBalanceNavigationArgs? Args)
			: base()
		{
			this.page = Page;

			this.Currency = Args?.Balance?.Currency;

			// An amount may have as many decimals as the balance has, and at least two.
			this.maxDecimals = AmountEntry.DecimalsFor(Args?.Balance?.Amount ?? 0, Args?.Balance?.Reserved ?? 0);

			this.Amount = 0;
			this.AmountText = string.Empty;
			this.AmountOk = false;

			// The extra amount may be left out, so an empty one is fine.
			this.AmountExtra = null;
			this.AmountExtraText = string.Empty;
			this.AmountExtraOk = true;

			this.RemoveQrCode();
		}

		#region Properties

		/// <summary>
		/// Amount of eDaler to process
		/// </summary>
		[ObservableProperty]
		private decimal amount;

		/// <summary>
		/// If <see cref="Amount"/> is OK.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(GenerateQrCodeCommand))]
		private bool amountOk;

		/// <summary>
		/// <see cref="Amount"/> as text.
		/// </summary>
		[ObservableProperty]
		private string? amountText;

		/// <summary>
		/// What is wrong with the amount the user typed, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasAmountProblem))]
		private string? amountProblemText;

		/// <summary>
		/// What is wrong with the extra amount the user typed, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasAmountExtraProblem))]
		private string? amountExtraProblemText;

		/// <summary>
		/// If something is wrong with the amount the user typed.
		/// </summary>
		public bool HasAmountProblem => this.AmountProblemText is not null;

		/// <summary>
		/// If something is wrong with the extra amount the user typed.
		/// </summary>
		public bool HasAmountExtraProblem => this.AmountExtraProblemText is not null;

		/// <summary>
		/// Reads the amounts strictly in the phone's language as the user types them, and says what is wrong with them.
		/// </summary>
		/// <param name="Args">Which property changed.</param>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			switch (Args.PropertyName)
			{
				case nameof(this.Message):
				case nameof(this.EncryptMessage):
					// A code made earlier asks for what the fields said then, so it goes when they change.
					this.RemoveQrCode();
					break;

				case nameof(this.AmountText):
					this.RemoveQrCode();
					AmountCheck Check = AmountEntry.Check(this.AmountText, LocalizationManager.Current.CurrentCulture, null, this.maxDecimals);

					if (Check.IsValid)
					{
						this.Amount = Check.Amount;
						this.AmountOk = true;
					}
					else
						this.AmountOk = false;

					this.AmountProblemText = WalletTexts.AmountProblem(Check.Status, this.maxDecimals, LocalizationManager.Current.CurrentCulture);
					break;

				case nameof(this.AmountExtraText):
					this.RemoveQrCode();

					// The extra amount may be left out, or be zero.
					AmountCheck ExtraCheck = AmountEntry.Check(this.AmountExtraText, LocalizationManager.Current.CurrentCulture, null, this.maxDecimals);
					bool ExtraIsZero = ExtraCheck.Status == AmountStatus.NotPositive && ExtraCheck.Amount == 0;

					if (ExtraCheck.Status == AmountStatus.Empty)
					{
						this.AmountExtra = null;
						this.AmountExtraOk = true;
					}
					else if (ExtraCheck.IsValid || ExtraIsZero)
					{
						this.AmountExtra = ExtraCheck.Amount;
						this.AmountExtraOk = true;
					}
					else
						this.AmountExtraOk = false;

					this.AmountExtraProblemText = ExtraIsZero ? null :
						WalletTexts.AmountProblem(ExtraCheck.Status, this.maxDecimals, LocalizationManager.Current.CurrentCulture);
					break;
			}
		}

		/// <summary>
		/// Gives the calculator an amount field's amount in the form it reads, and other properties as they are.
		/// </summary>
		/// <param name="PropertyName">Name of property.</param>
		/// <returns>Property value.</returns>
		public override object? GetValue(string PropertyName)
		{
			return PropertyName switch
			{
				nameof(this.AmountText) => AmountEntry.ForCalculator(this.AmountText, LocalizationManager.Current.CurrentCulture),
				nameof(this.AmountExtraText) => AmountEntry.ForCalculator(this.AmountExtraText, LocalizationManager.Current.CurrentCulture),
				_ => base.GetValue(PropertyName)
			};
		}

		/// <summary>
		/// Puts the calculator's result in an amount field, written in the phone's language, and sets other properties as
		/// they are.
		/// </summary>
		/// <param name="PropertyName">Name of property.</param>
		/// <param name="Value">The value.</param>
		public override void SetValue(string PropertyName, object? Value)
		{
			switch (PropertyName)
			{
				case nameof(this.AmountText):
				case nameof(this.AmountExtraText):
					base.SetValue(PropertyName, AmountEntry.FromCalculator(Value?.ToString(), LocalizationManager.Current.CurrentCulture));
					break;

				default:
					base.SetValue(PropertyName, Value);
					break;
			}
		}

		/// <summary>
		/// AmountExtra of eDaler to process
		/// </summary>
		[ObservableProperty]
		private decimal? amountExtra;

		/// <summary>
		/// If <see cref="AmountExtra"/> is OK.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(GenerateQrCodeCommand))]
		private bool amountExtraOk;

		/// <summary>
		/// <see cref="AmountExtra"/> as text.
		/// </summary>
		[ObservableProperty]
		private string? amountExtraText;

		/// <summary>
		/// Currency of <see cref="Amount"/>.
		/// </summary>
		[ObservableProperty]
		private string? currency;

		/// <summary>
		/// Message to embed in payment.
		/// </summary>
		[ObservableProperty]
		private string? message;

		/// <summary>
		/// If <see cref="Message"/> should be encrypted in payment.
		/// </summary>
		[ObservableProperty]
		private bool encryptMessage;

		public bool IsMerchant => ServiceRef.TagProfile?.IsMerchant ?? false;

		#endregion

		/// <summary>
		/// If the code can be made: only when both amounts in the fields are valid, so the code never asks for an amount
		/// that differs from what the fields show.
		/// </summary>
		private bool CanGenerateQrCode => this.AmountOk && this.AmountExtraOk;

		/// <summary>
		/// The command to bind to for generating a QR code
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanGenerateQrCode))]
		private Task GenerateQrCode()
		{
			string Uri;

			if (this.EncryptMessage && ServiceRef.TagProfile.LegalIdentity is not null)
			{
				Uri = ServiceRef.XmppService.CreateIncompleteEDalerPayMeUri(ServiceRef.TagProfile.LegalIdentity, this.Amount, this.AmountExtra,
					this.Currency ?? string.Empty, this.Message ?? string.Empty);
			}
			else
			{
				Uri = ServiceRef.XmppService.CreateIncompleteEDalerPayMeUri(ServiceRef.XmppService.BareJid, this.Amount, this.AmountExtra,
					this.Currency ?? string.Empty, this.Message ?? string.Empty);
			}

			MainThread.BeginInvokeOnMainThread(async () =>
			{
				this.GenerateQrCode(Uri);

				await this.page.ShowQrCode();

				this.HasQrCode = true;
			});

			return Task.CompletedTask;
		}

		/// <summary>
		/// The command to bind to for sharing the QR code with a contact
		/// </summary>
		[RelayCommand]
		private async Task ShareContact()
		{
			try
			{
				TaskCompletionSource<ContactInfoModel?> Selected = new();
				ContactListNavigationArgs ContactListArgs = new(ServiceRef.Localizer[nameof(AppResources.ContactPickRequestCreditsTitle)], Selected)
				{
					Subtitle = ServiceRef.Localizer[nameof(AppResources.ContactPickRequestCreditsSubtitle)],
					CanScanQrCode = true
				};

				await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), ContactListArgs, BackMethod.Pop);

				ContactInfoModel? Contact = await Selected.Task;
				if (Contact is null)
					return;

				if (string.IsNullOrEmpty(Contact.BareJid))
				{
					await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletRequestNotSharedTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertWalletContactNoAddressBody)]);
					return;
				}

				StringBuilder Markdown = new();

				Markdown.Append("![");
				Markdown.Append(ServiceRef.Localizer[nameof(AppResources.RequestPayment)]);
				Markdown.Append("](");
				Markdown.Append(this.QrCodeUri);
				Markdown.Append(')');

				await ChatSender.SendAsync(Contact.BareJid, Markdown.ToString());

				if (Contact.Contact is not null)
				{
					await Task.Delay(100);  // Otherwise, page doesn't show properly. (Underlying timing issue. TODO: Find better solution.)

					ChatNavigationArgs ChatArgs = new(Contact.Contact);
					await ServiceRef.NavigationService.GoToAsync(nameof(ChatPage), ChatArgs, BackMethod.Inherited, Contact.BareJid);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletRequestNotSharedTitle)]);
			}
		}

		/// <summary>
		/// The command to bind to for sharing the QR code with external applications
		/// </summary>
		[RelayCommand]
		private async Task ShareExternal()
		{
			if (this.QrCodeBin is null)
				return;

			try
			{
				string? Message = this.Message;
				if (string.IsNullOrEmpty(Message))
					Message = ServiceRef.Localizer[nameof(AppResources.RequestPaymentMessage)];

				ServiceRef.PlatformSpecific.ShareImage(this.QrCodeBin, string.Format(LocalizationManager.Current.CurrentCulture, Message, this.Amount, this.Currency),
					ServiceRef.Localizer[nameof(AppResources.Share)], "RequestPayment.png");
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletRequestNotSharedTitle)]);
			}
		}

		/// <summary>
		/// Opens the calculator for calculating the value of a numerical property.
		/// </summary>
		/// <param name="Parameter">Property to calculate</param>
		[RelayCommand]
		public async Task OpenCalculator(object Parameter)
		{
			try
			{
				switch (Parameter?.ToString())
				{
					case "AmountText":
						CalculatorNavigationArgs AmountArgs = new(this, nameof(this.AmountText));

						await ServiceRef.NavigationService.GoToAsync(nameof(CalculatorPage), AmountArgs, BackMethod.Pop);
						break;

					case "AmountExtraText":
						CalculatorNavigationArgs ExtraArgs = new(this, nameof(this.AmountExtraText));

						await ServiceRef.NavigationService.GoToAsync(nameof(CalculatorPage), ExtraArgs, BackMethod.Pop);
						break;
				}
			}
			catch (Exception Ex)
			{
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCalculatorNotOpenedTitle)]);
			}
		}

		#region ILinkableView

		/// <summary>
		/// Title of the current view
		/// </summary>
		public override Task<string> Title => Task.FromResult<string>(ServiceRef.Localizer[nameof(AppResources.RequestPayment)]);

		#endregion


	}
}
