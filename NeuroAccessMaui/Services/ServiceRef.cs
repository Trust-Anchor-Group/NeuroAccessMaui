using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.AppPermissions;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Cache.AttachmentCache;
using NeuroAccessMaui.Services.Cache.InternetCache;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Crypto;
using NeuroAccessMaui.Services.EventLog;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Intents;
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
using NeuroAccessMaui.Services.Xml;
using NeuroAccessMaui.Services.Xmpp;

namespace NeuroAccessMaui.Services
{
	/// <summary>
	/// Provides access to the singletons registered with the process service provider.
	/// </summary>
	public static class ServiceRef
	{
		/// <summary>
		/// The service provider for the app.
		/// This is set before the app is started, and will be used to resolve services
		/// </summary>
		public static IServiceProvider Provider { get; private set; } = null!;

		private static IReportingStringLocalizer? localizer;
		private static IPlatformSpecific? platformSpecific;
		private static IXmlSchemaValidationService? xmlSchemaValidationService;

		/// <summary>Retains the process service provider across application UI recreation.</summary>
		/// <param name="provider">The process service provider.</param>
		public static void Initialize(IServiceProvider provider)
		{
			ArgumentNullException.ThrowIfNull(provider);
			Provider ??= provider;
		}

		/// <summary>
		/// Popup service for presenting application popups.
		/// </summary>
		public static IPopupService PopupService => Provider.GetRequiredService<IPopupService>();

		/// <summary>
		/// Shows the app's own alerts: questions, confirms, errors, notices and prompts, in a sheet above the page and any open
		/// sheet.
		/// </summary>
		public static IAlertService AlertService => Provider.GetRequiredService<IAlertService>();

		/// <summary>
		/// Toast service for transient notifications.
		/// </summary>
		public static IToastService ToastService => Provider.GetRequiredService<IToastService>();

		/// <summary>
		/// Provides the current keyboard inset state.
		/// </summary>
		public static IKeyboardInsetsService KeyboardInsetsService => Provider.GetRequiredService<IKeyboardInsetsService>();

		/// <summary>
		/// The navigation service for navigating between pages.
		/// </summary>
		public static INavigationService NavigationService => Provider.GetRequiredService<INavigationService>();

		/// <summary>
		/// The XMPP service for XMPP communication.
		/// </summary>
		public static IXmppService XmppService => Provider.GetRequiredService<IXmppService>();

		/// <summary>
		/// TAG Profile service.
		/// </summary>
		public static ITagProfile TagProfile => Provider.GetRequiredService<ITagProfile>();

		/// <summary>
		/// Log service.
		/// </summary>
		public static ILogService LogService => Provider.GetRequiredService<ILogService>();

		/// <summary>
		/// Network service.
		/// </summary>
		public static INetworkService NetworkService => Provider.GetRequiredService<INetworkService>();

		/// <summary>
		/// Contract orchestrator service.
		/// </summary>
		public static IContractOrchestratorService ContractOrchestratorService => Provider.GetRequiredService<IContractOrchestratorService>();

		/// <summary>
		/// Contract store, the only writer of stored contracts.
		/// </summary>
		public static IContractStore ContractStore => Provider.GetRequiredService<IContractStore>();

		/// <summary>
		/// Contract sync service, which reads contracts from the server and stores them.
		/// </summary>
		public static IContractSyncService ContractSyncService => Provider.GetRequiredService<IContractSyncService>();

		/// <summary>
		/// Thing Registry orchestrator service.
		/// </summary>
		public static IThingRegistryOrchestratorService ThingRegistryOrchestratorService => Provider.GetRequiredService<IThingRegistryOrchestratorService>();

		/// <summary>
		/// Neuro Wallet orchestrator service.
		/// </summary>
		public static INeuroWalletOrchestratorService NeuroWalletOrchestratorService => Provider.GetRequiredService<INeuroWalletOrchestratorService>();

		/// <summary>
		/// Counts unread notifications per token.
		/// </summary>
		public static ITokenUnreadTracker TokenUnreadTracker => Provider.GetRequiredService<ITokenUnreadTracker>();

		/// <summary>
		/// Remembers token names for notifications.
		/// </summary>
		public static TokenNameCache TokenNameCache => Provider.GetRequiredService<TokenNameCache>();

		/// <summary>
		/// Finds the contract templates for token actions, and prepares contracts from them.
		/// </summary>
		public static ITokenTemplateService TokenTemplateService => Provider.GetRequiredService<ITokenTemplateService>();

		/// <summary>
		/// Identity application gate service.
		/// </summary>
		public static IIdentityApplicationGateService IdentityApplicationGateService => Provider.GetRequiredService<IIdentityApplicationGateService>();

		/// <summary>
		/// AttachmentCache service.
		/// </summary>
		public static IAttachmentCacheService AttachmentCacheService => Provider.GetRequiredService<IAttachmentCacheService>();

		/// <summary>
		/// Crypto service.
		/// </summary>
		public static ICryptoService CryptoService => Provider.GetRequiredService<ICryptoService>();

		/// <summary>
		/// Settings service.
		/// </summary>
		public static ISettingsService SettingsService => Provider.GetRequiredService<ISettingsService>();

		/// <summary>
		/// Storage service.
		/// </summary>
		public static IStorageService StorageService => Provider.GetRequiredService<IStorageService>();

		/// <summary>
		/// Near-Field Communication (NFC) service.
		/// </summary>
		public static INfcService NfcService => Provider.GetRequiredService<INfcService>();

		/// <summary>
		/// Service for managing notifications for the user.
		/// </summary>
		public static INotificationService NotificationService => Provider.GetRequiredService<INotificationService>();

		/// <summary>
		/// Service for managing push notifications from the network.
		/// </summary>
		public static IPushNotificationService PushNotificationService => Provider.GetRequiredService<IPushNotificationService>();

		/// <summary>
		/// Permission Service
		/// </summary>
		public static IPermissionService PermissionService => Provider.GetRequiredService<IPermissionService>();

		/// <summary>
		/// Localization service
		/// </summary>
		public static IReportingStringLocalizer Localizer =>
			localizer ??= new ReportingStringLocalizer(LocalizationManager.GetStringLocalizer<AppResources>());

		/// <summary>
		/// Native device features for the current platform.
		/// </summary>
		public static IPlatformSpecific PlatformSpecific =>
			platformSpecific ??= ServiceHelper.GetService<IPlatformSpecific>();

		/// <summary>Queues platform intents until the app is ready.</summary>
		public static IIntentService IntentService => Provider.GetRequiredService<IIntentService>();

		/// <summary>Caches downloaded resources.</summary>
		public static IInternetCacheService InternetCacheService => Provider.GetRequiredService<IInternetCacheService>();

		/// <summary>Applies the selected theme and provider branding.</summary>
		public static IThemeService ThemeService => Provider.GetRequiredService<IThemeService>();

		/// <summary>Manages identity verification applications and their progress.</summary>
		public static IKycService KycService => Provider.GetRequiredService<IKycService>();

		/// <summary>
		/// XML schema validation service.
		/// </summary>
		public static IXmlSchemaValidationService XmlSchemaValidationService =>
			xmlSchemaValidationService ??= ServiceHelper.GetService<IXmlSchemaValidationService>();

		/// <summary>
		/// Authentication service.
		/// </summary>
		/// <remarks>If the application does not use authentication, this service will throw exceptions when accessed.</remarks>
		public static IAuthenticationService AuthenticationService => Provider.GetRequiredService<IAuthenticationService>();
	}
}
