using System;
using System.Diagnostics;
using System.Dynamic;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using NeuroAccessMaui;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.AppPermissions;
using NeuroAccessMaui.Services.Cache.AttachmentCache;
using NeuroAccessMaui.Services.Cache.InternetCache;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Crypto;
using NeuroAccessMaui.Services.EventLog;
using NeuroAccessMaui.Services.Intents;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Network;
using NeuroAccessMaui.Services.Nfc;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Push;
using NeuroAccessMaui.Services.Settings;
using NeuroAccessMaui.Services.Storage;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.Services.Theme;
using NeuroAccessMaui.Services.ThingRegistries;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Popups;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.Services.Wallet;
using NeuroAccessMaui.Services.Wallet.Tokens;
using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.Services.Xml;
using ZXing;
using NeuroAccessMaui.Services.Authentication;

namespace NeuroAccessMaui.Services
{
	/// <summary>
	/// Base class that references services in the app.
	/// </summary>
	public static class ServiceRef
	{
		/// <summary>
		/// The service provider for the app.
		/// This is set before the app is started, and will be used to resolve services
		/// </summary>
		public static IServiceProvider Provider { get; private set; } = null!;

		private static IXmppService? xmppService;
		private static IUiService? uiService;
		private static INavigationService? navigationService;
		private static ITagProfile? tagProfile;
		private static ILogService? logService;
		private static INetworkService? networkService;
		private static IContractOrchestratorService? contractOrchestratorService;
		private static IContractStore? contractStore;
		private static IContractSyncService? contractSyncService;
		private static IThingRegistryOrchestratorService? thingRegistryOrchestratorService;
		private static INeuroWalletOrchestratorService? neuroWalletOrchestratorService;
		private static ITokenUnreadTracker? tokenUnreadTracker;
		private static TokenNameCache? tokenNameCache;
		private static ITokenTemplateService? tokenTemplateService;
		private static IIdentityApplicationGateService? identityApplicationGateService;
		private static IAttachmentCacheService? attachmentCacheService;
		private static ICryptoService? cryptoService;
		private static ISettingsService? settingsService;
		private static IStorageService? storageService;
		private static INfcService? nfcService;
		private static INotificationService? notificationService;
		private static IPushNotificationService? pushNotificationService;
		private static IReportingStringLocalizer? localizer;
		private static IPlatformSpecific? platformSpecific;
		private static IBarcodeReader? barcodeReader;
		private static IPermissionService? permissionService;
		private static IIntentService? intentService;
		private static IInternetCacheService? internetCacheService;
		private static IThemeService? themeService;
		private static IKycService? kycService;
		private static IXmlSchemaValidationService? xmlSchemaValidationService;
		private static IPopupService? popupService;
		private static IToastService? toastService;
		private static IAlertService? alertService;
		private static IKeyboardInsetsService? keyboardInsetsService;

		private static IAuthenticationService? authenticationService;

		/// <summary>Retains the process service provider across application UI recreation.</summary>
		/// <param name="provider">The process service provider.</param>
		public static void Initialize(IServiceProvider provider)
		{
			ArgumentNullException.ThrowIfNull(provider);
			Provider ??= provider;
		}

		/// <summary>
		/// Service serializing and managing UI-related tasks.
		/// </summary>
		public static IUiService UiService
		{
			get
			{
				uiService ??= Provider.GetRequiredService<IUiService>();
				return uiService;
			}
		}

		/// <summary>
		/// Popup service for presenting application popups.
		/// </summary>
		public static IPopupService PopupService
		{
			get
			{
				popupService ??= Provider.GetRequiredService<IPopupService>();
				return popupService;
			}
		}

		/// <summary>
		/// Shows the app's own alerts: questions, confirms, errors, notices and prompts, in a sheet above the page and any open
		/// sheet.
		/// </summary>
		public static IAlertService AlertService
		{
			get
			{
				alertService ??= Provider.GetRequiredService<IAlertService>();
				return alertService;
			}
		}

		/// <summary>
		/// Toast service for transient notifications.
		/// </summary>
		public static IToastService ToastService
		{
			get
			{
				toastService ??= Provider.GetRequiredService<IToastService>();
				return toastService;
			}
		}

