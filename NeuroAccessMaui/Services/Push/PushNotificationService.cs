using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Xmpp;
using Waher.Events;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Push;
using Waher.Runtime.Inventory;
using Waher.Runtime.Settings;

namespace NeuroAccessMaui.Services.Push
{
	/// <summary>
	/// Reports the phone's push token to the broker and registers the rules the broker uses to turn messages into pushes.
	/// </summary>
	/// <remarks>
	/// The check runs when the service is loaded, when the app comes to the foreground, each time the connection to the broker
	/// is made, when Firebase gives a new token and when the app's language changes. It does nothing unless the app is
	/// connected to a broker that supports push. Checks run one at a time.
	/// </remarks>
	public class PushNotificationService : LoadableService, IPushNotificationService, IDisposable
	{
		private readonly IPushTransport pushTransport;
		private readonly IPushTokenRegistrar tokenRegistrar;
		private readonly IXmppService xmppService;
		private readonly Dictionary<PushMessagingService, string> tokens = [];
		private readonly SemaphoreSlim initializationSemaphore = new SemaphoreSlim(1, 1);
		private readonly SemaphoreSlim verificationSemaphore = new SemaphoreSlim(1, 1);
		private volatile bool isInitialized;
		private string? reportedToken;
		private bool disposed;

		/// <summary>
		/// Push notification service
		/// </summary>
		/// <param name="PushTransport">Transport adapter.</param>
		/// <param name="TokenRegistrar">Token registrar handling broker updates.</param>
		/// <param name="XmppService">The process XMPP service used for optional token registration.</param>
		public PushNotificationService(IPushTransport PushTransport, IPushTokenRegistrar TokenRegistrar, IXmppService XmppService)
		{
			this.pushTransport = PushTransport;
			this.tokenRegistrar = TokenRegistrar;
			this.xmppService = XmppService;
		}

		/// <summary>
		/// Releases the synchronization resources owned by the service.
		/// </summary>
		/// <remarks>
		/// Unload the service and complete all outstanding operations before disposal.
		/// </remarks>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Releases resources owned by the service.
		/// </summary>
		/// <param name="Disposing">Whether managed resources should be released.</param>
		protected virtual void Dispose(bool Disposing)
		{
			if (this.disposed)
				return;

			if (Disposing)
			{
				this.Unsubscribe();
				this.initializationSemaphore.Dispose();
				this.verificationSemaphore.Dispose();
			}

			this.disposed = true;
		}

		/// <summary>
		/// Loads the specified service.
		/// </summary>
		/// <param name="IsResuming">Set to <c>true</c> when app is resuming.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		public override async Task Load(bool IsResuming, CancellationToken CancellationToken)
		{
			await this.initializationSemaphore.WaitAsync(CancellationToken);
			try
			{
				if (this.isInitialized)
					return;
				this.Subscribe();
				await this.pushTransport.InitializeAsync(CancellationToken);
				this.isInitialized = true;
				this.IsLoaded = true;
				this.ScheduleTokenVerification();
			}
			catch (Exception Ex)
			{
				this.Unsubscribe();
				try { await this.pushTransport.UnloadAsync(); }
				catch (Exception CleanupError) { Ex.Data["PushCleanupFailure"] = CleanupError; }
				throw;
			}
			finally { this.initializationSemaphore.Release(); }
		}

		/// <inheritdoc/>
		public override async Task Unload()
		{
			await this.initializationSemaphore.WaitAsync();
			try
			{
				this.isInitialized = false;
				this.Unsubscribe();

				// A check that runs finishes first. Checks waiting for it see that the service is unloaded and do nothing.
				await this.verificationSemaphore.WaitAsync();
				this.verificationSemaphore.Release();

				await this.pushTransport.UnloadAsync();
				this.IsLoaded = false;
			}
			finally { this.initializationSemaphore.Release(); }
		}

		/// <summary>
		/// Subscribes to the events that start a check.
		/// </summary>
		private void Subscribe()
		{
			App.AppActivated += this.App_AppActivated;
			this.pushTransport.TokenChanged += this.PushTransport_TokenChanged;
			this.xmppService.ConnectionStateChanged += this.XmppService_ConnectionStateChanged;
			LocalizationManager.CurrentCultureChanged += this.LocalizationManager_CurrentCultureChanged;
		}