		/// <summary>
		/// Provides the current keyboard inset state.
		/// </summary>
		public static IKeyboardInsetsService KeyboardInsetsService
		{
			get
			{
				keyboardInsetsService ??= Provider.GetRequiredService<IKeyboardInsetsService>();
				return keyboardInsetsService;
			}
		}

		/// <summary>
		/// The navigation service for navigating between pages.
		/// </summary>
		public static INavigationService NavigationService
		{
			get
			{
				navigationService ??= Provider.GetRequiredService<INavigationService>();
				return navigationService;
			}
		}

		/// <summary>
		/// The XMPP service for XMPP communication.
		/// </summary>
		public static IXmppService XmppService
		{
			get
			{
				xmppService ??= Provider.GetRequiredService<IXmppService>();
				return xmppService;
			}
		}

		/// <summary>
		/// TAG Profile service.
		/// </summary>
		public static ITagProfile TagProfile
		{
			get
			{
				tagProfile ??= Provider.GetRequiredService<ITagProfile>();
				return tagProfile;
			}
		}

		/// <summary>
		/// Log service.
		/// </summary>
		public static ILogService LogService
		{
			get
			{
				logService ??= Provider.GetRequiredService<ILogService>();
				return logService;
			}
		}

		/// <summary>
		/// Network service.
		/// </summary>
		public static INetworkService NetworkService
		{
			get
			{
				networkService ??= Provider.GetRequiredService<INetworkService>();
				return networkService;
			}
		}

		/// <summary>
		/// Contract orchestrator service.
		/// </summary>
		public static IContractOrchestratorService ContractOrchestratorService
		{
			get
			{
				contractOrchestratorService ??= Provider.GetRequiredService<IContractOrchestratorService>();
				return contractOrchestratorService;
			}
		}

		/// <summary>
		/// Contract store, the only writer of stored contracts.
		/// </summary>
		public static IContractStore ContractStore
		{
			get
			{
				contractStore ??= Provider.GetRequiredService<IContractStore>();
				return contractStore;
			}
		}

		/// <summary>
		/// Contract sync service, which reads contracts from the server and stores them.
		/// </summary>
		public static IContractSyncService ContractSyncService
		{
			get
			{
				contractSyncService ??= Provider.GetRequiredService<IContractSyncService>();
				return contractSyncService;
			}
		}

		/// <summary>
		/// Thing Registry orchestrator service.
		/// </summary>
		public static IThingRegistryOrchestratorService ThingRegistryOrchestratorService
		{
			get
			{
				thingRegistryOrchestratorService ??= Provider.GetRequiredService<IThingRegistryOrchestratorService>();
				return thingRegistryOrchestratorService;
			}
		}

		/// <summary>
		/// Neuro Wallet orchestrator service.
		/// </summary>
		public static INeuroWalletOrchestratorService NeuroWalletOrchestratorService
		{
			get
			{
				neuroWalletOrchestratorService ??= Provider.GetRequiredService<INeuroWalletOrchestratorService>();
				return neuroWalletOrchestratorService;
			}
		}

		/// <summary>
		/// Counts unread notifications per token.
		/// </summary>
		public static ITokenUnreadTracker TokenUnreadTracker
		{
			get
			{
				tokenUnreadTracker ??= Provider.GetRequiredService<ITokenUnreadTracker>();
				return tokenUnreadTracker;
			}
		}

		/// <summary>
		/// Remembers token names for notifications.
		/// </summary>
		public static TokenNameCache TokenNameCache
		{
			get
			{
				tokenNameCache ??= Provider.GetRequiredService<TokenNameCache>();
				return tokenNameCache;
			}
		}

		/// <summary>
		/// Finds the contract templates for token actions, and prepares contracts from them.
		/// </summary>
		public static ITokenTemplateService TokenTemplateService
		{
			get
			{
				tokenTemplateService ??= Provider.GetRequiredService<ITokenTemplateService>();
				return tokenTemplateService;
			}
		}

		/// <summary>
		/// Identity application gate service.
		/// </summary>
		public static IIdentityApplicationGateService IdentityApplicationGateService
		{
			get
			{
				identityApplicationGateService ??= Provider.GetRequiredService<IIdentityApplicationGateService>();
				return identityApplicationGateService;
			}
		}

		/// <summary>
		/// AttachmentCache service.
		/// </summary>
		public static IAttachmentCacheService AttachmentCacheService
		{
			get
			{
				attachmentCacheService ??= Provider.GetRequiredService<IAttachmentCacheService>();
				return attachmentCacheService;
			}
		}

		/// <summary>
		/// Crypto service.
		/// </summary>
		public static ICryptoService CryptoService
		{
			get
			{
				cryptoService ??= Provider.GetRequiredService<ICryptoService>();
				return cryptoService;
			}
		}

		/// <summary>
		/// Settings service.
		/// </summary>
		public static ISettingsService SettingsService
		{
			get
			{
				settingsService ??= Provider.GetRequiredService<ISettingsService>();
				return settingsService;
			}
		}

		/// <summary>
		/// Storage service.
		/// </summary>
		public static IStorageService StorageService
		{
			get
			{
				storageService ??= Provider.GetRequiredService<IStorageService>();
				return storageService;
			}
		}

		/// <summary>
		/// Near-Field Communication (NFC) service.
		/// </summary>
		public static INfcService NfcService
		{
			get
			{
				nfcService ??= Provider.GetRequiredService<INfcService>();
				return nfcService;
			}
		}

		/// <summary>
		/// Service for managing notifications for the user.
		/// </summary>
		public static INotificationService NotificationService
		{
			get
			{
				notificationService ??= Provider.GetRequiredService<INotificationService>();
				return notificationService;
			}
		}

		/// <summary>
		/// Service for managing push notifications from the network.
		/// </summary>
		public static IPushNotificationService PushNotificationService
		{
			get
			{
				pushNotificationService ??= Provider.GetRequiredService<IPushNotificationService>();
				return pushNotificationService;
			}
		}

		/// <summary>
		/// Permission Service
		/// </summary>
		public static IPermissionService PermissionService
		{
			get
			{
				permissionService ??= Provider.GetRequiredService<IPermissionService>();
				return permissionService;
			}
		}

		/// <summary>
		/// Localization service
		/// </summary>
		public static IReportingStringLocalizer Localizer
		{
			get
			{
				localizer ??= new ReportingStringLocalizer(LocalizationManager.GetStringLocalizer<AppResources>());
				return localizer;
			}
		}


		/// <summary>
		/// Localization service
		/// </summary>
		public static IPlatformSpecific PlatformSpecific
		{
			get
			{
				platformSpecific ??= ServiceHelper.GetService<IPlatformSpecific>();
				return platformSpecific;
			}
		}


		/// <summary>
		/// Localization service
		/// </summary>
		public static IBarcodeReader BarcodeReader
		{
			get
			{
				barcodeReader ??= ServiceHelper.GetService<IBarcodeReader>();
				return barcodeReader;
			}
		}

		public static IIntentService IntentService
		{
			get
			{
				intentService ??= Provider.GetRequiredService<IIntentService>();
				return intentService;
			}
		}

		public static IInternetCacheService InternetCacheService
		{
			get
			{
				internetCacheService ??= Provider.GetRequiredService<IInternetCacheService>();
				return internetCacheService;
			}
		}

		public static IThemeService ThemeService
		{
			get
			{
				themeService ??= Provider.GetRequiredService<IThemeService>();
				return themeService;
			}
		}

		public static IKycService KycService
		{
			get
			{
				kycService ??= Provider.GetRequiredService<IKycService>();
				return kycService;
			}
		}

		/// <summary>
		/// XML schema validation service.
		/// </summary>
		public static IXmlSchemaValidationService XmlSchemaValidationService
		{
			get
			{
				xmlSchemaValidationService ??= ServiceHelper.GetService<IXmlSchemaValidationService>();
				return xmlSchemaValidationService;
			}
		}

		/// <summary>
		/// Authentication service.
		/// </summary>
		/// <remarks>If the application does not use authentication, this service will throw exceptions when accessed.</remarks>
		public static IAuthenticationService AuthenticationService
		{

			get
			{
				authenticationService ??= Provider.GetRequiredService<IAuthenticationService>();
				return authenticationService;
			}
		}
	}
}