		/// <summary>
		/// Unsubscribes from the events that start a check.
		/// </summary>
		private void Unsubscribe()
		{
			App.AppActivated -= this.App_AppActivated;
			this.pushTransport.TokenChanged -= this.PushTransport_TokenChanged;
			this.xmppService.ConnectionStateChanged -= this.XmppService_ConnectionStateChanged;
			LocalizationManager.CurrentCultureChanged -= this.LocalizationManager_CurrentCultureChanged;
		}

		/// <summary>
		/// New token received from push notification back-end.
		/// </summary>
		/// <param name="TokenInformation">Token information</param>
		public async Task NewToken(TokenInformation TokenInformation)
		{
			if (!string.IsNullOrEmpty(TokenInformation.Token))
			{
				lock (this.tokens)
				{
					this.tokens[TokenInformation.Service] = TokenInformation.Token;
				}

				await this.xmppService.NewPushNotificationToken(TokenInformation);
				await this.OnNewToken.Raise(this, new TokenEventArgs(TokenInformation.Service, TokenInformation.Token, TokenInformation.ClientType));
			}
		}

		private void App_AppActivated(object? Sender, EventArgs EventArgs)
		{
			this.ScheduleTokenVerification();
		}

		/// <summary>
		/// Starts a check each time the connection to the broker is made, so the token and the rules are up to date as soon
		/// as the broker can take them.
		/// </summary>
		/// <param name="Sender">The XMPP service.</param>
		/// <param name="NewState">The new connection state.</param>
		private Task XmppService_ConnectionStateChanged(object? Sender, XmppState NewState)
		{
			if (NewState == XmppState.Connected)
				this.ScheduleTokenVerification();

			return Task.CompletedTask;
		}

		/// <summary>
		/// Starts a check when the app's language changes, because the rules carry texts in the app's language.
		/// </summary>
		/// <param name="Sender">Not used.</param>
		/// <param name="Culture">The new culture.</param>
		private void LocalizationManager_CurrentCultureChanged(object? Sender, CultureInfo Culture)
		{
			this.ScheduleTokenVerification();
		}

		private async Task PushTransport_TokenChanged(object? Sender, TokenInformation TokenInformation)
		{
			try
			{
				await this.CheckPushNotificationToken(TokenInformation, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Starts a check without waiting for it.
		/// </summary>
		private void ScheduleTokenVerification()
		{
			if (this.isInitialized)
				_ = this.CheckOnMainThreadAsync();
		}

		/// <summary>
		/// Runs a check on the main thread.
		/// </summary>
		/// <remarks>
		/// Getting the token from Firebase asks iOS to register for remote notifications, which UIKit only allows on the main
		/// thread.
		/// </remarks>
		private async Task CheckOnMainThreadAsync()
		{
			try
			{
				await MainThread.InvokeOnMainThreadAsync(() => this.CheckPushNotificationToken(null));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Event raised when a new token is made available.
		/// </summary>
		public event EventHandlerAsync<TokenEventArgs>? OnNewToken;

		/// <summary>
		/// Tries to get a token from a push notification service.
		/// </summary>
		/// <param name="Source">Source of token</param>
		/// <param name="Token">Token, if found.</param>
		/// <returns>If a token was found for the corresponding source.</returns>
		public bool TryGetToken(PushMessagingService Source, out string? Token)
		{
			lock (this.tokens)
			{
				return this.tokens.TryGetValue(Source, out Token);
			}
		}

		/// <summary>
		/// Checks if the Push Notification Token is current and registered properly.
		/// </summary>
		/// <remarks>
		/// Does nothing unless the app is connected to a broker that supports push. Reports the token the first time in each
		/// process and whenever the token or the account changed, and registers the rules again when they changed, see
		/// <see cref="RegisterRulesIfChangedAsync"/>.
		/// </remarks>
		/// <param name="TokenInformation">Non null if we got it from the OnNewToken</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		public async Task CheckPushNotificationToken(TokenInformation? TokenInformation, CancellationToken CancellationToken = default)
		{
			await this.verificationSemaphore.WaitAsync(CancellationToken);
			try
			{
				if (!this.isInitialized || !this.xmppService.IsOnline || !this.xmppService.SupportsPushNotification)
					return;

				if (TokenInformation is null || string.IsNullOrEmpty(TokenInformation.Token))
				{
					TokenInformation = await ServiceRef.PlatformSpecific.GetPushNotificationToken();
					if (string.IsNullOrEmpty(TokenInformation.Token))
						return;
				}

				string Account = this.xmppService.BareJid;
				await this.ReportTokenIfNewAsync(Account, TokenInformation, CancellationToken);
				await this.RegisterRulesIfChangedAsync(Account);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally { this.verificationSemaphore.Release(); }
		}

		/// <summary>
		/// Reports the token to the broker, unless this process already reported the same token for the same account.
		/// </summary>
		/// <remarks>
		/// One report in each process costs a single request, and covers a token the broker lost, for example when the
		/// account was used on another phone in between.
		/// </remarks>
		/// <param name="Account">The account's bare JID.</param>
		/// <param name="TokenInformation">The token.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		private async Task ReportTokenIfNewAsync(string Account, TokenInformation TokenInformation, CancellationToken CancellationToken)
		{
			string Reported = Account + "|" + TokenInformation.Token;
			if (string.Equals(Reported, this.reportedToken, StringComparison.Ordinal))
				return;

			if (await this.tokenRegistrar.ReportTokenAsync(TokenInformation, CancellationToken))
				this.reportedToken = Reported;
		}

		/// <summary>
		/// Registers the rules again when the account, the app's version and build, the install, or the rules differ from what
		/// they were at the last registration.
		/// </summary>
		/// <remarks>
		/// The install is part of it because a build installed again over itself, as during development, keeps its version and
		/// build. The rules carry texts in the app's current language, so their hash changes with the language. What was
		/// registered is stored only once every rule was added, so a registration that stops half way is done again at the
		/// next check.
		/// </remarks>
		/// <param name="Account">The account's bare JID.</param>
		private async Task RegisterRulesIfChangedAsync(string Account)
		{
			IReadOnlyList<PushRuleDefinition> Rules = PushRuleDefinitions.Build();
			string Registration = string.Join('|',
				Account,
				AppInfo.VersionString + "." + AppInfo.BuildString,
				GetInstallStamp(),
				PushRuleDefinitions.ComputeHash(Rules));

			string Registered = await RuntimeSettings.GetAsync(Constants.Settings.PushNotificationRegistration, string.Empty);
			if (string.Equals(Registration, Registered, StringComparison.Ordinal))
				return;

			await this.xmppService.ClearPushNotificationRules();

			foreach (PushRuleDefinition Rule in Rules)
			{
				await this.xmppService.AddPushNotificationRule(
					Rule.MessageType,
					Rule.LocalName,
					Rule.Namespace,
					Rule.Channel,
					Rule.MessageVariable,
					Rule.PatternScript,
					Rule.ContentScript);
			}

			await RuntimeSettings.SetAsync(Constants.Settings.PushNotificationRegistration, Registration);
			ServiceRef.LogService.LogInformational("Push rules registered.",
				new KeyValuePair<string, object?>("rules", Rules.Count));
		}

		/// <summary>
		/// Gets a value that changes each time the app is installed or updated, also when the same build is installed again.
		/// </summary>
		/// <returns>On Android, when the package was last installed or updated. On iOS, when the app's executable was written.
		/// Elsewhere, or when it can't be read, an empty string.</returns>
		private static string GetInstallStamp()
		{
			try
			{
#if ANDROID
				global::Android.Content.Context Context = global::Android.App.Application.Context;
				global::Android.Content.PM.PackageManager? Manager = Context.PackageManager;
				string? PackageName = Context.PackageName;
				if (Manager is null || string.IsNullOrEmpty(PackageName))
					return string.Empty;

				global::Android.Content.PM.PackageInfo? Info;
				if (OperatingSystem.IsAndroidVersionAtLeast(33))
					Info = Manager.GetPackageInfo(PackageName, global::Android.Content.PM.PackageManager.PackageInfoFlags.Of(0L));
				else
					Info = Manager.GetPackageInfo(PackageName, (global::Android.Content.PM.PackageInfoFlags)0);

				return Info?.LastUpdateTime.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
#elif IOS
				string? ExecutablePath = Foundation.NSBundle.MainBundle.ExecutablePath;
				if (string.IsNullOrEmpty(ExecutablePath))
					return string.Empty;

				return File.GetLastWriteTimeUtc(ExecutablePath).Ticks.ToString(CultureInfo.InvariantCulture);
#else
				return string.Empty;
#endif
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return string.Empty;
			}
		}
	}
}
