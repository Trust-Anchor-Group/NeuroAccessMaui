//#define DEBUG_XMPP_REMOTE
#define DEBUG_XMPP_LOCAL
//#define DEBUG_LOG_REMOTE
//#define DEBUG_DB_REMOTE
//#define DEBUG_NFC_REMOTE

using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;
using CommunityToolkit.Mvvm.Messaging;
using EDaler;
using EDaler.Events;
using EDaler.Uris;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Chat;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Groups;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.ContactChange;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Notification.Things;
using NeuroAccessMaui.Services.Notification.Xmpp;
using NeuroAccessMaui.Services.Profiles;
using NeuroAccessMaui.Services.Push;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.Services.Wallet;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Kyc;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;
using NeuroAccessMaui.UI.Popups.Xmpp.ReportOrBlock;
using NeuroAccessMaui.UI.Popups.Xmpp.ReportType;
using NeuroAccessMaui.UI.Popups.Xmpp.SubscribeTo;
using NeuroAccessMaui.UI.Popups.Xmpp.SubscriptionRequest;
using NeuroFeatures;
using NeuroFeatures.EventArguments;
using NeuroFeatures.Events;
using Waher.Content;
using Waher.Content.Html;
using Waher.Content.Markdown;
using Waher.Content.Xml;
using Waher.Events;
using Waher.Events.Filter;
using Waher.Events.XMPP;
using Waher.Networking;
using Waher.Networking.Sniffers;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Abuse;
using Waher.Networking.XMPP.Avatar;
using Waher.Networking.XMPP.Concentrator;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Networking.XMPP.Contracts.Search;
using Waher.Networking.XMPP.Control;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.Events;
using Waher.Networking.XMPP.HttpFileUpload;
using Waher.Networking.XMPP.HTTPX;
using Waher.Networking.XMPP.PEP;
using Waher.Networking.XMPP.PEP.Events;
using Waher.Networking.XMPP.Provisioning;
using Waher.Networking.XMPP.Provisioning.Events;
using Waher.Networking.XMPP.Provisioning.SearchOperators;
using Waher.Networking.XMPP.PubSub;
using Waher.Networking.XMPP.PubSub.Events;
using Waher.Networking.XMPP.Push;
using Waher.Networking.XMPP.ResultSetManagement;
using Waher.Networking.XMPP.Sensor;
using Waher.Networking.XMPP.ServiceDiscovery;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Networking.XMPP.StreamErrors;
using Waher.Persistence;
using Waher.Persistence.Filters;
using Waher.Runtime.Inventory;
using Waher.Runtime.Settings;
using Waher.Runtime.Temporary;
using Waher.Script.Constants;
using Waher.Security;
using Waher.Security.JWT;
using Waher.Things;
using Waher.Things.SensorData;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// XMPP Service, maintaining XMPP connections and XMPP Extensions.
	///
	/// Note: By duplicating event handlers on the service, event handlers continue to work, even if app
	/// goes to sleep, and new clients are created when awoken again.
	/// </summary>
	[Singleton]
	internal sealed class XmppService : LoadableService, IXmppService, IDisposableAsync
	{
		//private bool isDisposed;
		private XmppClient? xmppClient;
		private ContractsClient? contractsClient;
		private HttpFileUploadClient? fileUploadClient;
		private ThingRegistryClient? thingRegistryClient;
		private ProvisioningClient? provisioningClient;
		private ControlClient? controlClient;
		private SensorClient? sensorClient;
		private ConcentratorClient? concentratorClient;
		private EDalerClient? eDalerClient;
		private NeuroFeaturesClient? neuroFeaturesClient;
		private PushNotificationClient? pushNotificationClient;
		private AbuseClient? abuseClient;
		private PepClient? pepClient;
		private HttpxClient? httpxClient;
		private PubSubClient? pubSubClient;
		private AvatarClient? avatarClient;
		private Timer? reconnectTimer;
		private Timer? updatePasswordTimer;
		private readonly SemaphoreSlim passwordSemaphore = new(1, 1);
		private DateTime lastPasswordChange = DateTime.MinValue;
		private string? domainName;
		private string? accountName;
		private string? passwordHash;
		private string? passwordHashMethod;
		private bool xmppConnected = false;
		private DateTime connectedSince = DateTime.MaxValue;
		private DateTime xmppLastStateChange = DateTime.MinValue;
		private readonly InMemorySniffer? sniffer = new(250, "Connection In-memory sniffer.");
#if DEBUG
		private readonly XmppRequestCounter requestCounter = new(GetRequestGroup, ReportRequests);
#endif
		private readonly SemaphoreSlim clientSemaphore = new SemaphoreSlim(1, 1);
		private readonly SemaphoreSlim createdContractsSemaphore = new SemaphoreSlim(1, 1);
		private HashSet<string>? createdContractIds;
		private string? createdContractIdsAccount;
		private const int maxCachedTokenDescriptions = 200;
		private readonly Dictionary<string, string> tokenDescriptions = new(StringComparer.OrdinalIgnoreCase);
		private readonly object tokenDescriptionsLock = new();
		private readonly object creationAttributesLock = new();
		private Task<CreationAttributesEventArgs>? creationAttributes;
		private string? creationAttributesSource;
		private CancellationTokenSource? activationCancellation;
		private Task connectionTask = Task.CompletedTask;
		private EventFilter? xmppFilteredEventSink;
		private EventFilter? kycTelemetryEventSink;
		private string? token = null;
		private DateTime tokenCreated = DateTime.MinValue;
		private int tokenValiditySeconds;
		private readonly SemaphoreSlim refusalSemaphore = new(1, 1);
		private ServerRefusal? refusal;
		private bool networkChangedSinceRefusal;
		private string connectDomain = string.Empty;
#if DEBUG_XMPP_REMOTE || DEBUG_LOG_REMOTE || DEBUG_DB_REMOTE || DEBUG_NFC_REMOTE
		private const string debugRecipient = "";     // TODO: Set JID of recipient of debug messages.
#endif
#if DEBUG_XMPP_REMOTE || DEBUG_DB_REMOTE || DEBUG_NFC_REMOTE
		private RemoteSniffer? debugSniffer = null;
#endif
#if DEBUG_LOG_REMOTE
		private EventFilter? debugEventSink = null;
#endif

		#region Creation / Destruction

		public XmppService()
		{
		}

		private async Task CreateXmppClient(bool WaitForConnection = true)
		{
			if (!this.XmppParametersCurrent() || this.XmppStale())
			{
				if (this.xmppClient is not null)
				{
					try { await this.connectionTask; }
					catch (Exception) { } // Remote connection failures were already observed.
					await this.DestroyXmppClient();
				}

				this.domainName = ServiceRef.TagProfile.Domain;
				this.accountName = ServiceRef.TagProfile.Account;
				this.passwordHash = ServiceRef.TagProfile.XmppPasswordHash;
				this.passwordHashMethod = ServiceRef.TagProfile.XmppPasswordHashMethod;

				string? HostName;
				int PortNumber;
				bool IsIpAddress;

				if (ServiceRef.TagProfile.DefaultXmppConnectivity)
				{
					HostName = this.domainName;
					PortNumber = XmppCredentials.DefaultPort;
					IsIpAddress = false;
				}
				else
				{
					(HostName, PortNumber, IsIpAddress) = await ServiceRef.NetworkService.LookupXmppHostnameAndPort(this.domainName!);

					if (HostName == this.domainName && PortNumber == XmppCredentials.DefaultPort)
					{
						ServiceRef.TagProfile.SetDomain(this.domainName, true, ServiceRef.TagProfile.ApiKey ?? string.Empty,
							ServiceRef.TagProfile.ApiSecret ?? string.Empty);
					}
				}

				this.activationCancellation?.Token.ThrowIfCancellationRequested();
				this.xmppLastStateChange = DateTime.Now;
				this.xmppConnected = false;

				Assembly AppAssembly = App.Current!.GetType().Assembly;

				if (string.IsNullOrEmpty(this.passwordHashMethod))
				{
					this.xmppClient = new XmppClient(HostName, PortNumber, this.accountName, this.passwordHash,
						Constants.LanguageCodes.Default, AppAssembly, this.sniffer);
				}
				else
				{
					this.xmppClient = new XmppClient(HostName, PortNumber, this.accountName, this.passwordHash, this.passwordHashMethod,
						Constants.LanguageCodes.Default, AppAssembly, this.sniffer);
				}
#if DEBUG_XMPP_LOCAL
				DebugSniffer LocalSniffer = new(BinaryPresentationMethod.Hexadecimal);
				this.xmppClient.Add(LocalSniffer);
#endif
#if DEBUG
				this.xmppClient.Add(this.requestCounter);
#endif

#if DEBUG_XMPP_REMOTE || DEBUG_LOG_REMOTE || DEBUG_DB_REMOTE
				if (!string.IsNullOrEmpty(debugRecipient))
				{
#endif
#if DEBUG_XMPP_REMOTE || DEBUG_DB_REMOTE || DEBUG_NFC_REMOTE
					this.debugSniffer = new RemoteSniffer(debugRecipient, DateTime.MaxValue, this.xmppClient, this.xmppClient,
						ConcentratorServer.NamespaceConcentratorCurrent);
					this.debugSniffer.DisableMask();
#endif
#if DEBUG_XMPP_REMOTE
					this.xmppClient.Add(this.debugSniffer);
#endif
#if DEBUG_LOG_REMOTE
					if (this.debugEventSink is not null)
					{
						Log.Unregister(this.debugEventSink);
						this.debugEventSink?.Dispose();
						this.debugEventSink = null;
					}

					this.debugEventSink = new EventFilter("Debug Event Filter",
						new XmppEventSink("Debug Event Sink", this.xmppClient, debugRecipient, false),
						EventType.Informational, (Event) =>
						{
							if (this.xmppClient is null || this.xmppClient.State != XmppState.Connected)
								return false;

							return string.IsNullOrEmpty(Event.StackTrace) || !Event.StackTrace.Contains("XmppEventSink");
						});

					Log.Register(this.debugEventSink);
#endif
#if DEBUG_DB_REMOTE
					if (!Ledger.HasProvider)
					{
						XmlFileLedger XmlFileLedger = new(new RemoteLedgerWriter());
						Ledger.Register(XmlFileLedger);

						await XmlFileLedger.Start();

						Ledger.StartListeningToDatabaseEvents();
					}
#endif
#if DEBUG_XMPP_REMOTE || DEBUG_LOG_REMOTE || DEBUG_DB_REMOTE
				}
#endif
				this.xmppClient.DefaultRetryTimeout = 30000;
				this.xmppClient.DefaultNrRetries = 0;
				this.xmppClient.RequestRosterOnStartup = false;
#if DEBUG
				this.xmppClient.TrustServer = IsIpAddress;
#else
				this.xmppClient.TrustServer = false;
#endif
				this.xmppClient.AllowCramMD5 = false;
				this.xmppClient.AllowDigestMD5 = false;
				this.xmppClient.AllowPlain = false;
				this.xmppClient.AllowEncryption = true;
				this.xmppClient.AllowScramSHA1 = true;
				this.xmppClient.AllowScramSHA256 = true;
				this.xmppClient.AllowQuickLogin = true;

				this.xmppClient.RequestRosterOnStartup = true;
				this.xmppClient.OnStateChanged += this.XmppClient_StateChanged;
				this.xmppClient.OnConnectionError += this.XmppClient_ConnectionError;
				this.xmppClient.OnError += this.XmppClient_Error;
				this.xmppClient.OnChatMessage += this.XmppClient_OnChatMessage;
				this.xmppClient.OnNormalMessage += this.XmppClient_OnNormalMessage;
				this.xmppClient.OnPresenceSubscribe += this.XmppClient_OnPresenceSubscribe;
				this.xmppClient.OnPresenceUnsubscribed += this.XmppClient_OnPresenceUnsubscribed;
				this.xmppClient.OnRosterItemAdded += this.XmppClient_OnRosterItemAdded;
				this.xmppClient.OnRosterItemUpdated += this.XmppClient_OnRosterItemUpdated;
				this.xmppClient.OnRosterItemRemoved += this.XmppClient_OnRosterItemRemoved;
				this.xmppClient.OnPresence += this.XmppClient_OnPresence;

				this.xmppClient.RegisterMessageHandler("Delivered", ContractsClient.NamespaceOnboarding, this.TransferIdDelivered, true);
				this.xmppClient.RegisterMessageHandler("received", XmppClient.NamespaceMessageDeliveryReceipts, this.XmppClient_OnReceiptReceived, false);
				this.xmppClient.RegisterFeature(ChatSender.NamespaceChatStates);

				this.xmppFilteredEventSink = new EventFilter("XMPP Event Filter",
					new XmppEventSink("XMPP Event Sink", this.xmppClient, ServiceRef.TagProfile.LogJid, false),
					EventType.Error);
				try
				{
					this.kycTelemetryEventSink = new EventFilter(
						"KYC Telemetry Event Filter",
						new XmppEventSink("KYC Telemetry Event Sink", this.xmppClient, ServiceRef.TagProfile.LogJid, false),
						EventType.Informational,
						(Event) => XmppService.IsKycTelemetryEventId(Event.EventId));
				}
				catch
				{
					this.kycTelemetryEventSink = null;
				}

				// Add extensions before connecting

				this.abuseClient = new AbuseClient(this.xmppClient);
				GroupService.Attach(this.xmppClient);

				if (!string.IsNullOrWhiteSpace(ServiceRef.TagProfile.LegalJid))
				{
					this.contractsClient = new ContractsClient(this.xmppClient, ServiceRef.TagProfile.LegalJid);
					this.RegisterContractsEventHandlers();

					await this.contractsClient.LoadKeys(false);
				}

				if (!string.IsNullOrWhiteSpace(ServiceRef.TagProfile.HttpFileUploadJid) && (ServiceRef.TagProfile.HttpFileUploadMaxSize > 0))
					this.fileUploadClient = new HttpFileUploadClient(this.xmppClient, ServiceRef.TagProfile.HttpFileUploadJid, ServiceRef.TagProfile.HttpFileUploadMaxSize);

				if (!string.IsNullOrWhiteSpace(ServiceRef.TagProfile.RegistryJid))
					this.thingRegistryClient = new ThingRegistryClient(this.xmppClient, ServiceRef.TagProfile.RegistryJid);

				if (!string.IsNullOrWhiteSpace(ServiceRef.TagProfile.ProvisioningJid))
				{
					this.provisioningClient = new ProvisioningClient(this.xmppClient, ServiceRef.TagProfile.ProvisioningJid)
					{
						ManagePresenceSubscriptionRequests = false
					};

					this.provisioningClient.CanControlQuestion += this.ProvisioningClient_CanControlQuestion;
					this.provisioningClient.CanReadQuestion += this.ProvisioningClient_CanReadQuestion;
					this.provisioningClient.IsFriendQuestion += this.ProvisioningClient_IsFriendQuestion;
				}

				if (!string.IsNullOrWhiteSpace(ServiceRef.TagProfile.EDalerJid))
				{
					this.eDalerClient = new EDalerClient(this.xmppClient, this.contractsClient, ServiceRef.TagProfile.EDalerJid);
					this.RegisterEDalerEventHandlers(this.eDalerClient);
				}

				if (!string.IsNullOrWhiteSpace(ServiceRef.TagProfile.NeuroFeaturesJid))
				{
					this.neuroFeaturesClient = new NeuroFeaturesClient(this.xmppClient, this.contractsClient, ServiceRef.TagProfile.NeuroFeaturesJid);
					this.RegisterNeuroFeatureEventHandlers(this.neuroFeaturesClient);
				}

				if (ServiceRef.TagProfile.SupportsPushNotification)
					this.pushNotificationClient = new PushNotificationClient(this.xmppClient);

				this.sensorClient = new SensorClient(this.xmppClient);
				this.controlClient = new ControlClient(this.xmppClient);
				this.concentratorClient = new ConcentratorClient(this.xmppClient);

				if (string.IsNullOrEmpty(ServiceRef.TagProfile.PubSubJid))
					this.pepClient = new PepClient(this.xmppClient);
				else
					this.pepClient = new PepClient(this.xmppClient, ServiceRef.TagProfile.PubSubJid);
				this.ReregisterPepEventHandlers(this.pepClient);

				// Photos: the user's own, shared as chosen, and those other phones share.
				this.avatarClient = new AvatarClient(this.xmppClient, this.pepClient);
				AccountConnection.Attach(this.xmppClient, this.avatarClient);
				PhotoCache.Attach(this.avatarClient);
				ProfileService.Start();
				ContactBackup.Start();

				this.httpxClient = new HttpxClient(this.xmppClient, 8192);
				Types.SetModuleParameter("XMPP", this.xmppClient);      // Makes the XMPP Client the default XMPP client, when resolving HTTP over XMPP requests.

				//if(this.pubSubClient is null && !string.IsNullOrEmpty(ServiceRef.TagProfile.PubSubJid))
				//	this.pubSubClient = new PubSubClient(this.xmppClient, ServiceRef.TagProfile.PubSubJid);

				this.IsLoggedOut = false;
				this.connectDomain = IsIpAddress ? string.Empty : this.domainName ?? string.Empty;

				// After the server said no, the app decides when to try again, so the client doesn't retry on its own.
				await this.ForgetRefusalOfOtherAccountAsync();
				if (this.refusal is not null)
					this.xmppClient.CheckConnection = false;

				this.connectionTask = this.ConnectClientAsync(this.xmppClient, IsIpAddress, WaitForConnection);
				SafeFireAndForget(this.connectionTask);
				if (WaitForConnection)
					await this.connectionTask;
			}
		}

		private async Task ConnectClientAsync(XmppClient Client, bool IsIpAddress, bool WaitForConnection)
		{
			// Each attempt with a turned-off account, or a password the server no longer takes, counts as a failed one, so
			// within a while of the last attempt the client waits for the user to check again.
			if (this.refusal?.CanCheckAgain(DateTime.UtcNow) == false)
			{
				ServiceRef.LogService.LogInformational("The connection waits, since the server refused the account a short while ago.");
				this.RecreateReconnectTimer();
				return;
			}

			await Client.Connect(IsIpAddress ? string.Empty : this.domainName);
			if (this.activationCancellation?.IsCancellationRequested != false)
				return;
			this.RecreateReconnectTimer();
			if (WaitForConnection && !ServiceRef.TagProfile.IsCompleteOrWaitingForValidation())
				await this.WaitForConnectedState(Constants.Timeouts.XmppConnect);
		}

#if DEBUG_DB_REMOTE
		private class RemoteLedgerWriter()
			: TextWriter(CultureInfo.CurrentCulture)
		{
			private readonly StringBuilder sb = new();

			public override Encoding Encoding => Encoding.Unicode;
			public override void Flush() => this.FlushAsync().Wait();
			public override Task FlushAsync(CancellationToken cancellationToken) => this.FlushAsync();

			public override async Task FlushAsync()
			{
				try
				{
					string s = this.sb.ToString();
					string s2 = s.TrimStart();
					if (string.IsNullOrEmpty(s2))
						return;

					if (ServiceRef.XmppService is not XmppService Service)
						return;

					RemoteSniffer? Sniffer = Service.debugSniffer;
					if (Sniffer is null)
						return;

					this.sb.Clear();

					int i = s2.IndexOf('<');
					if (i > 0)
						s2 = s2[i..];

					string[] Rows = s.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

					if (s2.StartsWith("<New", StringComparison.OrdinalIgnoreCase))
					{
						foreach (string Row in Rows)
							await Sniffer.TransmitText(Row);
					}
					else if (s2.StartsWith("<Update", StringComparison.OrdinalIgnoreCase))
					{
						foreach (string Row in Rows)
							await Sniffer.ReceiveText(Row);
					}
					else if (s2.StartsWith("<Delete", StringComparison.OrdinalIgnoreCase))
					{
						foreach (string Row in Rows)
							await Sniffer.Error(Row);
					}
					else if (s2.StartsWith("<Clear", StringComparison.OrdinalIgnoreCase))
					{
						foreach (string Row in Rows)
							await Sniffer.Warning(Row);
					}
					else
					{
						foreach (string Row in Rows)
							await Sniffer.Information(Row);
					}
				}
				catch (Exception)
				{
					// Ignore
				}
			}

			public override void Write(char value) => this.sb.Append(value);
			public override void Write(char[]? buffer) => this.sb.Append(buffer);
			public override void Write(char[] buffer, int index, int count) => this.sb.Append(new string(buffer, index, count));
			public override void Write(ReadOnlySpan<char> buffer) => this.sb.Append(new string(buffer));
			public override void Write(bool value) => this.sb.Append(value);
			public override void Write(int value) => this.sb.Append(value);
			public override void Write(uint value) => this.sb.Append(value);
			public override void Write(long value) => this.sb.Append(value);
			public override void Write(ulong value) => this.sb.Append(value);
			public override void Write(float value) => this.sb.Append(value);
			public override void Write(double value) => this.sb.Append(value);
			public override void Write(decimal value) => this.sb.Append(value);
			public override void Write(string? value) => this.sb.Append(value);
			public override void Write(object? value) => this.sb.Append(value);
			public override void Write(StringBuilder? value) => this.sb.Append(value);
			public override void Write([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, object? arg0) => this.sb.Append(string.Format(this.FormatProvider, format, arg0));
			public override void Write([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, object? arg0, object? arg1) => this.sb.Append(string.Format(this.FormatProvider, format, arg0, arg1));
			public override void Write([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, object? arg0, object? arg1, object? arg2) => this.sb.Append(string.Format(this.FormatProvider, format, arg0, arg1, arg2));
			public override void Write([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params object?[] arg) => this.sb.Append(string.Format(this.FormatProvider, format, arg));
			public override Task WriteAsync(char value) { this.sb.Append(value); return Task.CompletedTask; }
			public override Task WriteAsync(string? value) { this.sb.Append(value); return Task.CompletedTask; }
			public override Task WriteAsync(StringBuilder? value, CancellationToken cancellationToken = default) { this.sb.Append(value); return Task.CompletedTask; }
			public override Task WriteAsync(char[] buffer, int index, int count) { this.sb.Append(new string(buffer, index, count)); return Task.CompletedTask; }
			public override Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) { this.sb.Append(buffer); return Task.CompletedTask; }
			public override void WriteLine() => this.sb.AppendLine(string.Empty);
			public override void WriteLine(char value) => this.sb.AppendLine(value.ToString());
			public override void WriteLine(char[]? buffer) => this.sb.AppendLine(new string(buffer));
			public override void WriteLine(char[] buffer, int index, int count) => this.sb.AppendLine(new string(buffer, index, count));
			public override void WriteLine(ReadOnlySpan<char> buffer) => this.sb.AppendLine(new string(buffer));
			public override void WriteLine(bool value) => this.sb.AppendLine(value.ToString());
			public override void WriteLine(int value) => this.sb.AppendLine(value.ToString(CultureInfo.CurrentCulture));
			public override void WriteLine(uint value) => this.sb.AppendLine(value.ToString(CultureInfo.CurrentCulture));
			public override void WriteLine(long value) => this.sb.AppendLine(value.ToString(CultureInfo.CurrentCulture));
			public override void WriteLine(ulong value) => this.sb.AppendLine(value.ToString(CultureInfo.CurrentCulture));
			public override void WriteLine(float value) => this.sb.AppendLine(value.ToString(CultureInfo.CurrentCulture));
			public override void WriteLine(double value) => this.sb.AppendLine(value.ToString(CultureInfo.CurrentCulture));
			public override void WriteLine(decimal value) => this.sb.AppendLine(value.ToString(CultureInfo.CurrentCulture));
			public override void WriteLine(string? value) => this.sb.AppendLine(value?.ToString());
			public override void WriteLine(StringBuilder? value) => this.sb.AppendLine(value?.ToString());
			public override void WriteLine(object? value) => this.sb.AppendLine(value?.ToString());
			public override void WriteLine([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, object? arg0) => this.sb.AppendLine(string.Format(this.FormatProvider, format, arg0));
			public override void WriteLine([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, object? arg0, object? arg1) => this.sb.AppendLine(string.Format(this.FormatProvider, format, arg0, arg1));
			public override void WriteLine([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, object? arg0, object? arg1, object? arg2) => this.sb.AppendLine(string.Format(this.FormatProvider, format, arg0, arg1, arg2));
			public override void WriteLine([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params object?[] arg) => this.sb.AppendLine(string.Format(this.FormatProvider, format, arg));
			public override Task WriteLineAsync(char value) { this.sb.AppendLine(value.ToString()); return Task.CompletedTask; }
			public override Task WriteLineAsync(string? value) { this.sb.AppendLine(value); return Task.CompletedTask; }
			public override Task WriteLineAsync(StringBuilder? value, CancellationToken cancellationToken = default) { this.sb.AppendLine(value?.ToString()); return Task.CompletedTask; }
			public override Task WriteLineAsync(char[] buffer, int index, int count) { this.sb.AppendLine(new string(buffer, index, count)); return Task.CompletedTask; }
			public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) { this.sb.AppendLine(new string(buffer.Span)); return Task.CompletedTask; }
			public override Task WriteLineAsync() { this.sb.AppendLine(string.Empty); return Task.CompletedTask; }
		}
#endif

		private async Task DestroyXmppClient()
		{
			List<Exception> Errors = new List<Exception>();
			try { this.reconnectTimer?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.reconnectTimer = null;

			try { await this.OnConnectionStateChanged(XmppState.Offline); } catch (Exception Ex) { Errors.Add(Ex); }

			if (this.xmppFilteredEventSink is not null)
			{
				try { ServiceRef.LogService.RemoveListener(this.xmppFilteredEventSink); } catch (Exception Ex) { Errors.Add(Ex); }
				try { await this.xmppFilteredEventSink.SecondarySink.DisposeAsync(); } catch (Exception Ex) { Errors.Add(Ex); }
				try { await this.xmppFilteredEventSink.DisposeAsync(); } catch (Exception Ex) { Errors.Add(Ex); }
				this.xmppFilteredEventSink = null;
			}

			try { await this.DisposeKycTelemetryEventSinkAsync(); } catch (Exception Ex) { Errors.Add(Ex); }

			try { GroupService.Detach(); } catch (Exception Ex) { Errors.Add(Ex); }

			try { this.contractsClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.contractsClient = null;

			try { this.fileUploadClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.fileUploadClient = null;

			try { this.thingRegistryClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.thingRegistryClient = null;

			try { this.provisioningClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.provisioningClient = null;

			try { this.eDalerClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.eDalerClient = null;

			try { this.neuroFeaturesClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.neuroFeaturesClient = null;

			try { this.pushNotificationClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.pushNotificationClient = null;

			try { this.sensorClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.sensorClient = null;

			try { this.controlClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.controlClient = null;

			try { this.concentratorClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.concentratorClient = null;

			try { this.pepClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.pepClient = null;

			try { PhotoCache.Detach(); AccountConnection.Detach(); this.avatarClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.avatarClient = null;

			try { this.httpxClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.httpxClient = null;
			try { this.pubSubClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.pubSubClient = null;
			try { this.abuseClient?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
			this.abuseClient = null;

#if DEBUG_XMPP_REMOTE || DEBUG_DB_REMOTE || DEBUG_NFC_REMOTE
			this.debugSniffer = null;
#endif
#if DEBUG_LOG_REMOTE
			if (this.debugEventSink is not null)
			{
				try { Log.Unregister(this.debugEventSink); } catch (Exception Ex) { Errors.Add(Ex); }
				try { this.debugEventSink?.Dispose(); } catch (Exception Ex) { Errors.Add(Ex); }
				this.debugEventSink = null;
			}
#endif
			if (this.xmppClient is not null)
			{
				try { await this.xmppClient.DisposeAsync(); } catch (Exception Ex) { Errors.Add(Ex); }
				this.xmppClient = null;
			}
			if (Errors.Count > 0)
				throw new AggregateException("XMPP cleanup failed.", Errors);
		}

		private bool XmppStale()
		{
			return this.xmppClient is null ||
				this.xmppClient.State == XmppState.Offline ||
				this.xmppClient.State == XmppState.Error ||
				(this.xmppClient.State != XmppState.Connected && (DateTime.Now - this.xmppLastStateChange).TotalSeconds >= 10);
		}

		public ISniffer[] RemoteSniffers
		{
			get
			{
#if DEBUG_XMPP_REMOTE || DEBUG_DB_REMOTE || DEBUG_NFC_REMOTE
				if (this.debugSniffer is null)
					return [];
				else
					return [this.debugSniffer];

#else
				return [];
#endif
			}
		}

#if DEBUG
		/// <summary>
		/// Names the screen that is shown, so the request counter can group requests by screen.
		/// </summary>
		/// <returns>The name of the page type, or an empty string.</returns>
		private static string GetRequestGroup()
		{
			return ServiceRef.NavigationService.CurrentPage?.GetType().Name ?? string.Empty;
		}

		/// <summary>
		/// Writes the requests sent during a screen or a reconnect to the debug output and the log.
		/// </summary>
		/// <param name="Summary">The summary from the request counter.</param>
		private static void ReportRequests(string Summary)
		{
			System.Diagnostics.Debug.WriteLine(Summary, "XMPP requests");
			ServiceRef.LogService.LogDebug(Summary);
		}
#endif

		private bool XmppParametersCurrent()
		{
			if (this.xmppClient is null)
				return false;

			if (this.domainName != ServiceRef.TagProfile.Domain)
				return false;

			if (this.accountName != ServiceRef.TagProfile.Account)
				return false;

			if (this.passwordHash != ServiceRef.TagProfile.XmppPasswordHash)
				return false;

			if (this.passwordHashMethod != ServiceRef.TagProfile.XmppPasswordHashMethod)
				return false;

			if (this.contractsClient?.ComponentAddress != ServiceRef.TagProfile.LegalJid)
				return false;

			if (this.fileUploadClient?.FileUploadJid != ServiceRef.TagProfile.HttpFileUploadJid)
				return false;

			if (this.thingRegistryClient?.ThingRegistryAddress != ServiceRef.TagProfile.RegistryJid)
				return false;

			if (this.provisioningClient?.ProvisioningServerAddress != ServiceRef.TagProfile.ProvisioningJid)
				return false;

			if (this.eDalerClient?.ComponentAddress != ServiceRef.TagProfile.EDalerJid)
				return false;

			if (this.neuroFeaturesClient?.ComponentAddress != ServiceRef.TagProfile.NeuroFeaturesJid)
				return false;

			if ((this.pushNotificationClient is null) ^ !ServiceRef.TagProfile.SupportsPushNotification)
				return false;

			return true;
		}

		private void RecreateReconnectTimer()
		{
			this.reconnectTimer?.Dispose();
			if (this.activationCancellation?.IsCancellationRequested != false)
				return;
			this.reconnectTimer = new Timer(this.ReconnectTimer_Tick, this.activationCancellation.Token, Constants.Intervals.Reconnect, Constants.Intervals.Reconnect);
		}

		/// <summary>
		/// <see cref="IDisposable.Dispose"/>
		/// </summary>
		[Obsolete("Use the DisposeAsync method.")]
		public void Dispose()
		{
			this.DisposeAsync().Wait();
		}

		/// <summary>
		/// <see cref="IDisposableAsync.DisposeAsync"/>
		/// </summary>
		public Task DisposeAsync() => this.UnloadAsync(true);

#endregion

		#region Lifecycle

		public async Task<bool> WaitForConnectedState(TimeSpan Timeout)
		{
			if (this.xmppClient is null)
			{
				DateTime Start = DateTime.Now;

				while (this.xmppClient is null && DateTime.Now - Start < Timeout)
					await Task.Delay(1000);

				if (this.xmppClient is null)
					return false;

				Timeout -= DateTime.Now - Start;
			}

			if (this.xmppClient.State == XmppState.Connected)
				return true;

			if (Timeout < TimeSpan.Zero)
				return false;

			int i = await this.xmppClient.WaitStateAsync((int)Timeout.TotalMilliseconds, XmppState.Connected);
			return i >= 0;
		}

		/// <inheritdoc/>
		public override async Task Load(bool IsResuming, CancellationToken CancellationToken)
		{
			await this.clientSemaphore.WaitAsync(CancellationToken);
			try
			{
				if (!this.BeginLoad(IsResuming, CancellationToken))
					return;
				this.activationCancellation = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
				this.updatePasswordTimer = new Timer(this.UpdatePasswordTimer_Tick, this.activationCancellation.Token,
					Constants.Intervals.PasswordRetry, Constants.Intervals.PasswordRetry);
				ServiceRef.TagProfile.StepChanged += this.TagProfile_StepChanged;
				ServiceRef.TagProfile.Changed += this.TagProfile_Changed;
				ServiceRef.NetworkService.ConnectivityChanged += this.NetworkService_ConnectivityChanged;
				ConversationStore.Start();
				ThingAccessNotifications.Start();
				await this.LoadRefusalAsync();
				if (ServiceRef.TagProfile.ShouldCreateClient())
					await this.CreateXmppClient(false);
				CancellationToken.ThrowIfCancellationRequested();
				this.EndLoad(true);
			}
			finally { this.clientSemaphore.Release(); }
		}

		/// <inheritdoc/>
		public override Task Unload() => this.UnloadAsync(false);

		/// <inheritdoc/>
		public Task UnloadFast() => this.UnloadAsync(true);

		private async Task UnloadAsync(bool Fast)
		{
			this.activationCancellation?.Cancel();
			await this.clientSemaphore.WaitAsync();
			try
			{
				ServiceRef.TagProfile.StepChanged -= this.TagProfile_StepChanged;
				ServiceRef.TagProfile.Changed -= this.TagProfile_Changed;
				ServiceRef.NetworkService.ConnectivityChanged -= this.NetworkService_ConnectivityChanged;
				try { await this.connectionTask; }
				catch (Exception) { } // Optional remote connection errors are observed at creation.
				try
				{
					if (this.xmppClient is not null)
					{
						this.xmppClient.CheckConnection = false;
						if (!Fast && this.xmppClient.State == XmppState.Connected)
						{
							Task Presence = this.xmppClient.SetPresenceAsync(Availability.Offline);
							SafeFireAndForget(Presence);
							await Task.WhenAny(Presence, Task.Delay(1000));
						}
					}
				}
				catch (Exception Ex) { Log.Exception(Ex); }

				this.updatePasswordTimer?.Dispose();
				this.updatePasswordTimer = null;

				await this.DestroyXmppClient();
			}
			finally
			{
				this.activationCancellation?.Dispose();
				this.activationCancellation = null;
				this.IsLoading = false;
				try { this.EndUnload(); }
				finally { this.clientSemaphore.Release(); }
			}
		}

		private void TagProfile_StepChanged(object? Sender, EventArgs e)
		{
			try
			{
				if (this.IsLoaded && this.activationCancellation is not null)
					SafeFireAndForget(this.RefreshClientAsync(this.activationCancellation.Token));
			}
			catch (ObjectDisposedException) { } // Unload has closed this activation.
		}

		private Task RefreshClientAsync(CancellationToken CancellationToken) =>
			this.RunClientCallbackAsync(CancellationToken, async () =>
			{
				if (ServiceRef.TagProfile.ShouldCreateClient())
					await this.CreateXmppClient();
				else
					await this.DestroyXmppClient();
			});

		private void TagProfile_Changed(object? Sender, PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(ITagProfile.Account))
				this.TagProfile_StepChanged(Sender, new EventArgs());
		}

		private Task XmppClient_Error(object? _, Exception e)
		{
			this.LatestError = e.Message;
			return Task.CompletedTask;
		}

		private Task XmppClient_ConnectionError(object? Sender, Exception e)
		{
			if (e is ObjectDisposedException)
				this.LatestConnectionError = ServiceRef.Localizer[nameof(AppResources.UnableToConnect)];
			else if (e is Waher.Networking.XMPP.AuthenticationErrors.TemporaryAuthFailureException)
			{
				// A pause or a block of this network. Attempts during either are turned away unchecked, so they don't count.
				this.LatestConnectionError = e.Message;
				ServerRefusalKind Kind = ServerRefusalText.KindOf(e.Message) == ServerRefusalKind.Blocked
					? ServerRefusalKind.Blocked
					: ServerRefusalKind.Paused;
				HoldBack(Sender);
				SafeFireAndForget(this.RecordRefusalAsync(Kind, e.Message));
			}
			else if (e is Waher.Networking.XMPP.AuthenticationErrors.AccountDisabledException)
			{
				this.LatestConnectionError = e.Message;
				HoldBack(Sender);
				SafeFireAndForget(this.RecordRefusalAsync(ServerRefusalKind.TurnedOff, e.Message));
			}
			else if (e is Waher.Networking.XMPP.AuthenticationErrors.NotAuthorizedException || e is Waher.Networking.XMPP.StreamErrors.NotAuthorizedException)
			{
				this.reconnectTimer?.Dispose();
				this.reconnectTimer = null;
				this.LatestConnectionError = e.Message;

				// A refused login can mean that the server took a new password whose answer was lost. A stream error only means
				// that another session of the account changed the password or was kicked, which says nothing about the stored one.
				if (e is Waher.Networking.XMPP.AuthenticationErrors.NotAuthorizedException)
				{
					// With a new password waiting, the app tries it once before it says the phone lost access.
					if (ServiceRef.TagProfile.XmppPasswordCandidate is null)
					{
						HoldBack(Sender);
						SafeFireAndForget(this.RecordRefusalAsync(ServerRefusalKind.LostAccess, e.Message));
					}

					SafeFireAndForget(this.PasswordAfterRefusedLoginAsync());
				}
			}
			else
				this.LatestConnectionError = e.Message;

			return Task.CompletedTask;
		}

		/// <summary>
		/// Stops a client from trying again on its own, after the server said no. The app decides when to try again.
		/// </summary>
		/// <param name="Sender">The client the answer came to.</param>
		private static void HoldBack(object? Sender)
		{
			if (Sender is XmppClient Client)
				Client.CheckConnection = false;
		}

		private void NetworkService_ConnectivityChanged(object? Sender, ConnectivityChangedEventArgs e)
		{
			// A new network may have a new address, which the server hasn't paused or blocked.
			if (this.refusal?.RetriesAutomatically == true)
				SafeFireAndForget(this.NoteNetworkChangeAsync());
		}

		private async Task XmppClient_StateChanged(object? Sender, XmppState NewState)
		{
			this.xmppLastStateChange = DateTime.Now;

			switch (NewState)
			{
				case XmppState.Connecting:
					this.LatestError = string.Empty;
					this.LatestConnectionError = string.Empty;
					SafeFireAndForget(this.NoteAttemptAsync());
					break;

				case XmppState.Connected:
					this.LatestError = string.Empty;
					this.LatestConnectionError = string.Empty;

					this.xmppConnected = true;
					this.connectedSince = DateTime.UtcNow;
#if DEBUG
					this.requestCounter.MarkConnected();
#endif

					this.RecreateReconnectTimer();

					// A connection that works ends any refusal, and lets the client check its connection again.
					if (Sender is XmppClient ConnectedClient)
					{
						ConnectedClient.CheckConnection = true;
						SafeFireAndForget(SaveServerOffsetAsync(ConnectedClient, this.domainName ?? string.Empty));
					}

					SafeFireAndForget(this.ClearRefusalAsync());

					if (string.IsNullOrEmpty(ServiceRef.TagProfile.XmppPasswordHashMethod))
					{
						ServiceRef.TagProfile.SetAccount(ServiceRef.TagProfile.Account ?? string.Empty,
							this.xmppClient?.PasswordHash ?? string.Empty,
							this.xmppClient?.PasswordHashMethod ?? string.Empty);
					}

					// Runs before the other steps, so that none of them can keep it from running.
					SafeFireAndForget(this.PasswordAfterLoginAsync());

					if (ServiceRef.TagProfile.NeedsUpdating())
						await this.DiscoverServices();

					if (this.contractsClient is null && !string.IsNullOrWhiteSpace(ServiceRef.TagProfile.LegalJid))
					{
						this.contractsClient = new ContractsClient(this.xmppClient, ServiceRef.TagProfile.LegalJid);
						this.RegisterContractsEventHandlers();

						if (!await this.contractsClient.LoadKeys(false))
						{
							this.contractsClient.Dispose();
							this.contractsClient = null;
						}
					}

					if (this.fileUploadClient is null && !string.IsNullOrWhiteSpace(ServiceRef.TagProfile.HttpFileUploadJid) && (ServiceRef.TagProfile.HttpFileUploadMaxSize > 0))
						this.fileUploadClient = new HttpFileUploadClient(this.xmppClient, ServiceRef.TagProfile.HttpFileUploadJid, ServiceRef.TagProfile.HttpFileUploadMaxSize);

					if (this.thingRegistryClient is null && !string.IsNullOrWhiteSpace(ServiceRef.TagProfile.RegistryJid))
						this.thingRegistryClient = new ThingRegistryClient(this.xmppClient, ServiceRef.TagProfile.RegistryJid);

					if (this.provisioningClient is null && !string.IsNullOrWhiteSpace(ServiceRef.TagProfile.RegistryJid))
					{
						this.provisioningClient = new ProvisioningClient(this.xmppClient, ServiceRef.TagProfile.ProvisioningJid)
						{
							ManagePresenceSubscriptionRequests = false
						};

						this.provisioningClient.CanControlQuestion += this.ProvisioningClient_CanControlQuestion;
						this.provisioningClient.CanReadQuestion += this.ProvisioningClient_CanReadQuestion;
						this.provisioningClient.IsFriendQuestion += this.ProvisioningClient_IsFriendQuestion;
					}

					if (this.eDalerClient is null && !string.IsNullOrWhiteSpace(ServiceRef.TagProfile.EDalerJid))
					{
						this.eDalerClient = new EDalerClient(this.xmppClient, this.contractsClient, ServiceRef.TagProfile.EDalerJid);
						this.RegisterEDalerEventHandlers(this.eDalerClient);
					}

					if (this.neuroFeaturesClient is null && !string.IsNullOrWhiteSpace(ServiceRef.TagProfile.NeuroFeaturesJid))
					{
						this.neuroFeaturesClient = new NeuroFeaturesClient(this.xmppClient, this.contractsClient, ServiceRef.TagProfile.NeuroFeaturesJid);
						this.RegisterNeuroFeatureEventHandlers(this.neuroFeaturesClient);
					}

					if (this.pushNotificationClient is null && ServiceRef.TagProfile.SupportsPushNotification)
						this.pushNotificationClient = new PushNotificationClient(this.xmppClient);

					_ = ContactStore.SyncAsync();

					if (this.pepClient is null && !string.IsNullOrWhiteSpace(ServiceRef.TagProfile.PubSubJid))
					{
						this.pepClient = new PepClient(this.xmppClient, ServiceRef.TagProfile.PubSubJid);
						this.ReregisterPepEventHandlers(this.pepClient);
						//this.RegisterPubSubEventHandlers(this.pubSubClient);
					}

					if (this.kycTelemetryEventSink is not null)
						ServiceRef.LogService.AddListener(this.kycTelemetryEventSink);

					await this.RefreshPendingIdentityApplicationsAsync();

					// A change of the phone number or email address the app was closed in the middle of goes on, in the background.
					_ = Task.Run(ContactChangeService.RefreshAsync);

					if (this.xmppFilteredEventSink is not null)
						ServiceRef.LogService.AddListener(this.xmppFilteredEventSink);
					break;

				case XmppState.Offline:
				case XmppState.Error:
					this.connectedSince = DateTime.MaxValue;

					if (this.xmppConnected && !this.IsUnloading)
					{
						this.xmppConnected = false;

						try
						{
							// A session the server turned off while it stayed open doesn't connect again by itself.
							if (this.xmppClient is not null && !this.xmppClient.Disposed && this.refusal?.RetriesAutomatically != false)
								await this.xmppClient.Reconnect();
						}
						catch (Exception)
						{
							// Ignore
						}
					}
					break;
			}

			await this.OnConnectionStateChanged(NewState);
		}

		private static bool IsKycTelemetryEventId(string? EventId)
		{
			return EventId is
				Constants.LogEventIds.TravelDocumentNfcScanTelemetry or
				Constants.LogEventIds.IdApplicationSubmittedTelemetry or
				Constants.LogEventIds.IdApprovedTelemetry or
				Constants.LogEventIds.IdRejectedTelemetry;
		}

		private async Task DisposeKycTelemetryEventSinkAsync()
		{
			EventFilter? Sink = this.kycTelemetryEventSink;
			this.kycTelemetryEventSink = null;
			if (Sink is null)
				return;

			try
			{
				ServiceRef.LogService.RemoveListener(Sink);
				await Sink.SecondarySink.DisposeAsync();
				await Sink.DisposeAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// An event that triggers whenever the connection state to the XMPP server changes.
		/// </summary>
		public event EventHandlerAsync<XmppState>? ConnectionStateChanged;

		private async Task OnConnectionStateChanged(XmppState NewState)
		{
			await this.ConnectionStateChanged.Raise(this, NewState);
		}

		#endregion

		#region State

		public bool IsLoggedOut { get; private set; }
		public bool IsOnline => (this.xmppClient is not null) && this.xmppClient.State == XmppState.Connected;
		public XmppState State => this.xmppClient?.State ?? XmppState.Offline;
		public string BareJid => this.xmppClient?.BareJID ?? string.Empty;

		public string? LatestError { get; private set; }
		public string? LatestConnectionError { get; private set; }

		#endregion

		#region Connections

		private enum ConnectOperation
		{
			Connect,
			ConnectAndCreateAccount,
			ConnectToAccount
		}

		public Task<(bool Succeeded, string? ErrorMessage, string[]? Alternatives)> TryConnect(string domain, bool isIpAddress, string hostName, int portNumber,
			string languageCode, Assembly applicationAssembly, Func<XmppClient, Task> connectedFunc)
		{
			return this.TryConnectInner(domain, isIpAddress, hostName, portNumber, string.Empty, string.Empty, string.Empty, languageCode,
				string.Empty, string.Empty, applicationAssembly, connectedFunc, ConnectOperation.Connect);
		}

		public Task<(bool Succeeded, string? ErrorMessage, string[]? Alternatives)> TryConnectAndCreateAccount(string domain, bool isIpAddress, string hostName,
			int portNumber, string userName, string password, string languageCode, string ApiKey, string ApiSecret,
			Assembly applicationAssembly, Func<XmppClient, Task> connectedFunc)
		{
			return this.TryConnectInner(domain, isIpAddress, hostName, portNumber, userName, password, string.Empty, languageCode,
				ApiKey, ApiSecret, applicationAssembly, connectedFunc, ConnectOperation.ConnectAndCreateAccount);
		}

		public Task<(bool Succeeded, string? ErrorMessage, string[]? Alternatives)> TryConnectAndConnectToAccount(string domain, bool isIpAddress, string hostName,
			int portNumber, string userName, string password, string passwordMethod, string languageCode, Assembly applicationAssembly,
			Func<XmppClient, Task> connectedFunc)
		{
			return this.TryConnectInner(domain, isIpAddress, hostName, portNumber, userName, password, passwordMethod, languageCode,
				string.Empty, string.Empty, applicationAssembly, connectedFunc, ConnectOperation.ConnectToAccount);
		}

		private async Task<(bool Succeeded, string? ErrorMessage, string[]? Alternatives)> TryConnectInner(string Domain, bool IsIpAddress, string HostName,
			int PortNumber, string UserName, string Password, string PasswordMethod, string LanguageCode, string ApiKey, string ApiSecret,
			Assembly ApplicationAssembly, Func<XmppClient, Task> ConnectedFunc, ConnectOperation Operation)
		{
			CancellationToken Token = this.activationCancellation?.Token
				?? throw new InvalidOperationException("XMPP services are not active.");

			// Keep the main client from being created or destroyed while a temporary client uses the same account.
			await this.clientSemaphore.WaitAsync(Token);
			try
			{
				Token.ThrowIfCancellationRequested();
				return await this.TryConnectInnerCore(Domain, IsIpAddress, HostName, PortNumber, UserName, Password, PasswordMethod,
					LanguageCode, ApiKey, ApiSecret, ApplicationAssembly, ConnectedFunc, Operation);
			}
			finally
			{
				this.clientSemaphore.Release();
			}
		}

		private async Task<(bool Succeeded, string? ErrorMessage, string[]? Alternatives)> TryConnectInnerCore(string Domain, bool IsIpAddress, string HostName,
			int PortNumber, string UserName, string Password, string PasswordMethod, string LanguageCode, string ApiKey, string ApiSecret,
			Assembly ApplicationAssembly, Func<XmppClient, Task> ConnectedFunc, ConnectOperation Operation)
		{
			// Use TaskCompletionSource for single completion
			TaskCompletionSource<bool> Tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

			// Flags for tracking progress and outcome
			bool StreamNegotiation = false, StreamOpened = false, StartingEncryption = false, Authenticating = false, Registering = false, IsTimeout = false;
			string? ConnectionError = null;
			string? ErrorMessage = null;
			string[]? Alternatives = null;
			ServerRefusalKind RefusalKind = ServerRefusalKind.None;
			string? RefusalText = null;

			this.LatestSignUpRefusal = null;

			XmppClient? Client = null;
			int Disposed = 0; // 0 = not disposed, 1 = disposing/disposing done

			// Local guard function for tcs
			void TrySetResult(bool result)
			{
				// Ensure only one completion and don't run during/after dispose
				if (Interlocked.CompareExchange(ref Disposed, 0, 0) == 0)
					Tcs.TrySetResult(result);
			}

			void CaptureConnectionFailure(Exception Ex)
			{
				// A pause or a block of this network, when signing up or moving an account, is kept apart from other failures.
				ServerRefusalKind Kind = ServerRefusalText.KindOf(Ex.Message);
				if (Kind is ServerRefusalKind.Paused or ServerRefusalKind.Blocked ||
					Ex is Waher.Networking.XMPP.AuthenticationErrors.TemporaryAuthFailureException)
				{
					RefusalKind = Kind == ServerRefusalKind.Blocked ? ServerRefusalKind.Blocked : ServerRefusalKind.Paused;
					RefusalText = Ex.Message;
				}

				switch (Ex)
				{
					case ObjectDisposedException:
						ConnectionError = ServiceRef.Localizer[nameof(AppResources.UnableToConnect)];
						break;
					case Waher.Networking.XMPP.StreamErrors.NotAuthorizedException:
					case Waher.Networking.XMPP.AuthenticationErrors.NotAuthorizedException:
						// The temporary client's credentials were refused. The main client keeps its own reconnect timer.
						ConnectionError = NormalizeXmppFailureMessage(Ex);
						break;
					case Waher.Networking.XMPP.AuthenticationErrors.TemporaryAuthFailureException:
						ConnectionError = NormalizeXmppFailureMessage(Ex);
						break;
					case Waher.Networking.XMPP.StanzaErrors.ConflictException Conflict:
						Alternatives = Conflict.Alternatives;
						break;
					default:
						ConnectionError = NormalizeXmppFailureMessage(Ex);
						break;
				}
			}

			// Connection error event handler
			Task OnConnectionError(object? _, Exception ex)
			{
				if (Interlocked.CompareExchange(ref Disposed, 0, 0) == 1)
					return Task.CompletedTask; // Ignore after dispose

				CaptureConnectionFailure(ex);

				TrySetResult(false);
				return Task.CompletedTask;
			}

			// Authentication and registration failures, such as rate limiting, are reported here rather than as connection errors.
			Task OnError(object? _, Exception Ex)
			{
				if (Interlocked.CompareExchange(ref Disposed, 0, 0) == 1)
					return Task.CompletedTask;

				CaptureConnectionFailure(Ex);

				TrySetResult(false);
				return Task.CompletedTask;
			}

			// State change event handler
			async Task OnStateChanged(object? _, XmppState newState)
			{
				if (Interlocked.CompareExchange(ref Disposed, 0, 0) == 1)
					return;

				switch (newState)
				{
					case XmppState.StreamNegotiation:
						StreamNegotiation = true;
						break;
					case XmppState.StreamOpened:
						StreamOpened = true;
						break;
					case XmppState.StartingEncryption:
						StartingEncryption = true;
						break;
					case XmppState.Authenticating:
						Authenticating = true;
						if (Operation == ConnectOperation.Connect)
							TrySetResult(true);
						break;
					case XmppState.Registering:
						Registering = true;
						break;
					case XmppState.Connected:
						TrySetResult(true);
						break;
					case XmppState.Offline:
						TrySetResult(false);
						break;
					case XmppState.Error:
						// Wait a bit for error event, but still time out if nothing else happens
						await Task.Delay(Constants.Timeouts.XmppConnect);
						TrySetResult(false);
						break;
				}
			}

			try
			{
				if (string.IsNullOrEmpty(PasswordMethod))
					Client = new XmppClient(HostName, PortNumber, UserName, Password, LanguageCode, ApplicationAssembly, this.sniffer);
				else
					Client = new XmppClient(HostName, PortNumber, UserName, Password, PasswordMethod, LanguageCode, ApplicationAssembly, this.sniffer);

				if (Operation == ConnectOperation.ConnectAndCreateAccount)
				{
					if (!string.IsNullOrEmpty(ApiKey) && !string.IsNullOrEmpty(ApiSecret))
						Client.AllowRegistration(ApiKey, ApiSecret);
					else
						Client.AllowRegistration();
				}

#if DEBUG
				Client.TrustServer = IsIpAddress;
#else
					Client.TrustServer = false;
#endif
				Client.AllowCramMD5 = false;
				Client.AllowDigestMD5 = false;
				Client.AllowPlain = false;
				Client.AllowEncryption = true;
				Client.AllowScramSHA1 = true;
				Client.AllowScramSHA256 = true;
				Client.AllowQuickLogin = true;

				// Register handlers
				Client.OnConnectionError += OnConnectionError;
				Client.OnError += OnError;
				Client.OnStateChanged += OnStateChanged;

				// Begin connect
				Task ConnectTask = Client.Connect(IsIpAddress ? string.Empty : Domain);

				// Set up timeout with cancellation
				using CancellationTokenSource Cts = new (Constants.Timeouts.XmppConnect);

				Task CompletedTask = await Task.WhenAny(Tcs.Task, ConnectTask, Task.Delay(TimeSpan.FromSeconds(5), Cts.Token));
				bool Succeeded = false;

				if (CompletedTask == Tcs.Task)
				{
					Succeeded = Tcs.Task.Result;
				}
				else if (CompletedTask == ConnectTask)
				{
					// The connect operation finished before the state machine did,
					// but we need to wait for state change events
					Succeeded = await Tcs.Task;
				}
				else
				{
					// Timeout
					IsTimeout = true;
					TrySetResult(false); // Attempt to signal timeout if not already completed
					Succeeded = false;
				}

#if !DEBUG
				// Only connect if encryption is enabled, otherwise fail
				// May give strange behaviour if encryption is not enabled, but hackers dont get to have a nice app.
				Succeeded &= StartingEncryption;
#endif

				// Call ConnectedFunc if successful
				if (Succeeded && ConnectedFunc is not null)
					await ConnectedFunc(Client);

				// Remove event handlers BEFORE disposal
				Interlocked.Exchange(ref Disposed, 1);
				Client.OnStateChanged -= OnStateChanged;
				Client.OnConnectionError -= OnConnectionError;
				Client.OnError -= OnError;

				await Client.DisposeAsync();
				Client = null;

				// Set error message if needed
				if (!Succeeded && string.IsNullOrEmpty(ErrorMessage))
				{
					if (this.sniffer is not null)
						System.Diagnostics.Debug.WriteLine(await this.sniffer.SnifferToTextAsync(), "Sniffer");

					if (!StreamNegotiation || IsTimeout)
						ErrorMessage = ServiceRef.Localizer[nameof(AppResources.CantConnectTo), Domain];
					else if (!StreamOpened)
						ErrorMessage = ServiceRef.Localizer[nameof(AppResources.DomainIsNotAValidOperator), Domain];
					else if (!StartingEncryption)
						ErrorMessage = ServiceRef.Localizer[nameof(AppResources.DomainDoesNotFollowEncryptionPolicy), Domain];
					else if (!Authenticating)
						ErrorMessage = ServiceRef.Localizer[nameof(AppResources.UnableToAuthenticateWith), Domain];
					else if (!Registering)
					{
						if (!string.IsNullOrWhiteSpace(ConnectionError))
							ErrorMessage = ConnectionError;
						else
							ErrorMessage = ServiceRef.Localizer[nameof(AppResources.OperatorDoesNotSupportRegisteringNewAccounts), Domain];
					}
					else if (Operation == ConnectOperation.ConnectAndCreateAccount)
						ErrorMessage = ServiceRef.Localizer[nameof(AppResources.UsernameNameAlreadyTaken), this.accountName ?? string.Empty];
					else if (Operation == ConnectOperation.ConnectToAccount)
						ErrorMessage = ServiceRef.Localizer[nameof(AppResources.InvalidUsernameOrPassword), this.accountName ?? string.Empty];
					else
						ErrorMessage = ServiceRef.Localizer[nameof(AppResources.UnableToConnectTo), Domain];
				}

				if (!Succeeded && RefusalText is not null)
				{
					TimeSpan? Offset = await GetServerOffsetAsync(Domain);
					ServerRefusal Refusal = ServerRefusalText.Interpret(RefusalKind, RefusalText, Domain, UserName, Offset, DateTime.UtcNow,
						DateTime.Today);

					this.LatestSignUpRefusal = Refusal;
					ErrorMessage = ServerRefusalTexts.SignUpText(Refusal);
				}

				return (Succeeded, ErrorMessage, Alternatives);
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex, new KeyValuePair<string, object?>(nameof(ConnectOperation), Operation.ToString()));
				string NormalizedFailureMessage = NormalizeXmppFailureMessage(ex);
				return (false,
					string.IsNullOrWhiteSpace(NormalizedFailureMessage)
						? ServiceRef.Localizer[nameof(AppResources.UnableToConnectTo), Domain]
						: NormalizedFailureMessage,
					null);
			}
			finally
			{
				// Final fallback cleanup if not already disposed
				if (Client is not null)
				{
					try
					{
						Interlocked.Exchange(ref Disposed, 1);
						Client.OnStateChanged -= OnStateChanged;
						Client.OnConnectionError -= OnConnectionError;
						Client.OnError -= OnError;
						await Client.DisposeAsync();
						Client = null;

					}
					catch { /* Swallow to avoid masking original exception */ }
				}
			}
		}

		/// <summary>
		/// Turns a connection or registration failure into a message that can be shown to the user.
		/// </summary>
		/// <param name="Ex">The failure.</param>
		/// <returns>The message, or an empty string if the failure carries none.</returns>
		private static string NormalizeXmppFailureMessage(Exception Ex)
		{
			bool IsTemporaryAuthFailure = Ex is Waher.Networking.XMPP.AuthenticationErrors.TemporaryAuthFailureException;
			return NormalizeXmppFailureMessage(Ex.Message, IsTemporaryAuthFailure);
		}

		/// <summary>
		/// Turns a server failure message into one line for the user, without the remote endpoint. A pause or a block of this
		/// network becomes the app's own words, which say when the user can try again as far as the app can tell.
		/// </summary>
		/// <param name="Message">The server message.</param>
		/// <param name="IsTemporaryAuthFailure">If the server reported a temporary authentication failure.</param>
		/// <returns>The message, or an empty string if there is nothing to show.</returns>
		private static string NormalizeXmppFailureMessage(string? Message, bool IsTemporaryAuthFailure = false)
		{
			string NormalizedMessage = ServerRefusalText.OneLine(Message);
			ServerRefusalKind Kind = ServerRefusalText.KindOf(NormalizedMessage);

			if (Kind is ServerRefusalKind.Paused or ServerRefusalKind.Blocked || IsTemporaryAuthFailure)
			{
				ServerRefusal Refusal = ServerRefusalText.Interpret(
					Kind == ServerRefusalKind.Blocked ? ServerRefusalKind.Blocked : ServerRefusalKind.Paused,
					NormalizedMessage, string.Empty, string.Empty, null, DateTime.UtcNow, DateTime.Today);

				return ServerRefusalTexts.SignUpText(Refusal);
			}

			int RemoteEndpointIndex = NormalizedMessage.IndexOf("Remote Endpoint:", StringComparison.OrdinalIgnoreCase);
			if (RemoteEndpointIndex >= 0)
				NormalizedMessage = NormalizedMessage[..RemoteEndpointIndex];

			NormalizedMessage = NormalizedMessage.Trim().TrimEnd('.', ',', ';', ':');

			if (string.IsNullOrWhiteSpace(NormalizedMessage))
				return string.Empty;

			return NormalizedMessage + ".";
		}

		private void ReconnectTimer_Tick(object? State)
		{
			if (State is CancellationToken Token)
				SafeFireAndForget(this.RunClientCallbackAsync(Token, async () =>
				{
					XmppClient? Client = this.xmppClient;
					if (Client is null || Client.Disposed || !ServiceRef.NetworkService.IsOnline)
						return;

					if (this.refusal is null)
					{
						if (this.XmppStale())
						{
							this.xmppLastStateChange = DateTime.Now;
							await Client.Reconnect();
						}
					}
					else if (Client.State is XmppState.Offline or XmppState.Error && await this.IsRefusalAttemptDueAsync())
					{
						// During a pause or a block, as the refusal's rules say. Never for an account the server refused.
						this.xmppLastStateChange = DateTime.Now;
						await Client.Connect(this.connectDomain);
					}
				}));
		}

		/// <inheritdoc/>
		public async Task ReconnectNowAsync()
		{
			CancellationTokenSource? Activation = this.activationCancellation;
			if (Activation is null || Activation.IsCancellationRequested)
				return;

			// Each attempt with an account the server refused counts as a failed one. Only Check again may try then.
			if (this.refusal?.RetriesAutomatically == false)
				return;

			// Unlike the timer, a user asking to try again does not wait for the connection to have been down a while.
			await this.RunClientCallbackAsync(Activation.Token, async () =>
			{
				XmppClient? Client = this.xmppClient;
				if (Client is not null && !Client.Disposed && ServiceRef.NetworkService.IsOnline && Client.State != XmppState.Connected)
				{
					this.xmppLastStateChange = DateTime.Now;
					await Client.Reconnect();
				}
			});
		}

		/// <inheritdoc/>
		public bool RetriesAutomatically => this.reconnectTimer is not null && this.refusal?.RetriesAutomatically != false;

		private async Task RunClientCallbackAsync(CancellationToken Token, Func<Task> Callback)
		{
			await this.clientSemaphore.WaitAsync(Token);
			try
			{
				Token.ThrowIfCancellationRequested();
				await Callback();
			}
			finally { this.clientSemaphore.Release(); }
		}

		/// <summary>
		/// Executes a task in a fire-and-forget manner, logging any exceptions.
		/// </summary>
		/// <param name="task">The task to execute without awaiting.</param>
		private static void SafeFireAndForget(Task task)
		{
			if (task is null)
				return;

			_ = task.ContinueWith(t =>
			{
				if (t.Exception is not null)
					ServiceRef.LogService.LogException(t.Exception);
			}, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.RunContinuationsAsynchronously);
		}
		#endregion

		#region Server refusals

		/// <summary>
		/// The setting that keeps what the server last said no to, across restarts.
		/// </summary>
		private const string refusalSetting = "XmppService.ServerRefusal";

		/// <summary>
		/// The start of the settings that keep each provider's time zone, in minutes from UTC.
		/// </summary>
		private const string serverOffsetSettingPrefix = "XmppService.ServerOffset.";

		/// <inheritdoc/>
		public ServerRefusal? Refusal => this.refusal;

		/// <inheritdoc/>
		public ServerRefusal? LatestSignUpRefusal { get; private set; }

		/// <inheritdoc/>
		public event EventHandler? RefusalChanged;

		/// <inheritdoc/>
		public async Task<bool> CheckAgainAsync()
		{
			ServerRefusal? Current = this.refusal;
			if (Current is null)
			{
				await this.ReconnectNowAsync();
				return true;
			}

			// Without internet, the attempt wouldn't reach the server, but would still start the wait.
			if (!Current.CanCheckAgain(DateTime.UtcNow) || !ServiceRef.NetworkService.IsOnline)
				return false;

			CancellationTokenSource? Activation = this.activationCancellation;
			if (Activation is null || Activation.IsCancellationRequested)
				return false;

			await this.RunClientCallbackAsync(Activation.Token, async () =>
			{
				XmppClient? Client = this.xmppClient;
				if (Client is null || Client.Disposed)
				{
					if (ServiceRef.TagProfile.ShouldCreateClient())
						await this.CreateXmppClient(false);
				}
				else
				{
					// Also for a session that stays open after the server turned the account off: a new connection tells.
					this.xmppLastStateChange = DateTime.Now;
					await Client.Connect(this.connectDomain);
				}
			});

			return true;
		}

		/// <inheritdoc/>
		public async Task NoteAccountTurnedOffAsync(string? ServerText)
		{
			HoldBack(this.xmppClient);
			await this.RecordRefusalAsync(ServerRefusalKind.TurnedOff, ServerText);
		}

		/// <inheritdoc/>
		public async Task<ServerRefusal> InterpretRefusalAsync(string? ServerText, string Domain)
		{
			ServerRefusalKind Kind = ServerRefusalText.KindOf(ServerText) == ServerRefusalKind.Blocked
				? ServerRefusalKind.Blocked
				: ServerRefusalKind.Paused;
			TimeSpan? Offset = await GetServerOffsetAsync(Domain);

			return ServerRefusalText.Interpret(Kind, ServerText, Domain, ServiceRef.TagProfile.Account ?? string.Empty, Offset,
				DateTime.UtcNow, DateTime.Today);
		}

		/// <inheritdoc/>
		public async Task ForgetAccountAsync()
		{
			await this.clientSemaphore.WaitAsync();
			try
			{
				await this.DestroyXmppClient();
			}
			finally
			{
				this.clientSemaphore.Release();
			}

			await this.ForgetAccountCoreAsync();
		}

		/// <summary>
		/// Removes the account from this phone, once its client is gone, and opens sign-up from the start.
		/// </summary>
		/// <returns>A task that completes when sign-up is shown.</returns>
		private async Task ForgetAccountCoreAsync()
		{
			this.domainName = string.Empty;
			this.accountName = string.Empty;
			this.passwordHash = string.Empty;
			this.passwordHashMethod = string.Empty;
			this.xmppConnected = false;

			ServiceRef.TagProfile.ClearAll();
			if (App.Current is not null)
				await App.Current.ForceSaveAsync();
			await RuntimeSettings.SetAsync(Constants.Settings.TransferIdCodeSent, string.Empty);
			await this.ClearRefusalAsync();
			await Database.Provider.Flush();
			WeakReferenceMessenger.Default.Send(new RegistrationPageMessage(ServiceRef.TagProfile.Step));
			await ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage), new OnboardingNavigationArgs() { Scenario = OnboardingScenario.FullSetup });
		}

		/// <summary>
		/// Reads what the server last said no to, as kept across restarts.
		/// </summary>
		/// <returns>A task that completes when it is read.</returns>
		private async Task LoadRefusalAsync()
		{
			try
			{
				string Stored = await RuntimeSettings.GetAsync(refusalSetting, string.Empty);
				await this.refusalSemaphore.WaitAsync();
				try
				{
					this.refusal = ServerRefusal.FromStorage(Stored);
				}
				finally
				{
					this.refusalSemaphore.Release();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Notes what the server said no to, keeps it across restarts, and tells the app.
		/// </summary>
		/// <param name="Kind">Why the server said no.</param>
		/// <param name="ServerText">The server's own words.</param>
		/// <returns>A task that completes when it is noted.</returns>
		private async Task RecordRefusalAsync(ServerRefusalKind Kind, string? ServerText)
		{
			string Domain = this.domainName ?? string.Empty;
			string Account = this.accountName ?? string.Empty;
			TimeSpan? Offset = await GetServerOffsetAsync(Domain);
			ServerRefusal Found = ServerRefusalText.Interpret(Kind, ServerText, Domain, Account, Offset, DateTime.UtcNow, DateTime.Today);

			await this.refusalSemaphore.WaitAsync();
			try
			{
				// The same answer again keeps the time it was first seen.
				ServerRefusal? Earlier = this.refusal;
				if (Earlier is not null && Earlier.Kind == Kind && Earlier.IsFor(Domain, Account))
					Found = Found with { FirstSeenUtc = Earlier.FirstSeenUtc };

				this.refusal = Found;
				this.networkChangedSinceRefusal = false;
				await SaveRefusalAsync(Found);
			}
			finally
			{
				this.refusalSemaphore.Release();
			}

			ServiceRef.LogService.LogWarning("The server said no to the connection.",
				new KeyValuePair<string, object?>("Kind", Kind.ToString()),
				new KeyValuePair<string, object?>("ServerText", Found.ServerText));

			this.OnRefusalChanged();
		}

		/// <summary>
		/// Notes that the app tries to connect, while the server's refusal holds, so the waits count from now.
		/// </summary>
		/// <returns>A task that completes when it is noted.</returns>
		private async Task NoteAttemptAsync()
		{
			if (this.refusal is null)
				return;

			await this.refusalSemaphore.WaitAsync();
			try
			{
				ServerRefusal? Current = this.refusal;
				if (Current is null)
					return;

				ServerRefusal Updated = Current with { LastAttemptUtc = DateTime.UtcNow };
				this.refusal = Updated;
				this.networkChangedSinceRefusal = false;
				await SaveRefusalAsync(Updated);
			}
			finally
			{
				this.refusalSemaphore.Release();
			}

			this.OnRefusalChanged();
		}

		/// <summary>
		/// Notes that the phone changed network while the server's refusal holds.
		/// </summary>
		/// <returns>A task that completes when it is noted.</returns>
		private async Task NoteNetworkChangeAsync()
		{
			await this.refusalSemaphore.WaitAsync();
			try
			{
				this.networkChangedSinceRefusal = true;
			}
			finally
			{
				this.refusalSemaphore.Release();
			}
		}

		/// <summary>
		/// Checks if the app should try again by itself now, as the server's refusal allows.
		/// </summary>
		/// <returns>If an attempt is due.</returns>
		private async Task<bool> IsRefusalAttemptDueAsync()
		{
			await this.refusalSemaphore.WaitAsync();
			try
			{
				return this.refusal?.IsAttemptDue(DateTime.UtcNow, this.networkChangedSinceRefusal) == true;
			}
			finally
			{
				this.refusalSemaphore.Release();
			}
		}

		/// <summary>
		/// Forgets the server's refusal, after a connection worked or the account was removed.
		/// </summary>
		/// <returns>A task that completes when it is forgotten.</returns>
		private async Task ClearRefusalAsync()
		{
			if (this.refusal is null)
				return;

			await this.refusalSemaphore.WaitAsync();
			try
			{
				if (this.refusal is null)
					return;

				this.refusal = null;
				this.networkChangedSinceRefusal = false;
				await RuntimeSettings.DeleteAsync(refusalSetting);
			}
			finally
			{
				this.refusalSemaphore.Release();
			}

			this.OnRefusalChanged();
		}

		/// <summary>
		/// Forgets a refusal kept for another provider or account than the profile's, such as after the user started over.
		/// </summary>
		/// <returns>A task that completes when it is checked.</returns>
		private async Task ForgetRefusalOfOtherAccountAsync()
		{
			ServerRefusal? Current = this.refusal;
			if (Current is not null && !Current.IsFor(ServiceRef.TagProfile.Domain, ServiceRef.TagProfile.Account))
				await this.ClearRefusalAsync();
		}

		/// <summary>
		/// Tells the app that the server's refusal changed.
		/// </summary>
		private void OnRefusalChanged()
		{
			try
			{
				this.RefusalChanged?.Invoke(this, EventArgs.Empty);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Keeps a refusal across restarts.
		/// </summary>
		/// <param name="Refusal">The refusal.</param>
		/// <returns>A task that completes when it is kept.</returns>
		private static async Task SaveRefusalAsync(ServerRefusal Refusal)
		{
			try
			{
				await RuntimeSettings.SetAsync(refusalSetting, Refusal.ToStorage());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Asks the server for its time (XEP-0202) and keeps its time zone, so the end of a later pause can be shown in the
		/// phone's time. The server writes the end of a pause in its own local time, without a time zone.
		/// </summary>
		/// <param name="Client">The connected client.</param>
		/// <param name="Domain">The provider's domain.</param>
		/// <returns>A task that completes when the time zone is kept, or the server didn't tell it.</returns>
		private static async Task SaveServerOffsetAsync(XmppClient Client, string Domain)
		{
			if (string.IsNullOrEmpty(Domain))
				return;

			try
			{
				TaskCompletionSource<string?> Answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
				await Client.SendIqGet(Domain, "<time xmlns='urn:xmpp:time'/>", (Sender, e) =>
				{
					Answer.TrySetResult(e.Ok ? e.FirstElement?["tzo"]?.InnerText : null);
					return Task.CompletedTask;
				}, null);

				string? Tzo = await Answer.Task.WaitAsync(Constants.Timeouts.GenericRequest);
				if (ServerRefusalText.TryParseOffset(Tzo, out TimeSpan Offset))
					await RuntimeSettings.SetAsync(serverOffsetSettingPrefix + Domain.ToLowerInvariant(), (long)Offset.TotalMinutes);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogWarning("The server's time zone could not be read: " + Ex.Message);
			}
		}

		/// <summary>
		/// Gets a provider's time zone, as kept after the last connection to it.
		/// </summary>
		/// <param name="Domain">The provider's domain.</param>
		/// <returns>The offset from UTC, or null when the app doesn't know it, such as on a new phone.</returns>
		private static async Task<TimeSpan?> GetServerOffsetAsync(string Domain)
		{
			if (string.IsNullOrEmpty(Domain))
				return null;

			try
			{
				long Minutes = await RuntimeSettings.GetAsync(serverOffsetSettingPrefix + Domain.ToLowerInvariant(), long.MinValue);
				return Minutes == long.MinValue ? null : TimeSpan.FromMinutes(Minutes);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		#endregion

		#region Password

		/// <summary>
		/// Gives the account a new random password, unless another change is running or an earlier one is unsettled. If the
		/// change doesn't happen, the profile asks for a new password, and the timer or the next login tries again.
		/// </summary>
		/// <returns>If the server took the new password, and the profile holds it.</returns>
		public async Task<bool> TryGenerateAndChangePassword()
		{
			// One change at a time. A second caller doesn't wait, since the first one may wait a while for its answer.
			if (!await this.passwordSemaphore.WaitAsync(0))
				return false;

			try
			{
				return await this.ChangePasswordAsync();
			}
			finally
			{
				this.passwordSemaphore.Release();
			}
		}

		/// <summary>
		/// Changes the password. The caller holds <see cref="passwordSemaphore"/>.
		/// </summary>
		/// <remarks>
		/// The new password is saved as a candidate before it is sent. If no answer comes, the server may use either password,
		/// so the client logs in anew: a login that works drops the candidate, and a refused login adopts it.
		/// </remarks>
		/// <returns>If the server took the new password, and the profile holds it.</returns>
		private async Task<bool> ChangePasswordAsync()
		{
			ITagProfile Profile = ServiceRef.TagProfile;
			XmppClient? Client = this.xmppClient;

			Profile.SetXmppPasswordNeedsUpdating(true);

			// With a candidate, the server may use either password, so a login must show which before anything else is sent.
			if (Client is null || Client.State != XmppState.Connected || Profile.XmppPasswordCandidate is not null)
				return false;

			string NewPassword = ServiceRef.CryptoService.CreateRandomPassword();
			this.lastPasswordChange = DateTime.UtcNow;

			// Saved before it is sent, so that a lost answer can't lose a password the server took.
			Profile.SetXmppPasswordCandidate(NewPassword);
			if (!await TrySaveProfileAsync())
			{
				Profile.SetXmppPasswordCandidate(null);
				return false;
			}

			bool Changed;
			try
			{
				TaskCompletionSource<bool> Answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
				await Client.ChangePassword(NewPassword, (Sender, e) =>
				{
					Answer.TrySetResult(e.Ok);
					return Task.CompletedTask;
				}, null);

				// The client drops a request without an answer when it reconnects, so the wait has a limit.
				Changed = await Answer.Task.WaitAsync(Constants.Timeouts.GenericRequest);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				Changed = false;
			}

			// Changing the account drops the candidate, so this tells if the profile still holds the account the change was for.
			if (!string.Equals(Profile.XmppPasswordCandidate, NewPassword, StringComparison.Ordinal))
				return false;

			if (Changed)
			{
				AdoptPassword(NewPassword);
				await TrySaveProfileAsync();
				ServiceRef.LogService.LogInformational("The account's password was changed.");
			}
			else
				ServiceRef.LogService.LogWarning("The account's password could not be changed. The next login shows which password the server uses.");

			// After a change, the client would log in again with the earlier password. After a failure, a new login settles the
			// candidate.
			this.RebuildClient();
			return Changed;
		}

		/// <summary>
		/// Runs after each login: settles a candidate, then changes the password if the profile asks for a new one.
		/// </summary>
		/// <returns>Completes when both steps have ended.</returns>
		private async Task PasswordAfterLoginAsync()
		{
			// A change waiting for its answer may reach the server after this login, so this login settles nothing. That change
			// makes the client log in anew when it ends.
			if (!await this.passwordSemaphore.WaitAsync(0))
				return;

			try
			{
				ITagProfile Profile = ServiceRef.TagProfile;
				if (Profile.XmppPasswordCandidate is not null)
				{
					// The stored password worked, so the server never took the candidate.
					Profile.SetXmppPasswordCandidate(null);
					await TrySaveProfileAsync();
				}

				// A refused change makes the client reconnect, so a change at every login could repeat without a pause. Within a
				// minute of the last try, the timer tries again instead.
				if (Profile.GetXmppPasswordNeedsUpdating() && DateTime.UtcNow - this.lastPasswordChange >= Constants.Intervals.PasswordRetry)
					await this.ChangePasswordAsync();
			}
			finally
			{
				this.passwordSemaphore.Release();
			}
		}

		/// <summary>
		/// Runs after the server refused the stored password: if there is a candidate, the server took it, so the profile adopts
		/// it and the client logs in with it.
		/// </summary>
		/// <returns>Completes when the step has ended.</returns>
		private async Task PasswordAfterRefusedLoginAsync()
		{
			await this.passwordSemaphore.WaitAsync();
			try
			{
				string? Candidate = ServiceRef.TagProfile.XmppPasswordCandidate;
				if (Candidate is null)
					return;

				AdoptPassword(Candidate);
				await TrySaveProfileAsync();
				ServiceRef.LogService.LogInformational("The server refused the stored password, so the profile now holds the new one.");
			}
			finally
			{
				this.passwordSemaphore.Release();
			}

			this.RebuildClient();
		}

		private void UpdatePasswordTimer_Tick(object? State)
		{
			if (State is CancellationToken Token && !Token.IsCancellationRequested && ServiceRef.TagProfile.GetXmppPasswordNeedsUpdating())
				SafeFireAndForget(this.TryGenerateAndChangePassword());
		}

		/// <summary>
		/// Makes a password the server took the profile's stored password.
		/// </summary>
		/// <param name="Password">The new password.</param>
		private static void AdoptPassword(string Password)
		{
			ITagProfile Profile = ServiceRef.TagProfile;
			Profile.SetAccount(Profile.Account ?? string.Empty, Password, string.Empty);
			Profile.SetXmppPasswordCandidate(null);
			Profile.SetXmppPasswordNeedsUpdating(false);
		}

		/// <summary>
		/// Saves the profile now.
		/// </summary>
		/// <returns>If it was saved. If not, it stays marked as changed, so a later save writes it.</returns>
		private static async Task<bool> TrySaveProfileAsync()
		{
			try
			{
				if (App.Current is null)
					return false;

				await App.Current.ForceSaveAsync();
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Builds the client again from the profile, without waiting, so that it logs in anew with the stored password.
		/// </summary>
		private void RebuildClient()
		{
			CancellationTokenSource? Activation = this.activationCancellation;
			if (Activation is null || Activation.IsCancellationRequested)
				return;

			SafeFireAndForget(this.RunClientCallbackAsync(Activation.Token, async () =>
			{
				if (!ServiceRef.TagProfile.ShouldCreateClient())
					return;

				if (this.xmppClient is not null)
				{
					try { await this.connectionTask; }
					catch (Exception) { } // Remote connection failures were already observed.
					await this.DestroyXmppClient();
				}

				await this.CreateXmppClient(false);
			}));
		}

		#endregion

		#region Components & Services

		/// <summary>
		/// Performs a Service Discovery on a remote entity.
		/// </summary>
		/// <param name="FullJid">Full JID of entity.</param>
		/// <returns>Service Discovery response.</returns>
		public Task<ServiceDiscoveryEventArgs> SendServiceDiscoveryRequest(string FullJid)
		{
			TaskCompletionSource<ServiceDiscoveryEventArgs> Result = new();

			this.XmppClient.SendServiceDiscoveryRequest(FullJid, (_, e) =>
			{
				Result.TrySetResult(e);
				return Task.CompletedTask;
			}, null);

			return Result.Task;
		}

		/// <summary>
		/// Run this method to discover services for any given XMPP server.
		/// </summary>
		/// <param name="Client">The client to use. Can be <c>null</c>, in which case the default is used.</param>
		/// <returns>If TAG services were found.</returns>
		public async Task<bool> DiscoverServices(XmppClient? Client = null)
		{
			Client ??= this.xmppClient;

			if (Client is null)
				return false;

			ServiceItemsDiscoveryEventArgs Response;

			try
			{
				Response = await Client.ServiceItemsDiscoveryAsync(null, string.Empty, string.Empty);
			}
			catch (Exception ex)
			{
				if (this.sniffer is not null)
				{
					string CommsDump = await this.sniffer.SnifferToTextAsync();
					ServiceRef.LogService.LogException(ex, new KeyValuePair<string, object?>("Sniffer", CommsDump));
				}

				return false;
			}

			List<Task> Tasks = [];
			object SynchObject = new();

			Tasks.Add(CheckFeatures(Client, SynchObject));

			foreach (Item Item in Response.Items)
				Tasks.Add(CheckComponent(Client, Item, SynchObject));

			await Task.WhenAll([.. Tasks]);

			if (string.IsNullOrWhiteSpace(ServiceRef.TagProfile.LegalJid))
				return false;

			if (string.IsNullOrWhiteSpace(ServiceRef.TagProfile.HttpFileUploadJid) || (ServiceRef.TagProfile.HttpFileUploadMaxSize <= 0))
				return false;

			if (string.IsNullOrWhiteSpace(ServiceRef.TagProfile.LogJid))
				return false;

			if (string.IsNullOrWhiteSpace(ServiceRef.TagProfile.EDalerJid))
				return false;

			if (string.IsNullOrWhiteSpace(ServiceRef.TagProfile.NeuroFeaturesJid))
				return false;

			if (string.IsNullOrWhiteSpace(ServiceRef.TagProfile.PubSubJid))
				return false;

			if (!ServiceRef.TagProfile.SupportsPushNotification)
				return false;

			return true;
		}

		private static async Task CheckFeatures(XmppClient Client, object SynchObject)
		{
			ServiceDiscoveryEventArgs e = await Client.ServiceDiscoveryAsync(string.Empty);

			lock (SynchObject)
			{
				ServiceRef.TagProfile.SupportsPushNotification = e.HasFeature(PushNotificationClient.MessagePushNamespace);
			}
		}

		private static async Task CheckComponent(XmppClient Client, Item Item, object SynchObject)
		{
			ServiceDiscoveryEventArgs ItemResponse = await Client.ServiceDiscoveryAsync(null, Item.JID, Item.Node);

			lock (SynchObject)
			{
				if (ItemResponse.HasAnyFeature(ContractsClient.NamespacesLegalIdentities))
					ServiceRef.TagProfile.LegalJid = Item.JID;

				if (ItemResponse.HasAnyFeature(ThingRegistryClient.NamespacesDiscovery))
					ServiceRef.TagProfile.RegistryJid = Item.JID;

				if (ItemResponse.HasAnyFeature(ProvisioningClient.NamespacesProvisioningDevice) &&
					ItemResponse.HasAnyFeature(ProvisioningClient.NamespacesProvisioningOwner) &&
					ItemResponse.HasAnyFeature(ProvisioningClient.NamespacesProvisioningToken))
				{
					ServiceRef.TagProfile.ProvisioningJid = Item.JID;
				}

				if (ItemResponse.HasFeature(HttpFileUploadClient.Namespace))
				{
					long MaxSize = HttpFileUploadClient.FindMaxFileSize(Client, ItemResponse) ?? 0;
					ServiceRef.TagProfile.SetFileUploadParameters(Item.JID, MaxSize);
				}

				if (ItemResponse.HasFeature(XmppEventSink.NamespaceEventLogging))
					ServiceRef.TagProfile.LogJid = Item.JID;

				if (ItemResponse.HasFeature(XmppEventSink.NamespaceEventLogging))
					ServiceRef.TagProfile.LogJid = Item.JID;

				if (ItemResponse.HasFeature(EDalerClient.NamespaceEDaler))
					ServiceRef.TagProfile.EDalerJid = Item.JID;

				if (ItemResponse.HasFeature(NeuroFeaturesClient.NamespaceNeuroFeatures))
					ServiceRef.TagProfile.NeuroFeaturesJid = Item.JID;

				if (ItemResponse.HasFeature(PubSubClient.NamespacePubSub))
					ServiceRef.TagProfile.PubSubJid = Item.JID;
			}
		}

		#endregion

		#region Transfer

		private async Task TransferIdDelivered(object? Sender, MessageEventArgs e)
		{
			if (e.From != Constants.Domains.OnboardingDomain)
				return;

			string Code = XML.Attribute(e.Content, "code");
			bool Deleted = XML.Attribute(e.Content, "deleted", false);

			if (!Deleted)
				return;

			string CodesGenerated = await RuntimeSettings.GetAsync(Constants.Settings.TransferIdCodeSent, string.Empty);
			string[] Codes = CodesGenerated.Split(CommonTypes.CRLF, StringSplitOptions.RemoveEmptyEntries);

			if (Array.IndexOf<string>(Codes, Code) < 0)
				return;

			await this.clientSemaphore.WaitAsync();
			try
			{
				if (!ReferenceEquals(Sender, this.xmppClient))
					return;
				await this.DestroyXmppClient();
			}
			finally { this.clientSemaphore.Release(); }

			await this.ForgetAccountCoreAsync();
		}

		/// <summary>
		/// Registers a Transfer ID Code
		/// </summary>
		/// <param name="Code">Transfer Code</param>
		public async Task AddTransferCode(string Code)
		{
			string CodesGenerated = await RuntimeSettings.GetAsync(Constants.Settings.TransferIdCodeSent, string.Empty);

			if (string.IsNullOrEmpty(CodesGenerated))
				CodesGenerated = Code;
			else
				CodesGenerated += "\r\n" + Code;

			await RuntimeSettings.SetAsync(Constants.Settings.TransferIdCodeSent, CodesGenerated);
			await Database.Provider.Flush();
		}

		#endregion

		#region Presence Subscriptions

		private async Task XmppClient_OnPresenceSubscribe(object? Sender, PresenceEventArgs e)
		{
			LegalIdentity? RemoteIdentity = null;
			string FriendlyName = string.IsNullOrWhiteSpace(e.NickName) ? e.FromBareJID : e.NickName;
			string? PhotoUrl = null;
			int PhotoWidth = 0;
			int PhotoHeight = 0;

			foreach (XmlNode N in e.Presence.ChildNodes)
			{
				if (N is XmlElement E && E.LocalName == "identity" && E.NamespaceURI == ContractsClient.NamespaceLegalIdentitiesCurrent)
				{
					LegalIdentity? Attached = LegalIdentity.Parse(E);
					if (Attached is not null)
					{
						// Without its attachments, which could make the phone sign for any server, and with its provider's key only as
						// the provider itself gave it.
						IdentityStatus Status = await this.ValidateIdentity(Attached);
						if (Status != IdentityStatus.Valid)
						{
							await e.Decline();

							Log.Warning("Invalid ID received. Presence subscription declined.", e.FromBareJID, Attached.Id, "IdValidationError",
								new KeyValuePair<string, object?>("Recipient JID", this.BareJid),
								new KeyValuePair<string, object?>("Sender JID", e.FromBareJID),
								new KeyValuePair<string, object?>("Legal ID", Attached.Id),
								new KeyValuePair<string, object?>("Validation", Status));
							return;
						}

						// Valid signatures only say the ID is real. Another server does not stop a sender from attaching someone
						// else's valid ID, so the ID counts as the sender's only when its own chat address is the sender's.
						// Otherwise it is left out: the request is kept, and the sender is known by their address alone.
						if (AttachedIdRules.IsChecked(true, Attached.GetJid(), e.FromBareJID))
						{
							RemoteIdentity = Attached;
							FriendlyName = ContactInfo.GetFriendlyName(Attached);
						}
						else
						{
							Log.Warning("ID of another address attached to a presence subscription. The ID is ignored.", e.FromBareJID, Attached.Id,
								"IdValidationError",
								new KeyValuePair<string, object?>("Recipient JID", this.BareJid),
								new KeyValuePair<string, object?>("Sender JID", e.FromBareJID),
								new KeyValuePair<string, object?>("Legal ID", Attached.Id),
								new KeyValuePair<string, object?>("ID JID", Attached.GetJid()));
						}

						break;
					}
				}
			}

			ContactInfo Info = await ContactInfo.FindByBareJid(e.FromBareJID);

			// People's requests wait in the contacts list. Smart things keep the handling they have always had.
			if (Info is null || !Info.IsThing.HasValue || !Info.IsThing.Value)
			{
				await this.HandleContactRequestAsync(e, RemoteIdentity, FriendlyName);
				await this.OnPresenceSubscribe.Raise(this, e);
				return;
			}

			if (Info.AllowSubscriptionFrom.HasValue)
			{
				if (Info.AllowSubscriptionFrom.Value)
					await e.Accept();
				else
					await e.Decline();

				if (Info.FriendlyName != FriendlyName || ((RemoteIdentity is not null) && Info.LegalId != RemoteIdentity.Id))
				{
					if (RemoteIdentity is not null)
					{
						Info.LegalId = RemoteIdentity.Id;
						Info.LegalIdentity = RemoteIdentity;
					}

					Info.FriendlyName = FriendlyName;
					await Database.Update(Info);
				}

				return;
			}

			if ((RemoteIdentity is not null) && (RemoteIdentity.Attachments is not null))
			{
				(PhotoUrl, PhotoWidth, PhotoHeight) = await PhotosLoader.LoadPhotoAsTemporaryFile(RemoteIdentity,
					Constants.QrCode.DefaultImageWidth, Constants.QrCode.DefaultImageHeight);
			}

			SubscriptionRequestViewModel SubscriptionRequestViewModel = new(e.FromBareJID, FriendlyName, PhotoUrl, PhotoWidth, PhotoHeight);
			SubscriptionRequestPopup SubscriptionRequestPopup = new(SubscriptionRequestViewModel);

			await ServiceRef.PopupService.PushAsync(SubscriptionRequestPopup);
			PresenceRequestAction Action = await SubscriptionRequestViewModel.Result;

			switch (Action)
			{
				case PresenceRequestAction.Accept:
					await e.Accept();

					if (Info is null)
					{
						Info = new ContactInfo()
						{
							OwnerBareJid = ContactStore.Owner,
							AllowSubscriptionFrom = true,
							BareJid = e.FromBareJID,
							FriendlyName = string.IsNullOrWhiteSpace(e.NickName) ? e.FromBareJID : e.NickName,
							IsThing = false
						};

						await Database.Insert(Info);
					}
					else if (!Info.AllowSubscriptionFrom.HasValue || !Info.AllowSubscriptionFrom.Value)
					{
						Info.AllowSubscriptionFrom = true;
						await Database.Update(Info);
					}

					RosterItem? Item = this.XmppClient[e.FromBareJID];

					if (Item is null || (Item.State != SubscriptionState.Both && Item.State != SubscriptionState.To))
					{
						// Asking back is the user's choice. With an ID, the send sheet and the PIN ask, since the request carries
						// the whole ID; without one, the plain question asks. Both run after this handler has returned, so incoming
						// messages don't wait while they are open. The sheet names the sender by their checked ID, or else by their
						// whole address.
						string Address = e.FromBareJID;
						string? VerifiedName = RemoteIdentity is null ? null : FriendlyName;

						MainThread.BeginInvokeOnMainThread(async () =>
						{
							try
							{
								if (ServiceRef.TagProfile.LegalIdentity is null)
								{
									SubscribeToViewModel SubscribeToViewModel = new(Address);
									SubscribeToPopup SubscribeToPopup = new(SubscribeToViewModel);

									await ServiceRef.PopupService.PushAsync(SubscribeToPopup);
									bool? SubscribeTo = await SubscribeToViewModel.Result;

									if (SubscribeTo != true)
										return;
								}

								await OwnIdActions.SendContactRequestAsync(Address, VerifiedName, null, true);
							}
							catch (Exception Ex)
							{
								ServiceRef.LogService.LogException(Ex);
							}
						});
					}
					break;

				case PresenceRequestAction.Reject:
					await e.Decline();

					if (this.abuseClient is null)
						break;

					ReportOrBlockViewModel ReportOrBlockViewModel = new(e.FromBareJID);
					ReportOrBlockPopup ReportOrBlockPopup = new(ReportOrBlockViewModel);

					await ServiceRef.PopupService.PushAsync(ReportOrBlockPopup);
					ReportOrBlockAction ReportOrBlock = await ReportOrBlockViewModel.Result;

					if (ReportOrBlock == ReportOrBlockAction.Block || ReportOrBlock == ReportOrBlockAction.Report)
					{
						if (Info is null)
						{
							Info = new ContactInfo()
							{
								OwnerBareJid = ContactStore.Owner,
								AllowSubscriptionFrom = false,
								BareJid = e.FromBareJID,
								FriendlyName = string.IsNullOrWhiteSpace(e.NickName) ? e.FromBareJID : e.NickName,
								IsThing = false
							};

							await Database.Insert(Info);
						}
						else if (!Info.AllowSubscriptionFrom.HasValue || Info.AllowSubscriptionFrom.Value)
						{
							Info.AllowSubscriptionFrom = false;
							await Database.Update(Info);
						}

						if (ReportOrBlock == ReportOrBlockAction.Report)
						{
							ReportTypeViewModel ReportTypeViewModel = new(e.FromBareJID);
							ReportTypePopup ReportTypePopup = new(ReportTypeViewModel);

							await ServiceRef.PopupService.PushAsync(ReportTypePopup);
							ReportingReason? ReportType = await ReportTypeViewModel.Result;

							if (ReportType.HasValue)
							{
								TaskCompletionSource<bool> Result = new();

								await this.abuseClient.BlockJID(e.FromBareJID, ReportType.Value, (sender2, e2) =>
								{
									Result.TrySetResult(e.Ok);
									return Task.CompletedTask;
								}, null);

								await Result.Task;
							}
						}
					}
					break;

				case PresenceRequestAction.Ignore:
				default:
					break;
			}

			await this.OnPresenceSubscribe.Raise(this, e);
		}

		/// <summary>
		/// Handles a request from a person who wants to add the user. A blocked person is turned down, and someone the user
		/// has asked to add, or already lets see them online, is accepted. So is someone the user said yes to when sharing their
		/// ID with them, if the request carries their own checked ID (<see cref="ContactRequests.TryAcceptPairedAsync"/>).
		/// Anyone else waits in the requests list, without interrupting the user, until the user answers.
		/// </summary>
		private async Task HandleContactRequestAsync(PresenceEventArgs e, LegalIdentity? RemoteIdentity, string Name)
		{
			Contact? Card = await ContactStore.FindByChatAddressAsync(e.FromBareJID);

			if (Card?.IsBlocked ?? false)
			{
				await e.Decline();
				return;
			}

			if (ContactRequests.IsAcceptedWithoutAsking(this.XmppClient[e.FromBareJID], Card))
			{
				await e.Accept();
				await ContactStore.AddOrUpdateAsync(e.FromBareJID, RemoteIdentity, Name);
				await ContactRequests.RemoveAsync(e.FromBareJID);
				return;
			}

			if (await ContactRequests.TryAcceptPairedAsync(e, e.FromBareJID, RemoteIdentity, Name))
				return;

			string? PhotoFile = null;

			if (RemoteIdentity?.Attachments is not null)
			{
				(PhotoFile, _, _) = await PhotosLoader.LoadPhotoAsTemporaryFile(RemoteIdentity,
					Constants.QrCode.DefaultImageWidth, Constants.QrCode.DefaultImageHeight);
			}

			await ContactRequests.AddAsync(new ContactRequest(e.FromBareJID, Name, RemoteIdentity, PhotoFile, DateTime.UtcNow, e));

			// The user may have said yes while the request was being added, and a yes looks only at requests that already wait.
			await ContactRequests.AcceptWaitingIfPairedAsync(e.FromBareJID);
		}

		/// <inheritdoc/>
		public async Task<bool> ReportAsync(string BareJid, ReportingReason Reason)
		{
			if (this.abuseClient is null)
				return false;

			TaskCompletionSource<bool> Result = new();

			await this.abuseClient.BlockJID(BareJid, Reason, (Sender, e) =>
			{
				Result.TrySetResult(e.Ok);
				return Task.CompletedTask;
			}, null);

			return await Result.Task;
		}

		private async Task XmppClient_OnPresenceUnsubscribed(object? Sender, PresenceEventArgs e)
		{
			ContactInfo ContactInfo = await ContactInfo.FindByBareJid(e.FromBareJID);
			if ((ContactInfo is not null) && ContactInfo.AllowSubscriptionFrom.HasValue && ContactInfo.AllowSubscriptionFrom.Value)
			{
				ContactInfo.AllowSubscriptionFrom = null;
				await Database.Update(ContactInfo);
			}

			await this.OnPresenceUnsubscribed.Raise(this, e);
		}

		#endregion

		#region IQ Stanzas (Information Query)

		/// <summary>
		/// Performs an asynchronous IQ Set request/response operation.
		/// </summary>
		/// <param name="To">Destination address</param>
		/// <param name="Xml">XML to embed into the request.</param>
		/// <returns>Response XML element.</returns>
		/// <exception cref="TimeoutException">If a timeout occurred.</exception>
		/// <exception cref="XmppException">If an IQ error is returned.</exception>
		public Task<XmlElement> IqSetAsync(string To, string Xml)
		{
			return this.XmppClient.IqSetAsync(To, Xml);
		}

		/// <summary>
		/// Reference to XMPP Client. If no such client is available, an exception is thrown.
		/// </summary>
		private XmppClient XmppClient
		{
			get
			{
				if (this.xmppClient is null)
					throw new Exception("Not connected to XMPP network.");

				return this.xmppClient;
			}
		}

		#endregion

		#region Messages

		/// <summary>
		/// Sends a message
		/// </summary>
		/// <param name="QoS">Quality of Service level of message.</param>
		/// <param name="Type">Type of message to send.</param>
		/// <param name="Id">Message ID</param>
		/// <param name="To">Destination address</param>
		/// <param name="CustomXml">Custom XML</param>
		/// <param name="Body">Body text of chat message.</param>
		/// <param name="Subject">Subject</param>
		/// <param name="Language">Language used.</param>
		/// <param name="ThreadId">Thread ID</param>
		/// <param name="ParentThreadId">Parent Thread ID</param>
		/// <param name="DeliveryCallback">Callback to call when message has been sent, or failed to be sent.</param>
		/// <param name="State">State object to pass on to the callback method.</param>
		public void SendMessage(QoSLevel QoS, Waher.Networking.XMPP.MessageType Type, string Id, string To, string CustomXml, string Body,
			string Subject, string Language, string ThreadId, string ParentThreadId, EventHandlerAsync<DeliveryEventArgs>? DeliveryCallback, object? State)
		{
			this.XmppClient.SendMessage(QoS, Type, Id, To, CustomXml, Body, Subject, Language, ThreadId, ParentThreadId, DeliveryCallback, State);
			//TODO: ENABLE E2E
		}

		private Task XmppClient_OnNormalMessage(object? Sender, MessageEventArgs e)
		{
			Log.Warning("Unhandled message received.", e.To, e.From,
				new KeyValuePair<string, object?>("Stanza", e.Message.OuterXml));

			return Task.CompletedTask;
		}

		private async Task XmppClient_OnChatMessage(object? Sender, MessageEventArgs e)
		{
			string RemoteBareJid = e.FromBareJID;

			foreach (XmlNode N in e.Message.ChildNodes)
			{
				if (N is XmlElement E &&
					E.LocalName == "qlRef" &&
					E.NamespaceURI == XmppClient.NamespaceQuickLogin &&
					AttachedIdRules.IsPlainDomain(e.FromBareJID))
				{
					LegalIdentity? RemoteIdentity = null;

					foreach (XmlNode N2 in E.ChildNodes)
					{
						if (N2 is XmlElement E2 &&
							E2.LocalName == "identity" &&
							E2.NamespaceURI == ContractsClient.NamespaceLegalIdentitiesCurrent)
						{
							RemoteIdentity = LegalIdentity.Parse(E2);
							break;
						}
					}

					if (RemoteIdentity is null)
						continue;

					// Validated without its attachments, which could make the phone sign for any server, and with its provider's key
					// only as the provider itself gave it. The message is filed under the ID's address only when it comes from the
					// ID's provider or the server of that address, and the ID is genuine. Otherwise it stays under the address it
					// came from.
					IdentityStatus Status = await this.ValidateIdentity(RemoteIdentity);
					string Jid = RemoteIdentity.GetJid();

					if (AttachedIdRules.AcceptsQuickLoginReference(e.FromBareJID, Status == IdentityStatus.Valid, RemoteIdentity.Id,
						RemoteIdentity.Provider, Jid, XML.Attribute(E, "bareJid", string.Empty)))
					{
						RemoteBareJid = Jid;
					}
					else
					{
						Log.Warning("Quick-login reference not accepted. The message is filed under its sender.",
							new KeyValuePair<string, object?>("Identity", RemoteIdentity.Id),
							new KeyValuePair<string, object?>("From", e.FromBareJID),
							new KeyValuePair<string, object?>("Status", Status));
					}
				}
			}

			Contact? Card = await ContactStore.FindByChatAddressAsync(RemoteBareJid);
			if (Card is not null && Card.IsBlocked)
			{
				Log.Notice("Message from a blocked contact dropped.", new KeyValuePair<string, object?>("From", RemoteBareJid));
				return;
			}

			ChatState? State = ChatSender.GetChatState(e.Message);
			if (State.HasValue)
				ChatEvents.AddChatStatePeer(RemoteBareJid);

			string FriendlyName = Card is not null && !string.IsNullOrEmpty(Card.DisplayName) ? Card.DisplayName :
				(await ContactInfo.FindByBareJid(RemoteBareJid))?.FriendlyName ?? RemoteBareJid;
			string? ReplaceObjectId = null;

			ChatMessage Message = new()
			{
				Created = DateTime.UtcNow,
				RemoteBareJid = RemoteBareJid,
				RemoteObjectId = e.Id,
				MessageType = NeuroAccessMaui.UI.Pages.Contacts.Chat.MessageType.Received,
				Html = string.Empty,
				PlainText = e.Body,
				Markdown = string.Empty
			};

			foreach (XmlNode N in e.Message.ChildNodes)
			{
				if (N is XmlElement E)
				{
					switch (N.LocalName)
					{
						case "content":
							if (E.NamespaceURI == "urn:xmpp:content")
							{
								string Type = XML.Attribute(E, "type");

								switch (Type)
								{
									case "text/markdown":
										Message.Markdown = E.InnerText;
										break;

									case "text/plain":
										Message.PlainText = E.InnerText;
										break;

									case "text/html":
										Message.Html = E.InnerText;
										break;
								}
							}
							break;

						case "html":
							if (E.NamespaceURI == "http://jabber.org/protocol/xhtml-im")
							{
								string Html = E.InnerXml;

								int i = Html.IndexOf("<body", StringComparison.OrdinalIgnoreCase);
								if (i >= 0)
								{
									i = Html.IndexOf('>', i + 5);
									if (i >= 0)
										Html = Html[(i + 1)..].TrimStart();

									i = Html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
									if (i >= 0)
										Html = Html[..i].TrimEnd();
								}

								Message.Html = Html;
							}
							break;

						case "replace":
							if (E.NamespaceURI == "urn:xmpp:message-correct:0")
								ReplaceObjectId = XML.Attribute(E, "id");
							break;

						case "delay":
							if (E.NamespaceURI == PubSubClient.NamespaceDelayedDelivery &&
								E.HasAttribute("stamp") &&
								XML.TryParse(E.GetAttribute("stamp"), out DateTime Timestamp2))
							{
								Message.Created = Timestamp2.ToUniversalTime();
							}
							break;
					}
				}
			}

			if (string.IsNullOrWhiteSpace(Message.PlainText) &&
				string.IsNullOrWhiteSpace(Message.Markdown) &&
				string.IsNullOrWhiteSpace(Message.Html))
			{
				// Only a chat state, such as that the other party is writing. Nothing to store.
				if (State.HasValue)
					ChatEvents.OnChatState(RemoteBareJid, State.Value);

				return;
			}

			if (!string.IsNullOrEmpty(Message.Markdown))
			{
				try
				{
					MarkdownSettings Settings = new()
					{
						AllowScriptTag = false,
						EmbedEmojis = false,    // TODO: Emojis
						AudioAutoplay = false,
						AudioControls = false,
						ParseMetaData = false,
						VideoAutoplay = false,
						VideoControls = false
					};

					MarkdownDocument Doc = await MarkdownDocument.CreateAsync(Message.Markdown, Settings);

					if (string.IsNullOrEmpty(Message.PlainText))
						Message.PlainText = (await Doc.GeneratePlainText()).Trim();

					if (string.IsNullOrEmpty(Message.Html))
						Message.Html = HtmlDocument.GetBody(await Doc.GenerateHTML());
				}
				catch (Exception ex)
				{
					ServiceRef.LogService.LogException(ex);
					Message.Markdown = string.Empty;
				}
			}

			if (string.IsNullOrEmpty(ReplaceObjectId))
				await Database.Insert(Message);
			else
			{
				ChatMessage Old = await Database.FindFirstIgnoreRest<ChatMessage>(new FilterAnd(
					new FilterFieldEqualTo("RemoteBareJid", RemoteBareJid),
					new FilterFieldEqualTo("RemoteObjectId", ReplaceObjectId)));

				if (Old is null)
				{
					ReplaceObjectId = null;
					await Database.Insert(Message);
				}
				else
				{
					Old.Updated = Message.Created;
					Old.Html = Message.Html;
					Old.PlainText = Message.PlainText;
					Old.Markdown = Message.Markdown;

					await Database.Update(Old);

					Message = Old;
				}
			}

			ChatEvents.OnMessageStored(Message, !string.IsNullOrEmpty(ReplaceObjectId));

			if (State.HasValue)
				ChatEvents.OnChatState(RemoteBareJid, State.Value);

			if (ChatEvents.IsChatVisible(RemoteBareJid) || await ConversationStore.IsMutedAsync(RemoteBareJid))
				return;

			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					string Title = ServiceRef.Localizer[nameof(AppResources.NotificationChatTitle), FriendlyName];
					string Body = ServiceRef.Localizer[nameof(AppResources.NotificationChatBody)];

					NotificationIntent Intent = new()
					{
						Channel = Constants.PushChannels.Messages,
						Title = Title,
						Body = Body,
						Action = NotificationAction.OpenChat,
						EntityId = RemoteBareJid,
						CorrelationId = RemoteBareJid,
						Presentation = NotificationPresentation.StoreOnly
					};

					await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().AddAsync(Intent, NotificationSource.Xmpp, null, CancellationToken.None);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});
		}

		/// <summary>
		/// Marks a sent chat message as delivered, when the other party confirms that it arrived (XEP-0184).
		/// </summary>
		private async Task XmppClient_OnReceiptReceived(object? Sender, MessageEventArgs e)
		{
			try
			{
				string Id = XML.Attribute(e.Content, "id");
				if (string.IsNullOrEmpty(Id))
					Id = e.Id;

				if (!Guid.TryParse(Id, out _))
					return;

				ChatMessage? Message = await Database.TryLoadObject<ChatMessage>(Id);

				if (Message is null ||
					Message.MessageType != NeuroAccessMaui.UI.Pages.Contacts.Chat.MessageType.Sent ||
					Message.Delivered != DateTime.MinValue ||
					!string.Equals(Message.RemoteBareJid?.Value, e.FromBareJID, StringComparison.OrdinalIgnoreCase))
				{
					return;
				}

				Message.Delivered = DateTime.UtcNow;
				await Database.Update(Message);

				ChatEvents.OnMessageDelivered(Message);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Receives a review message about one of the user's applications: the automatic result of an application, or the
		/// answer of a review service the user chose. The KYC service decides which it is (<see cref="KycReviewRouting"/>), so
		/// a service that could not confirm the user never replaces the automatic result or turns the application down. The
		/// whole result is kept, also what was confirmed, and it names the application it is for.
		/// </summary>
		/// <param name="Sender">The contracts client.</param>
		/// <param name="e">The message.</param>
		/// <returns>A completed task; the message is handled on the main thread.</returns>
		private Task ContractsClient_ClientMessage(object? Sender, ClientMessageEventArgs e)
		{
			string Message = (e.Body ?? string.Empty).Trim();

			if (!string.IsNullOrEmpty(e.Code))
			{
				try
				{
					string Key = "ClientMessage" + e.Code;
					string LocalizedMessage = ServiceRef.Localizer[Key, false];

					if (!string.IsNullOrEmpty(LocalizedMessage) && !LocalizedMessage.Equals(Key, StringComparison.Ordinal))
						Message = LocalizedMessage;
				}
				catch (Exception)
				{
					// Ignore localization lookup issues.
				}
			}

			ApplicationReview? Review = BuildApplicationReview(e, Message);
			string SenderBareJid = e.FromBareJID;
			bool FromLegalComponent = !string.IsNullOrEmpty(SenderBareJid) &&
				string.Equals(SenderBareJid, this.ContractsClient?.ComponentAddress, StringComparison.OrdinalIgnoreCase);

			if (Review is null || string.IsNullOrWhiteSpace(Review.ApplicationId))
			{
				// The server names the application in every review; one that names none, or holds nothing, is not kept.
				ServiceRef.LogService.LogWarning("A review message that names no application is not kept.",
					new KeyValuePair<string, object?>("Sender", SenderBareJid ?? string.Empty),
					new KeyValuePair<string, object?>("Code", e.Code));
				return Task.CompletedTask;
			}

			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					// A review of the application for a new ID after a change of the phone number or email address says why it
					// was turned down. It belongs to no ID application form.
					if (FromLegalComponent && await ContactChangeService.KeepReviewAsync(Review))
						return;

					KycReviewRoute Route = await ServiceRef.KycService.ReceiveApplicationReviewAsync(Review, SenderBareJid, FromLegalComponent);

					// The form shows what the automatic result names, only when it shows that very application.
					if (Route == KycReviewRoute.AutomaticResult &&
						ServiceRef.NavigationService.CurrentPage is KycProcessPage Page &&
						Page.BindingContext is KycProcessViewModel Vm &&
						Vm.ShowsApplication(Review.ApplicationId))
					{
						await Vm.ApplyApplicationReviewAsync(Review);
					}
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});

			return Task.CompletedTask;
		}

		#endregion

		/// <summary>
		/// Keeps the whole result of a review the server sends: what is wrong, what was confirmed and what is still open,
		/// values a service found, errors, and the application it is for.
		/// </summary>
		/// <param name="e">The message.</param>
		/// <param name="Message">The message's text, localized when the app knows its code.</param>
		/// <returns>The review, or null when the message holds nothing.</returns>
		private static ApplicationReview? BuildApplicationReview(ClientMessageEventArgs e, string Message)
		{
			try
			{
				ApplicationReview Candidate = new()
				{
					Message = Message,
					Code = e.Code,
					ReceivedUtc = DateTime.UtcNow,
					ApplicationId = string.IsNullOrWhiteSpace(e.LegalId) ? null : e.LegalId.Trim()
				};

				List<string> InvalidClaimNames = [];
				List<ApplicationReviewClaimDetail> InvalidClaimDetailList = [];

				foreach (InvalidClaim InvalidClaim in e.InvalidClaims ?? Array.Empty<InvalidClaim>())
				{
					if (InvalidClaim is null || string.IsNullOrWhiteSpace(InvalidClaim.Claim))
						continue;

					string ClaimValue = InvalidClaim.Claim.Trim();
					InvalidClaimNames.Add(ClaimValue);
					InvalidClaimDetailList.Add(new ApplicationReviewClaimDetail(
						ClaimValue,
						InvalidClaim.Reason ?? string.Empty,
						InvalidClaim.ReasonLanguage,
						InvalidClaim.ReasonCode,
						InvalidClaim.Service ?? string.Empty));
				}

				Candidate.InvalidClaims = [.. InvalidClaimNames];
				Candidate.InvalidClaimDetails = [.. InvalidClaimDetailList];

				List<string> InvalidPhotoNames = [];
				List<ApplicationReviewPhotoDetail> InvalidPhotoDetailList = [];

				foreach (InvalidPhoto InvalidPhoto in e.InvalidPhotos ?? Array.Empty<InvalidPhoto>())
				{
					if (InvalidPhoto is null || string.IsNullOrWhiteSpace(InvalidPhoto.FileName))
						continue;

					string FileName = InvalidPhoto.FileName.Trim();
					string FileNameWithoutExtension = (Path.GetFileNameWithoutExtension(FileName) ?? string.Empty).Trim();
					string DisplayName = FileNameWithoutExtension.Length == 0 ? FileName : FileNameWithoutExtension;

					InvalidPhotoNames.Add(DisplayName);
					InvalidPhotoDetailList.Add(new ApplicationReviewPhotoDetail(
						FileName,
						DisplayName,
						InvalidPhoto.Reason ?? string.Empty,
						InvalidPhoto.ReasonLanguage,
						InvalidPhoto.ReasonCode,
						InvalidPhoto.Service ?? string.Empty));
				}

				Candidate.InvalidPhotos = [.. InvalidPhotoNames];
				Candidate.InvalidPhotoDetails = [.. InvalidPhotoDetailList];

				Candidate.UnvalidatedClaims = Cleaned(e.UnvalidatedClaims);
				Candidate.UnvalidatedPhotos = Cleaned(e.UnvalidatedPhotos);
				Candidate.ValidatedClaims = Cleaned((e.ValidClaims ?? Array.Empty<ValidClaim>()).Select(Claim => Claim?.Claim));
				Candidate.ValidatedPhotos = Cleaned((e.ValidPhotos ?? Array.Empty<ValidPhoto>()).Select(Photo => Photo?.FileName));

				Candidate.Errors = [.. (e.ValidationErrors ?? Array.Empty<ValidationError>())
					.Where(Error => Error is not null)
					.Select(Error => new ApplicationReviewError(Error.ErrorType.ToString(), Error.ErrorMessage ?? string.Empty, Error.ErrorCode,
						ServiceNameOf(Error.Service), Error.ErrorLanguage))];

				bool HasMeaningfulData =
					!string.IsNullOrEmpty(Candidate.Message) ||
					!string.IsNullOrEmpty(Candidate.Code) ||
					Candidate.InvalidClaims.Length > 0 ||
					Candidate.InvalidPhotos.Length > 0 ||
					Candidate.UnvalidatedClaims.Length > 0 ||
					Candidate.UnvalidatedPhotos.Length > 0 ||
					Candidate.ValidatedClaims.Length > 0 ||
					Candidate.ValidatedPhotos.Length > 0 ||
					Candidate.Errors.Length > 0;

				return HasMeaningfulData ? Candidate : null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Trims names in a review, and drops empty and repeated ones.
		/// </summary>
		/// <param name="Values">The names, if any.</param>
		/// <returns>The names kept.</returns>
		private static string[] Cleaned(IEnumerable<string?>? Values)
		{
			if (Values is null)
				return [];

			return [.. Values
				.Select(Value => Value?.Trim() ?? string.Empty)
				.Where(Value => Value.Length > 0)
				.Distinct(StringComparer.OrdinalIgnoreCase)];
		}

		/// <summary>
		/// Gets the name a review gives for the service that reported something.
		/// </summary>
		/// <param name="Service">The service, as the review names it.</param>
		/// <returns>The name, or null when the review names none.</returns>
		private static string? ServiceNameOf(object? Service)
		{
			string? Name = Service?.ToString()?.Trim();
			return string.IsNullOrEmpty(Name) ? null : Name;
		}

		#region Presence

		private async Task XmppClient_OnPresence(object? Sender, PresenceEventArgs e)
		{
			await this.OnPresence.Raise(this, e);
		}

		/// <summary>
		/// Event raised when a new presence stanza has been received.
		/// </summary>
		public event EventHandlerAsync<PresenceEventArgs>? OnPresence;

		/// <summary>
		/// Event raised when a new presence subscription request has been received.
		/// </summary>
		public event EventHandlerAsync<PresenceEventArgs>? OnPresenceSubscribe;

		/// <summary>
		/// Event raised when a presence subscription has been revoked.
		/// </summary>
		public event EventHandlerAsync<PresenceEventArgs>? OnPresenceUnsubscribed;

		/// <summary>
		/// Requests subscription of presence information from a contact.
		/// </summary>
		/// <param name="BareJid">Bare JID of contact.</param>
		/// <returns>A task that completes when the request has been written to the connection, and fails if it could not be.</returns>
		public Task RequestPresenceSubscription(string BareJid)
		{
			return this.XmppClient.RequestPresenceSubscription(BareJid);
		}

		/// <summary>
		/// Requests subscription of presence information from a contact.
		/// </summary>
		/// <param name="BareJid">Bare JID of contact.</param>
		/// <param name="CustomXml">Custom XML to include in the subscription request.</param>
		/// <returns>A task that completes when the request has been written to the connection, and fails if it could not be.</returns>
		public Task RequestPresenceSubscription(string BareJid, string CustomXml)
		{
			return this.XmppClient.RequestPresenceSubscription(BareJid, CustomXml);
		}

		/// <summary>
		/// Requests unssubscription of presence information from a contact.
		/// </summary>
		/// <param name="BareJid">Bare JID of contact.</param>
		public void RequestPresenceUnsubscription(string BareJid)
		{
			this.XmppClient.RequestPresenceUnsubscription(BareJid);
		}

		/// <summary>
		/// Requests a previous presence subscription request revoked.
		/// </summary>
		/// <param name="BareJid">Bare JID of contact.</param>
		public void RequestRevokePresenceSubscription(string BareJid)
		{
			this.XmppClient.RequestRevokePresenceSubscription(BareJid);
		}

		#endregion

		#region Roster

		/// <summary>
		/// Items in the roster.
		/// </summary>
		public RosterItem[] Roster => this.xmppClient?.Roster ?? [];

		/// <summary>
		/// Gets a roster item.
		/// </summary>
		/// <param name="BareJid">Bare JID of roster item.</param>
		/// <returns>Roster item, if found, or null, if not available.</returns>
		public RosterItem? GetRosterItem(string BareJid)
		{
			return this.XmppClient?.GetRosterItem(BareJid);
		}

		/// <summary>
		/// Adds an item to the roster. If an item with the same Bare JID is found in the roster, that item is updated.
		/// </summary>
		/// <param name="Item">Item to add.</param>
		public void AddRosterItem(RosterItem Item)
		{
			SafeFireAndForget(this.XmppClient.AddRosterItem(Item));
		}

		/// <summary>
		/// Removes an item from the roster.
		/// </summary>
		/// <param name="BareJid">Bare JID of the roster item.</param>
		public void RemoveRosterItem(string BareJid)
		{
			SafeFireAndForget(this.XmppClient.RemoveRosterItem(BareJid));
		}

		private async Task XmppClient_OnRosterItemAdded(object? Sender, RosterItem Item)
		{
			if (ReferenceEquals(Sender, this.xmppClient))
				_ = ContactStore.SyncAsync(Item);

			await this.OnRosterItemAdded.Raise(this, Item);
		}

		/// <summary>
		/// Event raised when a roster item has been added to the roster.
		/// </summary>
		public event EventHandlerAsync<RosterItem>? OnRosterItemAdded;

		private async Task XmppClient_OnRosterItemUpdated(object? Sender, RosterItem Item)
		{
			if (ReferenceEquals(Sender, this.xmppClient))
				_ = ContactStore.SyncAsync(Item);

			await this.OnRosterItemUpdated.Raise(this, Item);
		}

		/// <summary>
		/// Event raised when a roster item has been updated in the roster.
		/// </summary>
		public event EventHandlerAsync<RosterItem>? OnRosterItemUpdated;

		private async Task XmppClient_OnRosterItemRemoved(object? Sender, RosterItem Item)
		{
			if (ReferenceEquals(Sender, this.xmppClient))
				_ = ContactStore.SyncAsync(Item, Removed: true);

			await this.OnRosterItemRemoved.Raise(this, Item);
		}

		/// <summary>
		/// Event raised when a roster item has been removed from the roster.
		/// </summary>
		public event EventHandlerAsync<RosterItem>? OnRosterItemRemoved;

		#endregion

		#region Push Notification

		/// <summary>
		/// If push notification is supported.
		/// </summary>
		public bool SupportsPushNotification => this.pushNotificationClient is not null;


		/// <summary>
		/// Reference to the Push-notification client.
		/// </summary>
		private PushNotificationClient PushNotificationClient
		{
			get
			{
				if (this.pushNotificationClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.PushNotificationServiceNotFound)]);

				return this.pushNotificationClient;
			}
		}

		/// <summary>
		/// Registers a new token.
		/// </summary>
		/// <param name="TokenInformation">Token information.</param>
		/// <returns>If token could be registered.</returns>
		public async Task<bool> NewPushNotificationToken(TokenInformation TokenInformation)
		{
			// TODO: Check if started

			if (this.pushNotificationClient is null || !this.IsOnline || string.IsNullOrEmpty(TokenInformation.Token))
				return false;
			else
			{
				await this.ReportNewPushNotificationToken(TokenInformation.Token, TokenInformation.Service, TokenInformation.ClientType);

				return true;
			}
		}

		/// <summary>
		/// Reports a new push-notification token to the broker.
		/// </summary>
		/// <param name="Token">Token</param>
		/// <param name="Service">Service used</param>
		/// <param name="ClientType">Client type.</param>
		public Task ReportNewPushNotificationToken(string Token, PushMessagingService Service, ClientType ClientType)
		{
			return this.PushNotificationClient.NewTokenAsync(Token, Service, ClientType);
		}

		/// <summary>
		/// Clears configured push notification rules in the broker.
		/// </summary>
		public Task ClearPushNotificationRules()
		{
			return this.PushNotificationClient.ClearRulesAsync();
		}

		/// <summary>
		/// Adds a push-notification rule in the broker.
		/// </summary>
		/// <param name="MessageType">Type of message</param>
		/// <param name="LocalName">Local name of content element</param>
		/// <param name="Namespace">Namespace of content element</param>
		/// <param name="Channel">Push-notification channel</param>
		/// <param name="MessageVariable">Variable to receive message stanza</param>
		/// <param name="PatternMatchingScript">Pattern matching script</param>
		/// <param name="ContentScript">Content script</param>
		public Task AddPushNotificationRule(Waher.Networking.XMPP.MessageType MessageType, string LocalName, string Namespace,
			string Channel, string MessageVariable, string PatternMatchingScript, string ContentScript)
		{
			return this.PushNotificationClient.AddRuleAsync(MessageType, LocalName, Namespace, Channel, MessageVariable,
				PatternMatchingScript, ContentScript);
		}

		#endregion

		#region Tokens

		/// <summary>
		/// Gets a token for use with APIs that are either distributed or use different
		/// protocols, when the client needs to authenticate itself using the current
		/// XMPP connection.
		/// </summary>
		/// <param name="Seconds">Number of seconds for which the token should be valid.</param>
		/// <returns>Token, if able to get a token, or null otherwise.</returns>
		public async Task<string?> GetApiToken(int Seconds)
		{
			DateTime Now = DateTime.UtcNow;

			if (!string.IsNullOrEmpty(this.token) &&
				this.tokenValiditySeconds >= Seconds &&
				Now.Subtract(this.tokenCreated).TotalSeconds < this.tokenValiditySeconds - 10)
			{
				return this.token;
			}

			if (!this.IsOnline)
			{
				if (!await this.WaitForConnectedState(TimeSpan.FromSeconds(20)))
					return this.token;
			}

			if (this.httpxClient is null)
				throw new Exception("Not connected to XMPP network.");

			this.token = await this.httpxClient.GetJwtTokenAsync(Seconds);
			this.tokenCreated = DateTime.UtcNow;
			this.tokenValiditySeconds = string.IsNullOrEmpty(this.token) ? 0 : Seconds;

			return this.token;
		}

		/// <summary>
		/// Performs an HTTP POST to a protected API on the server, over the current XMPP connection,
		/// authenticating the client using the credentials already provided over XMPP.
		/// </summary>
		/// <param name="LocalResource">Local Resource on the server to POST to.</param>
		/// <param name="Data">Data to post. This will be encoded using encoders in the type inventory.</param>
		/// <param name="Headers">Headers to provide in the POST.</param>
		/// <returns>Decoded response from the resource.</returns>
		/// <exception cref="Exception">Any communication error will be handle by raising the corresponding exception.</exception>
		public async Task<object> PostToProtectedApi(string LocalResource, object Data, params KeyValuePair<string, string>[] Headers)
		{
			StringBuilder Url = new();

			if (this.IsOnline)
				Url.Append("httpx://");
			else if (!string.IsNullOrEmpty(this.token))     // Token needs to be retrieved regularly when connected, if protected APIs are to be used when disconnected or during connection.
			{
				Url.Append("https://");

				KeyValuePair<string, string> Authorization = new("Authorization", "Bearer " + this.token);

				if (Headers is null)
					Headers = [Authorization];
				else
				{
					int c = Headers.Length;

					Array.Resize(ref Headers, c + 1);
					Headers[c] = Authorization;
				}
			}
			else
				throw new IOException("No connection and no token available for call to protect API.");

			Url.Append(ServiceRef.TagProfile.Domain);
			Url.Append(LocalResource);

			ContentResponse Response = await InternetContent.PostAsync(new Uri(Url.ToString()), Data, Headers);
			Response.AssertOk();

			return Response.Decoded;
		}

		#endregion

		#region HTTP File Upload

		/// <summary>
		/// Reference to HTTP File Upload client, with a check that one is created.
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		private HttpFileUploadClient FileUploadClient
		{
			get
			{
				if (this.fileUploadClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.FileUploadServiceNotFound)]);

				return this.fileUploadClient;
			}
		}

		/// <summary>
		/// Returns <c>true</c> if file upload is supported, <c>false</c> otherwise.
		/// </summary>
		public bool FileUploadIsSupported
		{
			get
			{
				try
				{
					return ServiceRef.TagProfile.FileUploadIsSupported &&
						this.fileUploadClient is not null &&
						this.fileUploadClient.HasSupport;
				}
				catch (Exception ex)
				{
					ServiceRef.LogService.LogException(ex);
					return false;
				}
			}
		}

		/// <summary>
		/// Uploads a file to the upload component.
		/// </summary>
		/// <param name="FileName">Name of file.</param>
		/// <param name="ContentType">Internet content type.</param>
		/// <param name="ContentSize">Size of content.</param>
		public Task<HttpFileUploadEventArgs> RequestUploadSlotAsync(string FileName, string ContentType, long ContentSize)
		{
			return this.FileUploadClient.RequestUploadSlotAsync(FileName, ContentType, ContentSize);
		}


		#endregion

		#region Personal Eventing Protocol (PEP)

		private readonly LinkedList<KeyValuePair<Type, EventHandlerAsync<PersonalEventNotificationEventArgs>>> pepHandlers = new();

		/// <summary>
		/// Reference to Personal Eventing Protocol (PEP) client, with a check that one is created.
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		private PepClient PepClient
		{
			get
			{
				if (this.pepClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.PepServiceNotFound)]);

				return this.pepClient;
			}
		}

		/// <summary>
		/// Registers an event handler of a specific type of personal events.
		/// </summary>
		/// <param name="PersonalEventType">Type of personal event.</param>
		/// <param name="Handler">Event handler.</param>
		public void RegisterPepHandler(Type PersonalEventType, EventHandlerAsync<PersonalEventNotificationEventArgs> Handler)
		{
			lock (this.pepHandlers)
			{
				this.pepHandlers.AddLast(new KeyValuePair<Type, EventHandlerAsync<PersonalEventNotificationEventArgs>>(PersonalEventType, Handler));
			}

			this.PepClient.RegisterHandler(PersonalEventType, Handler);
		}

		/// <summary>
		/// Unregisters an event handler of a specific type of personal events.
		/// </summary>
		/// <param name="PersonalEventType">Type of personal event.</param>
		/// <param name="Handler">Event handler.</param>
		/// <returns>If the event handler was found and removed.</returns>
		public bool UnregisterPepHandler(Type PersonalEventType, EventHandlerAsync<PersonalEventNotificationEventArgs> Handler)
		{
			lock (this.pepHandlers)
			{
				LinkedListNode<KeyValuePair<Type, EventHandlerAsync<PersonalEventNotificationEventArgs>>>? Node = this.pepHandlers.First;

				while (Node is not null)
				{
					if (Node.Value.Key == PersonalEventType &&
						(Node.Value.Value.Target?.Equals(Handler.Target) ?? Handler.Target is null) &&
						Node.Value.Value.Method.Equals(Handler.Method))
					{
						this.pepHandlers.Remove(Node);
						break;
					}

					Node = Node.Next;
				}
			}

			return this.PepClient.UnregisterHandler(PersonalEventType, Handler);
		}

		private void ReregisterPepEventHandlers(PepClient PepClient)
		{
			lock (this.pepHandlers)
			{
				foreach (KeyValuePair<Type, EventHandlerAsync<PersonalEventNotificationEventArgs>> P in this.pepHandlers)
					PepClient.RegisterHandler(P.Key, P.Value);
			}
		}

		#endregion

		#region Thing Registries & Discovery

		/// <summary>
		/// Reference to thing registry client, with a check that one is created.
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		private ThingRegistryClient ThingRegistryClient
		{
			get
			{
				if (this.thingRegistryClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ThingRegistryServiceNotFound)]);

				return this.thingRegistryClient;
			}
		}

		/// <summary>
		/// JID of thing registry service.
		/// </summary>
		public string RegistryServiceJid => this.ThingRegistryClient.ThingRegistryAddress;

		/// <summary>
		/// Checks if a URI is a claim URI.
		/// </summary>
		/// <param name="DiscoUri">IoTDisco URI</param>
		/// <returns>If <paramref name="DiscoUri"/> is a claim URI.</returns>
		public bool IsIoTDiscoClaimURI(string DiscoUri)
		{
			return ThingRegistryClient.IsIoTDiscoClaimURI(DiscoUri);
		}

		/// <summary>
		/// Checks if a URI is a search URI.
		/// </summary>
		/// <param name="DiscoUri">IoTDisco URI</param>
		/// <returns>If <paramref name="DiscoUri"/> is a search URI.</returns>
		public bool IsIoTDiscoSearchURI(string DiscoUri)
		{
			return ThingRegistryClient.IsIoTDiscoSearchURI(DiscoUri);
		}

		/// <summary>
		/// Checks if a URI is a direct reference URI.
		/// </summary>
		/// <param name="DiscoUri">IoTDisco URI</param>
		/// <returns>If <paramref name="DiscoUri"/> is a direct reference URI.</returns>
		public bool IsIoTDiscoDirectURI(string DiscoUri)
		{
			return ThingRegistryClient.IsIoTDiscoDirectURI(DiscoUri);
		}

		/// <summary>
		/// Tries to decode an IoTDisco Claim URI (subset of all possible IoTDisco URIs).
		/// </summary>
		/// <param name="DiscoUri">IoTDisco URI</param>
		/// <param name="Tags">Decoded meta data tags.</param>
		/// <returns>If DiscoUri was successfully decoded.</returns>
		public bool TryDecodeIoTDiscoClaimURI(string DiscoUri, [NotNullWhen(true)] out MetaDataTag[]? Tags)
		{
			return ThingRegistryClient.TryDecodeIoTDiscoClaimURI(DiscoUri, out Tags);
		}

		/// <summary>
		/// Tries to decode an IoTDisco Search URI (subset of all possible IoTDisco URIs).
		/// </summary>
		/// <param name="DiscoUri">IoTDisco URI</param>
		/// <param name="Operators">Search operators.</param>
		/// <param name="RegistryJid">Registry Service JID</param>
		/// <returns>If the URI could be parsed.</returns>
		public bool TryDecodeIoTDiscoSearchURI(string DiscoUri, [NotNullWhen(true)] out SearchOperator[]? Operators,
			out string? RegistryJid)
		{
			RegistryJid = null;
			Operators = null;
			if (!ThingRegistryClient.TryDecodeIoTDiscoURI(DiscoUri, out IEnumerable<SearchOperator> Operators2))
				return false;

			List<SearchOperator> List = [];

			foreach (SearchOperator Operator in Operators2)
			{
				if (Operator.Name.Equals("R", StringComparison.OrdinalIgnoreCase))
				{
					if (!string.IsNullOrEmpty(RegistryJid))
						return false;

					if (Operator is not StringTagEqualTo StrEqOp)
						return false;

					RegistryJid = StrEqOp.Value;
				}
				else
					List.Add(Operator);
			}

			Operators = [.. List];

			return true;
		}

		/// <summary>
		/// Tries to decode an IoTDisco Direct Reference URI (subset of all possible IoTDisco URIs).
		/// </summary>
		/// <param name="DiscoUri">IoTDisco URI</param>
		/// <param name="Jid">JID of device</param>
		/// <param name="SourceId">Optional Source ID of device, or null if none.</param>
		/// <param name="NodeId">Optional Node ID of device, or null if none.</param>
		/// <param name="PartitionId">Optional Partition ID of device, or null if none.</param>
		/// <param name="Tags">Decoded meta data tags.</param>
		/// <returns>If the URI could be parsed.</returns>
		public bool TryDecodeIoTDiscoDirectURI(string DiscoUri, [NotNullWhen(true)] out string? Jid, out string? SourceId, out string? NodeId,
			out string? PartitionId, [NotNullWhen(true)] out MetaDataTag[]? Tags)
		{
			Jid = null;
			SourceId = null;
			NodeId = null;
			PartitionId = null;

			if (!ThingRegistryClient.TryDecodeIoTDiscoURI(DiscoUri, out IEnumerable<SearchOperator> Operators2))
			{
				Tags = null;
				return false;
			}

			List<MetaDataTag> TagsFound = [];

			foreach (SearchOperator Operator in Operators2)
			{
				if (Operator is StringTagEqualTo S)
				{
					switch (S.Name.ToUpper(CultureInfo.InvariantCulture))
					{
						case Constants.XmppProperties.Jid:
							Jid = S.Value;
							break;

						case Constants.XmppProperties.SourceId:
							SourceId = S.Value;
							break;

						case Constants.XmppProperties.NodeId:
							NodeId = S.Value;
							break;

						case Constants.XmppProperties.Partition:
							PartitionId = S.Value;
							break;

						default:
							TagsFound.Add(new MetaDataStringTag(S.Name, S.Value));
							break;
					}
				}
				else if (Operator is NumericTagEqualTo N)
					TagsFound.Add(new MetaDataNumericTag(N.Name, N.Value));
				else
				{
					Tags = null;
					return false;
				}
			}

			Tags = [.. TagsFound];

			return !string.IsNullOrEmpty(Jid);
		}

		/// <summary>
		/// Claims a think in accordance with parameters defined in a iotdisco claim URI.
		/// </summary>
		/// <param name="DiscoUri">IoTDisco URI</param>
		/// <param name="MakePublic">If the device should be public in the thing registry.</param>
		/// <returns>Information about the thing, or error if unable.</returns>
		public Task<NodeResultEventArgs> ClaimThing(string DiscoUri, bool MakePublic)
		{
			if (!this.TryDecodeIoTDiscoClaimURI(DiscoUri, out MetaDataTag[]? Tags))
				throw new ArgumentException(ServiceRef.Localizer[nameof(AppResources.InvalidIoTDiscoClaimUri)], nameof(DiscoUri));

			TaskCompletionSource<NodeResultEventArgs> Result = new();

			this.ThingRegistryClient.Mine(MakePublic, Tags, (sender, e) =>
			{
				Result.TrySetResult(e);
				return Task.CompletedTask;
			}, null);

			return Result.Task;
		}

		/// <summary>
		/// Disowns a thing
		/// </summary>
		/// <param name="RegistryJid">Registry JID</param>
		/// <param name="ThingJid">Thing JID</param>
		/// <param name="SourceId">Source ID</param>
		/// <param name="Partition">Partition</param>
		/// <param name="NodeId">Node ID</param>
		/// <returns>If the thing was disowned</returns>
		public Task<bool> Disown(string RegistryJid, string ThingJid, string SourceId, string Partition, string NodeId)
		{
			TaskCompletionSource<bool> Result = new();

			this.ThingRegistryClient.Disown(RegistryJid, ThingJid, NodeId, SourceId, Partition, (sender, e) =>
			{
				Result.TrySetResult(e.Ok);
				return Task.CompletedTask;
			}, null);

			return Result.Task;
		}

		/// <summary>
		/// Searches for devices in accordance with settings in a iotdisco-URI.
		/// </summary>
		/// <param name="Offset">Start offset of list</param>
		/// <param name="MaxCount">Maximum number of items in response.</param>
		/// <param name="DiscoUri">iotdisco URI.</param>
		/// <returns>Devices found, Registry JID, and if more devices are available.</returns>
		public async Task<(SearchResultThing[], string?, bool)> Search(int Offset, int MaxCount, string DiscoUri)
		{
			if (!this.TryDecodeIoTDiscoSearchURI(DiscoUri, out SearchOperator[]? Operators, out string? RegistryJid))
				return (Array.Empty<SearchResultThing>(), RegistryJid, false);

			(SearchResultThing[] Things, bool More) = await this.Search(Offset, MaxCount, RegistryJid, Operators);

			return (Things, RegistryJid, More);
		}

		/// <summary>
		/// Searches for devices in accordance with settings in a iotdisco-URI.
		/// </summary>
		/// <param name="Offset">Start offset of list</param>
		/// <param name="MaxCount">Maximum number of items in response.</param>
		/// <param name="RegistryJid">Registry Service JID</param>
		/// <param name="Operators">Search operators.</param>
		/// <returns>Devices found, and if more devices are available.</returns>
		public Task<(SearchResultThing[], bool)> Search(int Offset, int MaxCount, string? RegistryJid, params SearchOperator[] Operators)
		{
			TaskCompletionSource<(SearchResultThing[], bool)> Result = new();

			this.ThingRegistryClient.Search(RegistryJid ?? ServiceRef.TagProfile.RegistryJid, Offset, MaxCount, Operators, (sender, e) =>
			{
				if (e.Ok)
					Result.TrySetResult((e.Things, e.More));
				else
					Result.TrySetException(e.StanzaError ?? new Exception("Unable to perform search."));

				return Task.CompletedTask;
			}, null);

			return Result.Task;
		}

		/// <summary>
		/// Searches for all devices in accordance with settings in a iotdisco-URI.
		/// </summary>
		/// <param name="DiscoUri">iotdisco URI.</param>
		/// <returns>Complete list of devices in registry matching the search operators, and the JID of the registry service.</returns>
		public async Task<(SearchResultThing[], string?)> SearchAll(string DiscoUri)
		{
			if (!this.TryDecodeIoTDiscoSearchURI(DiscoUri, out SearchOperator[]? Operators, out string? RegistryJid))
				return (Array.Empty<SearchResultThing>(), RegistryJid);

			SearchResultThing[] Things = await this.SearchAll(RegistryJid ?? ServiceRef.TagProfile.RegistryJid, Operators);

			return (Things, RegistryJid);
		}

		/// <summary>
		/// Searches for all devices in accordance with settings in a iotdisco-URI.
		/// </summary>
		/// <param name="RegistryJid">Registry Service JID</param>
		/// <param name="Operators">Search operators.</param>
		/// <returns>Complete list of devices in registry matching the search operators.</returns>
		public async Task<SearchResultThing[]> SearchAll(string? RegistryJid, params SearchOperator[] Operators)
		{
			(SearchResultThing[] Things, bool More) = await this.Search(0, Constants.BatchSizes.DeviceBatchSize, RegistryJid, Operators);
			if (!More)
				return Things;

			List<SearchResultThing> Result = [];
			int Offset = Things.Length;

			Result.AddRange(Things);

			while (More)
			{
				(Things, More) = await this.Search(Offset, Constants.BatchSizes.DeviceBatchSize, RegistryJid, Operators);
				Result.AddRange(Things);
				Offset += Things.Length;
			}

			return [.. Result];
		}

		#endregion

		#region Legal Identities

		/// <summary>
		/// Generates new keys
		/// </summary>
		public async Task GenerateNewKeys()
		{
			await this.ContractsClient.GenerateNewKeys();

			if (this.ContractsClient.Client.State == XmppState.Connected)
				await this.ContractsClient.Client.SetPresenceAsync(Availability.Online);
		}

		/// <summary>
		/// Gets important attributes for a successful ID Application.
		/// </summary>
		/// <returns>ID Application attributes.</returns>
		public async Task<IdApplicationAttributesEventArgs> GetIdApplicationAttributes()
		{
			return await this.ContractsClient.GetIdApplicationAttributesAsync();
		}

		/// <summary>
		/// Adds a preview legal identity.
		/// </summary>
		/// <param name="Props">The array holding all the values needed.</param>
		/// <param name="GenerateNewKeys">If new keys should be generated.</param>
		/// <param name="Attachments">The physical attachments to upload.</param>
		/// <returns>Legal Identity</returns>
		public async Task<LegalIdentity> AddPreviewLegalIdentity(Property[] Props, bool GenerateNewKeys,
			params LegalIdentityAttachment[] Attachments)
		{
			LegalIdentity Identity = await this.ApplyPreviewLegalIdentity(Props, GenerateNewKeys);
			return await this.CompletePreviewLegalIdentity(Identity.Id, Attachments);
		}

		/// <summary>
		/// Applies a preview legal identity without uploading attachments or marking it ready for approval.
		/// </summary>
		/// <param name="Props">The array holding all values needed for the preview identity.</param>
		/// <param name="GenerateNewKeys">If new keys should be generated.</param>
		/// <returns>Reserved preview legal identity.</returns>
		public async Task<LegalIdentity> ApplyPreviewLegalIdentity(Property[] Props, bool GenerateNewKeys)
		{
			if (GenerateNewKeys)
				await this.GenerateNewKeys();
			else
				await BurnedKeyBlocking.EnsureKeysNotBurnedAsync();

			return await this.ContractsClient.ApplyAsync(NormalizeCountryProperties(Props), true);
		}

		/// <summary>
		/// Uploads attachments to an existing legal identity without marking it ready for approval.
		/// </summary>
		/// <param name="legalIdentityId">The legal identity identifier.</param>
		/// <param name="Attachments">The physical attachments to upload.</param>
		/// <returns>The legal identity after attachments have been uploaded.</returns>
		public async Task<LegalIdentity> UploadLegalIdentityAttachments(CaseInsensitiveString legalIdentityId,
			params LegalIdentityAttachment[] Attachments)
		{
			// Each upload is signed with the phone's keys.
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync();

			LegalIdentity Identity = await this.ContractsClient.GetLegalIdentityAsync(legalIdentityId);
			foreach (LegalIdentityAttachment Attachment in Attachments)
			{
				Identity = await this.ContractsClient.UploadLegalIdAttachmentAsync(Identity.Id,
					Path.GetFileName(Attachment.FileName), Attachment.Data, Attachment.ContentType);
			}

			return Identity;
		}

		/// <summary>
		/// Uploads attachments for a preview legal identity and marks it ready for approval.
		/// </summary>
		/// <param name="legalIdentityId">The preview legal identity identifier.</param>
		/// <param name="Attachments">The physical attachments to upload.</param>
		/// <returns>Submitted preview legal identity.</returns>
		public async Task<LegalIdentity> CompletePreviewLegalIdentity(CaseInsensitiveString legalIdentityId,
			params LegalIdentityAttachment[] Attachments)
		{
			LegalIdentity Identity = await this.UploadLegalIdentityAttachments(legalIdentityId, Attachments);
			await this.ContractsClient.ReadyForApprovalAsync(Identity.Id);

			return Identity;
		}

		/// <summary>
		/// Adds a legal identity.
		/// </summary>
		/// <param name="Model">The model holding all the values needed.</param>
		/// <param name="GenerateNewKeys">If new keys should be generated.</param>
		/// <param name="Attachments">The physical attachments to upload.</param>
		/// <returns>Legal Identity</returns>
		public async Task<LegalIdentity> AddLegalIdentity(RegisterIdentityModel Model, bool GenerateNewKeys,
			params LegalIdentityAttachment[] Attachments)
		{
			return await this.AddLegalIdentity(Model.ToProperties(ServiceRef.XmppService), GenerateNewKeys, Attachments);
		}

		/// <summary>
		/// Adds a legal identity.
		/// </summary>
		/// <param name="Props">The array holding all the values needed.</param>
		/// <param name="GenerateNewKeys">If new keys should be generated.</param>
		/// <param name="Attachments">The physical attachments to upload.</param>
		/// <returns>Legal Identity</returns>
		public async Task<LegalIdentity> AddLegalIdentity(Property[] Props, bool GenerateNewKeys,
			params LegalIdentityAttachment[] Attachments)
		{
			return await this.AddLegalIdentityInternalAsync(Props, GenerateNewKeys, false, Attachments);
		}

		/// <inheritdoc/>
		public async Task<LegalIdentity> ApplyLegalIdentity(Property[] Props, bool GenerateNewKeys)
		{
			if (GenerateNewKeys)
				await this.GenerateNewKeys();
			else
				await BurnedKeyBlocking.EnsureKeysNotBurnedAsync();

			return await this.ContractsClient.ApplyAsync(NormalizeCountryProperties(Props), false);
		}

		/// <inheritdoc/>
		public async Task ReadyLegalIdentityForApproval(CaseInsensitiveString LegalIdentityId)
		{
			await this.ContractsClient.ReadyForApprovalAsync(LegalIdentityId);
		}

		private static Property[] NormalizeCountryProperties(Property[] Properties)
		{
			return Properties.Select(Property =>
			{
				if (!string.Equals(Property.Name, Constants.XmppProperties.Country, StringComparison.OrdinalIgnoreCase))
					return Property;

				string Value = Property.Value?.Trim() ?? string.Empty;
				ISO_3166_Country? Country = ISO_3166_1.Countries.FirstOrDefault(Candidate =>
					string.Equals(Candidate.Alpha2, Value, StringComparison.OrdinalIgnoreCase) ||
					string.Equals(Candidate.Alpha3, Value, StringComparison.OrdinalIgnoreCase) ||
					string.Equals(Candidate.Name, Value, StringComparison.OrdinalIgnoreCase));
				return Country is null ? Property : new Property(Property.Name, Country.Alpha2);
			}).ToArray();
		}

		private async Task<LegalIdentity> AddLegalIdentityInternalAsync(Property[] Props, bool GenerateNewKeys, bool Preview,
			params LegalIdentityAttachment[] Attachments)
		{
			if (GenerateNewKeys)
				await this.GenerateNewKeys();
			else
				await BurnedKeyBlocking.EnsureKeysNotBurnedAsync();

			LegalIdentity Identity = await this.ContractsClient.ApplyAsync(NormalizeCountryProperties(Props), Preview);

			foreach (LegalIdentityAttachment Attachment in Attachments)
			{
				Identity = await this.ContractsClient.UploadLegalIdAttachmentAsync(Identity.Id,
					Path.GetFileName(Attachment.FileName), Attachment.Data, Attachment.ContentType);
			}

			await this.ContractsClient.ReadyForApprovalAsync(Identity.Id);

			return Identity;
		}

		/// <summary>
		/// Returns a list of legal identities.
		/// </summary>
		/// <param name="client">The Xmpp client instance. Can be null, in that case the default one is used.</param>
		/// <returns>Legal Identities</returns>
		public async Task<LegalIdentity[]> GetLegalIdentities(XmppClient? client = null)
		{
			if (client is null)
				return await this.ContractsClient.GetLegalIdentitiesAsync();
			else
			{
				using ContractsClient cc = new(client, ServiceRef.TagProfile.LegalJid);  // No need to load keys for this operation.
				return await cc.GetLegalIdentitiesAsync();
			}
		}

		/// <summary>
		/// Gets a specific legal identity.
		/// </summary>
		/// <param name="legalIdentityId">The id of the legal identity to retrieve.</param>
		/// <returns>Legal identity object</returns>
		public async Task<LegalIdentity> GetLegalIdentity(CaseInsensitiveString legalIdentityId)
		{
			ContactInfo? Info = await ContactInfo.FindByLegalId(legalIdentityId);

			if (Info is not null && Info.LegalIdentity is not null)
				return Info.LegalIdentity;

			return await this.ContractsClient.GetLegalIdentityAsync(legalIdentityId);
		}

		/// <summary>
		/// Gets a legal identity from the provider named in its number, over the user's server, never from the copies kept with
		/// the contacts, which <see cref="GetLegalIdentity"/> returns first.
		/// </summary>
		/// <param name="LegalIdentityId">The id of the legal identity to retrieve.</param>
		/// <returns>Legal identity object</returns>
		public Task<LegalIdentity> GetLegalIdentityFromProvider(string LegalIdentityId)
		{
			return this.ContractsClient.GetLegalIdentityAsync(LegalIdentityId);
		}

		/// <summary>
		/// Refreshes locally persisted pending identity applications from the legal service.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task RefreshPendingIdentityApplicationsAsync()
		{
			if (this.contractsClient is null)
				return;

			await this.ObsoleteAbandonedApplicationIdentitiesAsync();

			// IDs still signed with a key burned by a misuse report are blocked, each time the app connects, until all are. The
			// pass runs on its own, so it never holds up the connection; it logs its own errors.
			_ = BurnedKeyBlocking.BlockPendingAsync();

			IEnumerable<KycReference> References;

			try
			{
				References = await Database.Find<KycReference>();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return;
			}

			HashSet<string> RefreshedIdentityIds = new(StringComparer.OrdinalIgnoreCase);
			foreach (KycReference Reference in References
				.Where(Candidate =>
					!string.IsNullOrEmpty(Candidate.GetActiveApplicationIdentityId()) &&
					(Candidate.GetEffectiveApplicationIdentityState() is null || Candidate.GetEffectiveApplicationIdentityState() == IdentityState.Created))
				.OrderByDescending(Candidate => Candidate.UpdatedUtc))
			{
				string IdentityId = Reference.GetActiveApplicationIdentityId()!;
				if (Reference.IsUnsubmittedReservedPreviewIdentity(IdentityId))
				{
					if (string.Equals(ServiceRef.TagProfile.IdentityApplication?.Id, IdentityId, StringComparison.OrdinalIgnoreCase))
						await ServiceRef.TagProfile.SetIdentityApplication(null, true);

					continue;
				}

				if (!RefreshedIdentityIds.Add(IdentityId))
					continue;

				// Finish a promotion that was interrupted after the preview was approved, for example because the app stopped.
				// It must run before the preview is read below, since the preview is gone once its final identity exists.
				if (await TryResumePreviewPromotionAsync(Reference))
				{
					if (ServiceRef.NavigationService.CurrentPage is ApplicationsPage ResumedAppPage &&
						ResumedAppPage.BindingContext is ApplicationsViewModel ResumedModel)
					{
						MainThread.BeginInvokeOnMainThread(ResumedModel.Loader.Reload);
					}

					continue;
				}

				LegalIdentity Identity;

				try
				{
					Identity = await this.contractsClient.GetLegalIdentityAsync(IdentityId);
				}
				catch (ItemNotFoundException) when (Reference.IdentityStage == KycIdentityApplicationStage.PreviewPendingReview &&
					Reference.IsPreviewIdentity(IdentityId))
				{
					// The server removed the preview, and the update that said so was missed. An approved preview waits in
					// another stage, where the promotion above first looks for its final identity.
					if (await EndRemovedPreviewAsync(Reference, IdentityId) &&
						ServiceRef.NavigationService.CurrentPage is ApplicationsPage EndedAppPage &&
						EndedAppPage.BindingContext is ApplicationsViewModel EndedModel)
					{
						MainThread.BeginInvokeOnMainThread(EndedModel.Loader.Reload);
					}

					continue;
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					continue;
				}

				bool StateChanged = Reference.GetEffectiveApplicationIdentityState() != Identity.State;
				if (StateChanged || Reference.GetEffectiveApplicationIdentityState() is null)
				{
					try
					{
						await ServiceRef.KycService.UpdateSubmissionStateAsync(Reference, Identity);
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}

				KycPreviewPromotionResult? PromotionResult = await TryPromoteApprovedPreviewAsync(Reference, Identity);
				if (PromotionResult is null)
					await RefreshIdentityApplicationProfileAsync(Identity);

				if (StateChanged && ServiceRef.NavigationService.CurrentPage is ApplicationsPage AppPage &&
					AppPage.BindingContext is ApplicationsViewModel Model)
				{
					MainThread.BeginInvokeOnMainThread(Model.Loader.Reload);
				}
			}
		}

		/// <summary>
		/// Updates the profile identity application cache from a refreshed legal identity.
		/// </summary>
		/// <param name="Identity">The refreshed legal identity.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private static async Task RefreshIdentityApplicationProfileAsync(LegalIdentity Identity)
		{
			LegalIdentity? CurrentApplication = ServiceRef.TagProfile.IdentityApplication;

			if (Identity.IsApproved())
			{
				if (ServiceRef.TagProfile.LegalIdentity is null ||
					ServiceRef.TagProfile.LegalIdentity.Id != Identity.Id)
				{
					await ServiceRef.TagProfile.SetLegalIdentity(Identity, true);
				}

				if (CurrentApplication is not null && CurrentApplication.Id == Identity.Id)
					await ServiceRef.TagProfile.SetIdentityApplication(null, false);

				return;
			}

			if (Identity.IsDiscarded())
			{
				if (CurrentApplication is not null && CurrentApplication.Id == Identity.Id)
					await ServiceRef.TagProfile.SetIdentityApplication(null, false);

				return;
			}

			if (CurrentApplication is null || CurrentApplication.Id == Identity.Id)
				await ServiceRef.TagProfile.SetIdentityApplication(Identity, false);
		}

		/// <summary>
		/// Ignores updates for identity applications the user cancelled, and obsoletes them on the server if they are still active.
		/// </summary>
		/// <param name="Identity">The updated identity.</param>
		/// <returns><c>true</c> if the identity belongs to a cancelled application and was handled; otherwise, <c>false</c>.</returns>
		private async Task<bool> TryHandleAbandonedApplicationIdentityUpdateAsync(LegalIdentity Identity)
		{
			HashSet<string> AbandonedIdentityIds = await GetAbandonedApplicationIdentityIdsAsync();
			if (!IsAbandonedApplicationIdentity(Identity, AbandonedIdentityIds) ||
				IdentityIdsMatch(ServiceRef.TagProfile.LegalIdentity?.Id, Identity.Id))
			{
				return false;
			}

			ServiceRef.LogService.LogInformational("KycAbandonedApplicationUpdateIgnored",
				new KeyValuePair<string, object?>("IdentityId", Identity.Id ?? string.Empty),
				new KeyValuePair<string, object?>("IdentityState", Identity.State.ToString()));

			try
			{
				if (Identity.State == IdentityState.Created || Identity.State == IdentityState.Approved)
					await this.ObsoleteLegalIdentity(Identity.Id);
				else
					await ServiceRef.KycService.RemoveAbandonedApplicationIdentityIdAsync(Identity.Id);
			}
			catch (Exception Ex)
			{
				// The next connection tries again.
				ServiceRef.LogService.LogException(Ex);
			}

			return true;
		}

		/// <summary>
		/// Obsoletes identity applications the user cancelled while the server could not be reached, and stops tracking those
		/// that are no longer active on the server.
		/// </summary>
		/// <returns>A task representing the cleanup.</returns>
		private async Task ObsoleteAbandonedApplicationIdentitiesAsync()
		{
			IReadOnlyList<string> AbandonedIdentityIds;
			LegalIdentity[] ServerIdentities;

			try
			{
				AbandonedIdentityIds = await ServiceRef.KycService.GetAbandonedApplicationIdentityIdsAsync();
				if (AbandonedIdentityIds.Count == 0)
					return;

				ServerIdentities = await this.GetLegalIdentities();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return;
			}

			foreach (string AbandonedIdentityId in AbandonedIdentityIds)
			{
				LegalIdentity? Identity = ServerIdentities.FirstOrDefault(Candidate => IdentityIdsMatch(Candidate.Id, AbandonedIdentityId));
				try
				{
					if (Identity is not null &&
						(Identity.State == IdentityState.Created || Identity.State == IdentityState.Approved) &&
						!IdentityIdsMatch(ServiceRef.TagProfile.LegalIdentity?.Id, Identity.Id))
					{
						await this.ObsoleteLegalIdentity(Identity.Id);
						ServiceRef.LogService.LogInformational("KycAbandonedApplicationObsoleted",
							new KeyValuePair<string, object?>("IdentityId", Identity.Id ?? string.Empty),
							new KeyValuePair<string, object?>("PreviousState", Identity.State.ToString()));
					}

					await ServiceRef.KycService.RemoveAbandonedApplicationIdentityIdAsync(AbandonedIdentityId);
				}
				catch (ItemNotFoundException)
				{
					await ServiceRef.KycService.RemoveAbandonedApplicationIdentityIdAsync(AbandonedIdentityId);
				}
				catch (Exception Ex)
				{
					// Kept, so the next connection tries again.
					ServiceRef.LogService.LogException(Ex,
						new KeyValuePair<string, object?>("Operation", "KYC.ObsoleteAbandonedApplication"),
						new KeyValuePair<string, object?>("IdentityId", AbandonedIdentityId));
				}
			}
		}

		private static async Task<HashSet<string>> GetAbandonedApplicationIdentityIdsAsync()
		{
			try
			{
				IReadOnlyList<string> IdentityIds = await ServiceRef.KycService.GetAbandonedApplicationIdentityIdsAsync();
				return new HashSet<string>(IdentityIds.Select(KycPreviewPromotionService.StripIdentityDomain), StringComparer.OrdinalIgnoreCase);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			}
		}

		private static bool IsAbandonedApplicationIdentity(LegalIdentity Identity, HashSet<string> AbandonedIdentityIds)
		{
			if (Identity is null || AbandonedIdentityIds.Count == 0 || string.IsNullOrWhiteSpace(Identity.Id))
				return false;

			if (AbandonedIdentityIds.Contains(KycPreviewPromotionService.StripIdentityDomain(Identity.Id)))
				return true;

			// A final identity created from a cancelled preview belongs to the same cancelled application.
			string PreviewIdentityId = Identity[Constants.XmppProperties.Preview]?.Trim() ?? string.Empty;
			return PreviewIdentityId.Length > 0 &&
				AbandonedIdentityIds.Contains(KycPreviewPromotionService.StripIdentityDomain(PreviewIdentityId));
		}

		private static bool IdentityIdsMatch(string? Left, string? Right)
		{
			return !string.IsNullOrWhiteSpace(Left) &&
				!string.IsNullOrWhiteSpace(Right) &&
				string.Equals(KycPreviewPromotionService.StripIdentityDomain(Left), KycPreviewPromotionService.StripIdentityDomain(Right),
					StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Resumes the promotion of an approved preview identity whose final identity was not recorded. When the server no
		/// longer has the preview, the application ran out of time and is ended, so it is not tried again on every connection.
		/// </summary>
		/// <param name="Reference">The KYC reference.</param>
		/// <returns>If the application changed now: the promotion completed, or the application ran out of time.</returns>
		private static async Task<bool> TryResumePreviewPromotionAsync(KycReference Reference)
		{
			if (Reference.IdentityStage != KycIdentityApplicationStage.FinalizationInProgress ||
				string.IsNullOrWhiteSpace(Reference.PreviewIdentityId) ||
				!string.IsNullOrWhiteSpace(Reference.FinalIdentityId))
			{
				return false;
			}

			try
			{
				IKycPreviewPromotionService PromotionService = ServiceRef.Provider.GetRequiredService<IKycPreviewPromotionService>();
				KycPreviewPromotionResult Result = await PromotionService.PromoteApprovedPreviewAsync(Reference, Reference.PreviewIdentityId);
				if (!Result.Succeeded)
				{
					ServiceRef.LogService.LogWarning(
						"Interrupted preview promotion was not resumed.",
						new KeyValuePair<string, object?>("Reason", Result.Reason));
				}

				return Result.Succeeded;
			}
			catch (ItemNotFoundException)
			{
				// The promotion looks for a final identity made from the preview before it reads the preview, and found none.
				// The answer can also come from a later step, so the preview is read once more: when the server removed it, the
				// final identity can never be made.
				string PreviewIdentityId = Reference.PreviewIdentityId ?? string.Empty;
				if (!await IsRemovedAsync(PreviewIdentityId))
					return false;

				return await EndRemovedPreviewAsync(Reference, PreviewIdentityId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ResumePreviewPromotion"));
				return false;
			}
		}

		/// <summary>
		/// Ends an application whose preview the server no longer has, when the server's update that the preview is obsoleted
		/// was missed: the application ran out of time. The profile lets go of the preview, and the user gets the same
		/// notification as when the update comes.
		/// </summary>
		/// <param name="Reference">The application.</param>
		/// <param name="PreviewIdentityId">The identifier of its preview.</param>
		/// <returns>If the application ran out of time now.</returns>
		private static async Task<bool> EndRemovedPreviewAsync(KycReference Reference, string PreviewIdentityId)
		{
			try
			{
				if (!await ServiceRef.KycService.EndRemovedPreviewAsync(Reference, PreviewIdentityId))
					return false;

				if (IdentityIdsMatch(ServiceRef.TagProfile.IdentityApplication?.Id, PreviewIdentityId))
					await ServiceRef.TagProfile.SetIdentityApplication(null, true);

				ServiceRef.LogService.LogInformational("KycPreviewRemovedByServer",
					new KeyValuePair<string, object?>("PreviewIdentityId", PreviewIdentityId));

				await AddRanOutOfTimeNotificationAsync(PreviewIdentityId);
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.EndRemovedPreview"));
				return false;
			}
		}

		/// <summary>
		/// Checks if the server no longer has an identity: reading it answers that it is not found.
		/// </summary>
		/// <param name="IdentityId">The identity's identifier.</param>
		/// <returns>If the identity is gone. Any other answer, or no answer, counts as not gone.</returns>
		private static async Task<bool> IsRemovedAsync(string IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return false;

			try
			{
				await ServiceRef.XmppService.GetLegalIdentity(IdentityId);
				return false;
			}
			catch (ItemNotFoundException)
			{
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Stores the notification that an application ran out of time, since the server removed its preview before it was
		/// finished. It opens the application, which offers to apply again.
		/// </summary>
		/// <param name="PreviewIdentityId">The identifier of the application's preview.</param>
		/// <returns>A task that completes when the notification is stored.</returns>
		private static Task AddRanOutOfTimeNotificationAsync(string PreviewIdentityId)
		{
			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Identities,
				Title = ServiceRef.Localizer[nameof(AppResources.NotificationApplicationRanOutOfTimeTitle)],
				Body = ServiceRef.Localizer[nameof(AppResources.NotificationApplicationRanOutOfTimeBody)],
				Action = NotificationAction.OpenIdentity,
				EntityId = PreviewIdentityId,
				CorrelationId = PreviewIdentityId,
				Presentation = NotificationPresentation.StoreOnly
			};

			Intent.Extras["state"] = IdentityState.Obsoleted.ToString();

			return AddNotificationAsync(Intent, NotificationSource.Xmpp, null);
		}

		private static async Task<KycPreviewPromotionResult?> TryPromoteApprovedPreviewAsync(KycReference? Reference, LegalIdentity Identity)
		{
			if (Reference is null ||
				Identity is null ||
				!Identity.IsApproved() ||
				!Reference.IsPreviewIdentity(Identity.Id))
			{
				return null;
			}

			try
			{
				IKycPreviewPromotionService PromotionService = ServiceRef.Provider.GetRequiredService<IKycPreviewPromotionService>();
				KycPreviewPromotionResult Result = await PromotionService.HandleApprovedPreviewIdentityAsync(Reference, Identity);
				if (!Result.Succeeded)
				{
					ServiceRef.LogService.LogWarning(
						"Approved preview identity was not promoted.",
						new KeyValuePair<string, object?>("Reason", Result.Reason));
				}

				return Result;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.PreviewPromotion"));
				return KycPreviewPromotionResult.NoChange("PromotionFailed");
			}
		}

		/// <summary>
		/// Checks if a legal identity is in the contacts list.
		/// </summary>
		/// <param name="legalIdentityId">The id of the legal identity to retrieve.</param>
		/// <returns>If the legal identity is in the contacts list.</returns>
		public async Task<bool> IsContact(CaseInsensitiveString legalIdentityId)
		{
			ContactInfo? Info = await ContactInfo.FindByLegalId(legalIdentityId);
			return (Info is not null && Info.LegalIdentity is not null);
		}

		/// <summary>
		/// Checks if the client has access to the private keys of the specified legal identity.
		/// </summary>
		/// <param name="LegalIdentityId">The id of the legal identity.</param>
		/// <returns>If private keys are available.</returns>
		public Task<bool> HasPrivateKey(CaseInsensitiveString LegalIdentityId)
		{
			return this.ContractsClient.HasPrivateKey(LegalIdentityId);
		}

		/// <summary>
		/// Checks if the current signing keys belong to a legal identity, so that requests signed with the current keys,
		/// such as attachment uploads, are accepted for that identity.
		/// </summary>
		/// <param name="Identity">The legal identity to check.</param>
		/// <returns>If the current signing keys can sign on behalf of the identity.</returns>
		/// <remarks>
		/// Unlike <see cref="HasPrivateKey"/>, this does not rely on the locally stored key record of the identity. The
		/// contracts client can move that record to another identity of the account that uses the same client key, even
		/// though the key itself is still available. Key algorithms that signature validation does not support fall back
		/// to <see cref="HasPrivateKey"/>.
		/// </remarks>
		public async Task<bool> CanSignWithCurrentKeysAsync(LegalIdentity Identity)
		{
			if (Identity.ClientPubKey is null || string.IsNullOrEmpty(Identity.ClientKeyName))
				return await this.HasPrivateKey(Identity.Id);

			byte[] Challenge = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
			byte[] Signature = await this.ContractsClient.SignAsync(Challenge, SignWith.CurrentKeys);
			if (Signature is null)
				return false;

			bool? IsValid = this.ContractsClient.ValidateSignature(Identity, Challenge, Signature);
			return IsValid ?? await this.HasPrivateKey(Identity.Id);
		}

		/// <inheritdoc/>
		public async Task<bool> HasUsableKeyAsync(LegalIdentity Identity)
		{
			if (await this.HasPrivateKey(Identity.Id))
				return true;

			try
			{
				return await this.CanSignWithCurrentKeysAsync(Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "CheckIdentitySigningKeys"),
					new KeyValuePair<string, object?>("IdentityId", Identity.Id ?? string.Empty));
				return false;
			}
		}

		/// <summary>
		/// Checks if locally persisted contract signing keys are available for reuse.
		/// </summary>
		/// <returns>If a local signing key set is available.</returns>
		public Task<bool> HasSigningKeysAsync()
		{
			return this.ContractsClient.LoadKeys(false);
		}

		/// <summary>
		/// Marks the legal identity as obsolete.
		/// </summary>
		/// <param name="legalIdentityId">The id to mark as obsolete.</param>
		/// <returns>Legal Identity</returns>
		public Task<LegalIdentity> ObsoleteLegalIdentity(CaseInsensitiveString legalIdentityId)
		{
			return this.ContractsClient.ObsoleteLegalIdentityAsync(legalIdentityId);
		}

		/// <summary>
		/// Marks the legal identity as compromised.
		/// </summary>
		/// <param name="legalIdentityId">The legal id to mark as compromised.</param>
		/// <returns>Legal Identity</returns>
		public Task<LegalIdentity> CompromiseLegalIdentity(CaseInsensitiveString legalIdentityId)
		{
			return this.ContractsClient.CompromisedLegalIdentityAsync(legalIdentityId);
		}

		/// <summary>
		/// Petitions a legal identity.
		/// </summary>
		/// <param name="LegalId">The id of the legal identity.</param>
		/// <param name="PetitionId">The petition id.</param>
		/// <param name="Purpose">The purpose of the petitioning.</param>
		public async Task PetitionIdentity(CaseInsensitiveString LegalId, string PetitionId, string Purpose)
		{
			if (ServiceRef.TagProfile.LegalIdentity is null)
				throw new Exception("No Legal Identity registered.");

			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync(true);
			await this.ContractsClient.AuthorizeAccessToIdAsync(ServiceRef.TagProfile.LegalIdentity.Id, LegalId, true);

			await this.ContractsClient.PetitionIdentityAsync(LegalId, PetitionId, Purpose);
		}

		/// <summary>
		/// Sends a response to a petitioning identity request.
		/// </summary>
		/// <param name="LegalId">The id of the legal identity.</param>
		/// <param name="PetitionId">The petition id.</param>
		/// <param name="RequestorFullJid">The full Jid of the requestor.</param>
		/// <param name="Response">If the petition is accepted (true) or rejected (false).</param>
		public Task SendPetitionIdentityResponse(CaseInsensitiveString LegalId, string PetitionId, string RequestorFullJid, bool Response)
		{
			return this.ContractsClient.PetitionIdentityResponseAsync(LegalId, PetitionId, RequestorFullJid, Response);
		}

		/// <summary>
		/// An event that fires when a legal identity changes.
		/// </summary>
		public event EventHandlerAsync<LegalIdentityEventArgs>? LegalIdentityChanged;

		/// <summary>
		/// An event that fires when an ID Application has changed.
		/// </summary>
		public event EventHandlerAsync<LegalIdentityEventArgs>? IdentityApplicationChanged;

		private async Task ContractsClient_IdentityUpdated(object? Sender, LegalIdentityEventArgs e)
		{
			KycReference? Ref = null;
			KycPreviewPromotionResult? PreviewPromotionResult = null;

			if (await this.TryHandleAbandonedApplicationIdentityUpdateAsync(e.Identity))
				return;

			// A change of the phone number or email address follows its own application for a new ID, in the background. That
			// application is never the profile's identity or identity application, so nothing below changes it.
			ContactChangeService.Notice(e.Identity);

			// The server ends an application the user withdrew on this phone as rejected or obsoleted. That is the user's own act,
			// not news from the provider, so no notification is stored for it.
			bool WithdrawnByUser = ServiceRef.KycService.UserWithdrawals.IsUserWithdrawal(e.Identity.Id,
				e.Identity.State is IdentityState.Rejected or IdentityState.Obsoleted, DateTime.UtcNow);

			// The server obsoletes a preview just before it removes it, some days after it was made. That is never news about
			// the user's identity: the application either ran out of time, or goes on or had ended already.
			bool PreviewObsoleted = false;
			bool RanOutOfTime = false;

			try
			{
				Ref = await ServiceRef.KycService.FindReferenceByIdentityIdAsync(e.Identity.Id);

				PreviewObsoleted = Ref is not null && e.Identity.State == IdentityState.Obsoleted && Ref.IsPreviewIdentity(e.Identity.Id);

				if (Ref is not null)
					RanOutOfTime = await ServiceRef.KycService.UpdateSubmissionStateAsync(Ref, e.Identity);

				PreviewPromotionResult = await TryPromoteApprovedPreviewAsync(Ref, e.Identity);

				if (ServiceRef.NavigationService.CurrentPage is ApplicationsPage AppPage)
				{
					if (AppPage.BindingContext is ApplicationsViewModel Model)
						Model.Loader.Reload();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			try
			{
				if (Ref?.IsUnsubmittedReservedPreviewIdentity(e.Identity.Id) == true)
				{
					if (string.Equals(ServiceRef.TagProfile.IdentityApplication?.Id, e.Identity.Id, StringComparison.OrdinalIgnoreCase))
						await ServiceRef.TagProfile.SetIdentityApplication(null, true);

					return;
				}

				if (PreviewPromotionResult is not null)
				{
					await this.IdentityApplicationChanged.Raise(this, e);

					return;
				}

				if (ServiceRef.TagProfile.LegalIdentity is not null && ServiceRef.TagProfile.LegalIdentity.Id == e.Identity.Id)
				{
					if (ServiceRef.TagProfile.LegalIdentity.Created > e.Identity.Created)
						return;

					// Updates for the same identity share its Created time, so a late update sent before approval would
					// otherwise move an approved identity back to pending.
					if (ServiceRef.TagProfile.LegalIdentity.State == IdentityState.Approved && e.Identity.State == IdentityState.Created)
						return;

					// The ID in use was reported as misused, also when the answer to the report was lost: its key is kept as burned
					// before the update is stored, from the phone's own copy, and the blocking pass runs.
					if (e.Identity.State == IdentityState.Compromised)
						await BurnedKeyBlocking.KeepForReportedAsync(ServiceRef.TagProfile.LegalIdentity);

					await ServiceRef.TagProfile.SetLegalIdentity(e.Identity, true);
					await this.LegalIdentityChanged.Raise(this, e);

					if (e.Identity.IsDiscarded() && !e.Identity.IsPersonal() && !e.Identity.IsOrganizational() && Shell.Current.CurrentState.Location.OriginalString != Constants.Pages.RegistrationPage)
					{
						MainThread.BeginInvokeOnMainThread(async () =>
						{
							try
							{
								await ServiceRef.TagProfile.ClearLegalIdentity();
								ServiceRef.TagProfile.GoToStep(RegistrationStep.ValidatePhone, true);
								await Shell.Current.GoToAsync(Constants.Pages.RegistrationPage);
							}
							catch (Exception ex)
							{
								ServiceRef.LogService.LogException(ex);
								await App.StopAsync();
							}
						});
					}
				}
				else if (ServiceRef.TagProfile.IdentityApplication is not null && ServiceRef.TagProfile.IdentityApplication.Id == e.Identity.Id)
				{
					if (ServiceRef.TagProfile.IdentityApplication.Created > e.Identity.Created)
						return;

					if (e.Identity.IsDiscarded())
					{
						await ServiceRef.TagProfile.SetIdentityApplication(null, false);
						await this.IdentityApplicationChanged.Raise(this, e);
					}
					else if (e.Identity.IsApproved())
					{
						// Only a Personal ID, one with a person's name as the ID card has it, is replaced, so the user has one at a
						// time. The basic ID from sign up stays approved on the server, so the user can go back to it after stopping
						// the Personal ID.
						LegalIdentity? Previous = ServiceRef.TagProfile.LegalIdentity;
						LegalIdentity? ToObsolete = Previous is not null &&
							OwnIdRules.ObsoletesOnApproval(Previous.IsDiscarded(), OwnIdReading.HasPersonName(Previous))
							? Previous
							: null;

						if (ToObsolete is not null)
						{
							INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
							NotificationService.AddIgnoreFilter((NotificationIntent Intent) =>
							{
								if (!string.Equals(Intent.Channel, NeuroAccessMaui.Constants.PushChannels.Identities, StringComparison.OrdinalIgnoreCase))
									return NotificationFilterDecision.None;

								if (!string.Equals(Intent.EntityId, ToObsolete.Id, StringComparison.OrdinalIgnoreCase))
									return NotificationFilterDecision.None;

								return new NotificationFilterDecision(true, true, true);
							});
						}

						await ServiceRef.TagProfile.SetLegalIdentity(e.Identity, true);
						await ServiceRef.TagProfile.SetIdentityApplication(null, false);

						await this.LegalIdentityChanged.Raise(this, e);
						await this.IdentityApplicationChanged.Raise(this, e);

						if (ToObsolete is not null)
							await this.ObsoleteLegalIdentity(ToObsolete.Id);
					}
					else
					{
						await ServiceRef.TagProfile.SetIdentityApplication(e.Identity, false);
						await this.IdentityApplicationChanged.Raise(this, e);
					}
				}
				else if (ServiceRef.TagProfile.LegalIdentity is null && e.Identity.State != IdentityState.Created)
				{
					if (e.Identity.IsDiscarded())
						return;

					await ServiceRef.TagProfile.SetLegalIdentity(e.Identity, true);
					await this.LegalIdentityChanged.Raise(this, e);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertServerIdUpdateFailedTitle)]);
			}

			try
			{
				if (WithdrawnByUser)
					return;

				if (PreviewObsoleted)
				{
					if (RanOutOfTime)
						await AddRanOutOfTimeNotificationAsync(e.Identity.Id);

					return;
				}

				// An obsoleted identity the phone keeps no application for, such as an older preview the server removes after
				// the user sent the application again, is news only when it is the ID the user has.
				if (e.Identity.State == IdentityState.Obsoleted && Ref is null &&
					!IdentityIdsMatch(ServiceRef.TagProfile.LegalIdentity?.Id, e.Identity.Id))
				{
					return;
				}

				string Title;
				string Body;

				switch (e.Identity.State)
				{
					case IdentityState.Approved:
						Title = ServiceRef.Localizer[nameof(AppResources.NotificationIdentityApprovedTitle)];
						Body = ServiceRef.Localizer[nameof(AppResources.NotificationIdentityApprovedBody)];
						break;
					case IdentityState.Obsoleted:
						Title = ServiceRef.Localizer[nameof(AppResources.NotificationIdentityObsoletedTitle)];
						Body = ServiceRef.Localizer[nameof(AppResources.NotificationIdentityObsoletedBody)];
						break;
					case IdentityState.Rejected:
						Title = ServiceRef.Localizer[nameof(AppResources.NotificationIdentityRejectedTitle)];
						Body = ServiceRef.Localizer[nameof(AppResources.NotificationIdentityRejectedBody)];
						break;
					case IdentityState.Compromised:
						Title = ServiceRef.Localizer[nameof(AppResources.NotificationIdentityCompromisedTitle)];
						Body = ServiceRef.Localizer[nameof(AppResources.NotificationIdentityCompromisedBody)];
						break;
					default:
						return;
				}

				NotificationIntent Intent = new()
				{
					Channel = Constants.PushChannels.Identities,
					Title = Title,
					Body = Body,
					Action = NotificationAction.OpenIdentity,
					EntityId = e.Identity.Id,
					CorrelationId = e.Identity.Id,
					Presentation = NotificationPresentation.StoreOnly
				};

				Intent.Extras["state"] = e.Identity.State.ToString();

				await AddNotificationAsync(Intent, NotificationSource.Xmpp, null);
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		/// <summary>
		/// An event that fires when a petition for an identity is received.
		/// </summary>
		public event EventHandlerAsync<LegalIdentityPetitionEventArgs>? PetitionForIdentityReceived;

		private async Task ContractsClient_PetitionForIdentityReceived(object? Sender, LegalIdentityPetitionEventArgs e)
		{
			string Title = ServiceRef.Localizer[nameof(AppResources.NotificationPetitionIdentityTitle), ToBareJid(e.RequestorBareJid)];
			string Body = ServiceRef.Localizer[nameof(AppResources.NotificationPetitionIdentityBody)];

			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Petitions,
				Title = Title,
				Body = Body,
				Action = NotificationAction.OpenPetition,
				EntityId = e.RequestorBareJid,
				CorrelationId = e.PetitionId,
				Presentation = NotificationPresentation.StoreOnly
			};

			Intent.Extras["petitionId"] = e.PetitionId ?? string.Empty;
			Intent.Extras["requestedIdentityId"] = e.RequestedIdentityId ?? string.Empty;
			Intent.Extras["requestorIdentityId"] = e.RequestorIdentity?.Id ?? string.Empty;
			Intent.Extras["purpose"] = e.Purpose ?? string.Empty;

			await AddNotificationAsync(Intent, NotificationSource.Xmpp, SerializeIdentity(e.RequestorIdentity));
			await this.PetitionForIdentityReceived.Raise(this, e);
		}

		/// <summary>
		/// An event that fires when a petitioned identity response is received.
		/// </summary>
		public event EventHandlerAsync<LegalIdentityPetitionResponseEventArgs>? PetitionedIdentityResponseReceived;

		private async Task ContractsClient_PetitionedIdentityResponseReceived(object? Sender, LegalIdentityPetitionResponseEventArgs e)
		{
			try
			{
				await this.PetitionedIdentityResponseReceived.Raise(this, e);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertServerAnswerFailedTitle)]);
			}
		}

		/// <summary>
		/// Exports Keys to XML.
		/// </summary>
		/// <param name="Output">XML output.</param>
		public async Task ExportSigningKeys(XmlWriter Output)
		{
			// Burned keys are never moved to another phone, which would not know they are burned: the phone's own keys are
			// renewed first, and the keys of IDs signed with a burned key are left out.
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync();

			StringBuilder Exported = new();
			XmlWriterSettings Settings = new() { OmitXmlDeclaration = true, ConformanceLevel = ConformanceLevel.Fragment };

			using (XmlWriter Buffer = XmlWriter.Create(Exported, Settings))
				await this.ContractsClient.ExportKeys(Buffer);

			IReadOnlyList<string> Burned = await BurnedKeyBlocking.ConfirmedKeysAsync();
			XmlDocument Document = new() { XmlResolver = null };
			Document.LoadXml(BurnedKeyExport.WithoutBurnedKeys(Exported.ToString(), Burned));
			Document.DocumentElement?.WriteTo(Output);
		}

		/// <summary>
		/// Imports keys
		/// </summary>
		/// <param name="Xml">XML Definition of keys.</param>
		/// <returns>If keys could be loaded into the client.</returns>
		public Task<bool> ImportSigningKeys(XmlElement Xml)
		{
			return this.ContractsClient.ImportKeys(Xml);
		}

		/// <summary>
		/// Validates someone else's legal identity: it is approved and valid now, by the app's own rules
		/// (<see cref="IdCheckRules.IsCurrent"/>), and its signatures check out with its provider's key as the provider itself
		/// gave it (<see cref="ValidateIdentitySignatures"/>). Its attachments are never downloaded, and Waher's own validation,
		/// which reads the same key cache without asking who answered, is not used.
		/// </summary>
		/// <param name="Identity">Legal Identity</param>
		/// <returns>The validity of the identity.</returns>
		public async Task<IdentityStatus> ValidateIdentity(LegalIdentity Identity)
		{
			DateTime UtcNow = DateTime.UtcNow;
			bool IsApproved = Identity.State == IdentityState.Approved;

			if (!IdCheckRules.IsCurrent(IsApproved, Identity.From.ToUniversalTime(), Identity.To.ToUniversalTime(), UtcNow))
			{
				if (!IsApproved)
					return IdentityStatus.NotApproved;

				return UtcNow < Identity.From.ToUniversalTime() ? IdentityStatus.NotValidYet : IdentityStatus.NotValidAnymore;
			}

			return await this.ValidateIdentitySignatures(Identity);
		}

		/// <summary>
		/// Checks that a legal identity is authentic, whatever its state and dates: it names a provider, its own signature
		/// checks out with its own key, and its provider's signature checks out with the key the provider used when it last
		/// changed the identity. The key counts only when the provider itself answered with it. Its attachments are not
		/// downloaded. These are the checks of
		/// <see cref="ContractsClient.ValidateAsync(LegalIdentity, bool, bool)"/> without those of state and dates.
		/// </summary>
		/// <param name="Identity">Legal Identity</param>
		/// <returns><see cref="IdentityStatus.Valid"/> when the signatures check out, otherwise why not.</returns>
		public async Task<IdentityStatus> ValidateIdentitySignatures(LegalIdentity Identity)
		{
			if (string.IsNullOrEmpty(Identity.Provider))
				return IdentityStatus.NoTrustProvider;

			if (string.IsNullOrEmpty(Identity.ClientKeyName) || Identity.ClientPubKey is null || Identity.ClientPubKey.Length == 0)
				return IdentityStatus.NoClientPublicKey;

			if (Identity.ClientSignature is null || Identity.ClientSignature.Length == 0)
				return IdentityStatus.NoClientSignature;

			StringBuilder Xml = new();
			Identity.Serialize(Xml, false, false, false, false, false, false, false);

			bool? ClientValid = this.ContractsClient.ValidateSignature(Identity, Encoding.UTF8.GetBytes(Xml.ToString()), Identity.ClientSignature);
			if (!ClientValid.HasValue)
				return IdentityStatus.ClientKeyNotRecognized;

			if (!ClientValid.Value)
				return IdentityStatus.ClientSignatureInvalid;

			if (Identity.ServerSignature is null || Identity.ServerSignature.Length == 0)
				return IdentityStatus.NoProviderSignature;

			Xml.Clear();
			Identity.Serialize(Xml, false, true, true, true, true, false, false);
			byte[] Data = Encoding.UTF8.GetBytes(Xml.ToString());

			TaskCompletionSource<KeyEventArgs> KeyResult = new();
			await this.ContractsClient.GetServerPublicKey(Identity.Provider, Identity.Updated, (Sender, e) =>
			{
				KeyResult.TrySetResult(e);
				return Task.CompletedTask;
			}, null);

			// The key counts only when the provider itself gave it. Waher matches answers by their number alone and keeps a key
			// under the address it asked, so a key that anyone else answered with, also one kept from before, is never used.
			KeyEventArgs Key = await KeyResult.Task;
			if (!Key.Ok || Key.Key is null ||
				!string.Equals(XmppClient.GetBareJID(Key.From ?? string.Empty), Identity.Provider, StringComparison.OrdinalIgnoreCase))
			{
				return IdentityStatus.NoProviderPublicKey;
			}

			return Key.Key.Verify(Data, Identity.ServerSignature) ? IdentityStatus.Valid : IdentityStatus.ProviderSignatureInvalid;
		}

		#endregion

		#region Smart Contracts

		/// <summary>
		/// Reference to contracts client, with a check that one is created.
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		public ContractsClient ContractsClient
		{
			get
			{
				if (this.contractsClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.LegalServiceNotFound)]);

				return this.contractsClient;
			}
		}

		private void RegisterContractsEventHandlers()
		{
			this.ContractsClient.EnableE2eEncryption();

			this.ContractsClient.IdentityUpdated += this.ContractsClient_IdentityUpdated;
			this.ContractsClient.PetitionForIdentityReceived += this.ContractsClient_PetitionForIdentityReceived;
			this.ContractsClient.PetitionedIdentityResponseReceived += this.ContractsClient_PetitionedIdentityResponseReceived;
			this.ContractsClient.PetitionForContractReceived += this.ContractsClient_PetitionForContractReceived;
			this.ContractsClient.PetitionedContractResponseReceived += this.ContractsClient_PetitionedContractResponseReceived;
			this.ContractsClient.PetitionForSignatureReceived += this.ContractsClient_PetitionForSignatureReceived;
			this.ContractsClient.PetitionedSignatureResponseReceived += this.ContractsClient_PetitionedSignatureResponseReceived;
			this.ContractsClient.PetitionForPeerReviewIDReceived += this.ContractsClient_PetitionForPeerReviewIdReceived;
			this.ContractsClient.PetitionedPeerReviewIDResponseReceived += this.ContractsClient_PetitionedPeerReviewIdResponseReceived;
			this.ContractsClient.PetitionClientUrlReceived += this.ContractsClient_PetitionClientUrlReceived;
			this.ContractsClient.ContractProposalReceived += this.ContractsClient_ContractProposalReceived;
			this.ContractsClient.ContractUpdated += this.ContractsClient_ContractUpdated;
			this.ContractsClient.ContractSigned += this.ContractsClient_ContractSigned;
			this.ContractsClient.ContractCreated += this.ContractsClient_ContractCreated;
			this.ContractsClient.ContractDeleted += this.ContractsClient_ContractDeleted;
			this.ContractsClient.ClientMessage += this.ContractsClient_ClientMessage;
		}

		/// <summary>
		/// Gets the contract with the specified id.
		/// </summary>
		/// <param name="ContractId">The contract id.</param>
		/// <returns>Smart Contract</returns>
		public Task<Contract> GetContract(CaseInsensitiveString ContractId)
		{
			return this.ContractsClient.GetContractAsync(ContractId);
		}

		/// <summary>
		/// Searches the public contracts of the Neuron's contracts service, one page at a time.
		/// </summary>
		/// <param name="Filter">Search filters. Only contracts that match every filter are returned.</param>
		/// <param name="Offset">Number of matching contracts to skip.</param>
		/// <param name="MaxCount">Maximum number of contracts to return.</param>
		/// <returns>The IDs of the matching contracts, and if there are more.</returns>
		public async Task<Waher.Networking.XMPP.Contracts.EventArguments.SearchResultEventArgs> SearchPublicContracts(SearchFilter[] Filter, int Offset, int MaxCount)
		{
			ContractsClient Client = this.ContractsClient;
			Waher.Networking.XMPP.Contracts.EventArguments.SearchResultEventArgs e = await Client.SearchAsync(Client.ComponentAddress, Offset, MaxCount, Filter);

			if (!e.Ok)
				throw e.StanzaError ?? new Exception(e.ErrorText);

			return e;
		}

		/// <summary>
		/// Gets created contracts.
		/// </summary>
		/// <returns>Created contracts.</returns>
		public async Task<string[]> GetCreatedContractReferences()
		{
			List<string> Result = [];
			string[] ContractIds;
			int Offset = 0;
			int Nr;

			do
			{
				ContractIds = await this.ContractsClient.GetCreatedContractReferencesAsync(Offset, 20);
				Result.AddRange(ContractIds);
				Nr = ContractIds.Length;
				Offset += Nr;
			}
			while (Nr == 20);

			return [.. Result];
		}

		/// <summary>
		/// Gets signed contracts.
		/// </summary>
		/// <returns>Signed contracts.</returns>
		public async Task<string[]> GetSignedContractReferences()
		{
			List<string> Result = [];
			string[] ContractIds;
			int Offset = 0;
			int Nr;

			do
			{
				ContractIds = await this.ContractsClient.GetSignedContractReferencesAsync(Offset, 20);
				Result.AddRange(ContractIds);
				Nr = ContractIds.Length;
				Offset += Nr;
			}
			while (Nr == 20);

			return [.. Result];
		}

		/// <summary>
		/// Signs a given contract.
		/// </summary>
		/// <param name="Contract">The contract to sign.</param>
		/// <param name="Role">The role of the signer.</param>
		/// <param name="Transferable">Whether the contract is transferable or not.</param>
		/// <returns>Smart Contract</returns>
		public async Task<Contract> SignContract(Contract Contract, string Role, bool Transferable)
		{
			if (Contract.ForMachinesNamespace == Constants.ContractMachineNames.PaymentInstructionsNamespace && (
				Contract.ForMachinesLocalName == Constants.ContractMachineNames.BuyEDaler ||
				Contract.ForMachinesLocalName == Constants.ContractMachineNames.SellEDaler))
			{
				lock (this.currentTransactions)
				{
					string TransactionId = Contract.ContractId;
					string Currency = Contract["Currency"]?.ToString() ?? string.Empty;

					this.currentTransactions[Contract.ContractId] = new PaymentTransaction(TransactionId, Currency);
				}
			}

			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync(true);
			Contract Result = await this.ContractsClient.SignContractAsync(Contract, Role, Transferable);
			await ServiceRef.ContractStore.UpsertAsync(Result, ContractOrigin.Signed);
			await MarkInvitationsAnsweredAsync(Result.ContractId);
			return Result;
		}

		/// <inheritdoc/>
		public async Task<Contract> UploadContractAttachment(string ContractId, string FileName, byte[] Data, string ContentType)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync();
			Contract Result = await this.ContractsClient.UploadContractAttachmentAsync(ContractId, FileName, Data, ContentType);
			await ServiceRef.ContractStore.UpsertAsync(Result, ContractOrigin.Created);
			return Result;
		}

		/// <summary>
		/// Marks the invitations to sign a contract answered once the user has signed it, so they leave Needs you.
		/// </summary>
		/// <param name="ContractId">The ID of the signed contract.</param>
		private static async Task MarkInvitationsAnsweredAsync(string ContractId)
		{
			try
			{
				await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().MarkAnsweredAsync(
					NotificationRequestKind.ContractInvitation, null, ContractId, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Obsoletes a contract.
		/// </summary>
		/// <param name="ContractId">The id of the contract to obsolete.</param>
		/// <returns>Smart Contract</returns>
		public async Task<Contract> ObsoleteContract(CaseInsensitiveString ContractId)
		{
			Contract Result = await this.ContractsClient.ObsoleteContractAsync(ContractId);
			await ServiceRef.ContractStore.UpsertAsync(Result, ContractOrigin.Opened);
			return Result;
		}

		/// <summary>
		/// Creates a new contract.
		/// </summary>
		/// <param name="TemplateId">The id of the contract template to use.</param>
		/// <param name="Parts">The individual contract parts.</param>
		/// <param name="Parameters">Contract parameters.</param>
		/// <param name="Visibility">The contract's visibility.</param>
		/// <param name="PartsMode">The contract's parts.</param>
		/// <param name="Duration">Duration of the contract.</param>
		/// <param name="ArchiveRequired">Required duration for contract archival.</param>
		/// <param name="ArchiveOptional">Optional duration for contract archival.</param>
		/// <param name="SignAfter">Timestamp of when the contract can be signed at the earliest.</param>
		/// <param name="SignBefore">Timestamp of when the contract can be signed at the latest.</param>
		/// <param name="CanActAsTemplate">Can this contract act as a template itself?</param>
		/// <returns>Smart Contract</returns>
		public async Task<Contract> CreateContract(
			CaseInsensitiveString TemplateId,
			Part[] Parts,
			Parameter[] Parameters,
			ContractVisibility Visibility,
			ContractParts PartsMode,
			Duration Duration,
			Duration ArchiveRequired,
			Duration ArchiveOptional,
			DateTime? SignAfter,
			DateTime? SignBefore,
			bool CanActAsTemplate)
		{
			Contract Result = await this.ContractsClient.CreateContractAsync(TemplateId, Parts, Parameters, Visibility, PartsMode, Duration, ArchiveRequired, ArchiveOptional, SignAfter, SignBefore, CanActAsTemplate);
			await ServiceRef.ContractStore.UpsertAsync(Result, ContractOrigin.Created, true);
			await this.RememberCreatedContractAsync(Result.ContractId);
			return Result;
		}

		/// <summary>
		/// Checks if the current account created a contract. The server's list of created contracts is fetched
		/// at most once per account while the app runs, and contracts created here are added to it.
		/// </summary>
		/// <param name="ContractId">The contract ID.</param>
		/// <returns>If the current account created the contract. False if it can't be determined, for example when offline.</returns>
		public async Task<bool> IsContractCreatorAsync(CaseInsensitiveString ContractId)
		{
			string Account = this.BareJid;

			await this.createdContractsSemaphore.WaitAsync();
			try
			{
				if (this.createdContractIds is null || this.createdContractIdsAccount != Account)
				{
					string[] ContractIds = await this.GetCreatedContractReferences();
					this.createdContractIds = new HashSet<string>(ContractIds, StringComparer.OrdinalIgnoreCase);
					this.createdContractIdsAccount = Account;
				}

				return this.createdContractIds.Contains(ContractId.Value);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
			finally
			{
				this.createdContractsSemaphore.Release();
			}
		}

		/// <summary>
		/// Adds a contract created by the current account to the list used by <see cref="IsContractCreatorAsync"/>.
		/// </summary>
		/// <param name="ContractId">The ID of the created contract.</param>
		private async Task RememberCreatedContractAsync(CaseInsensitiveString ContractId)
		{
			await this.createdContractsSemaphore.WaitAsync();
			try
			{
				if (this.createdContractIds is not null && this.createdContractIdsAccount == this.BareJid)
					this.createdContractIds.Add(ContractId.Value);
			}
			finally
			{
				this.createdContractsSemaphore.Release();
			}
		}

		/// <summary>
		/// Deletes a contract.
		/// </summary>
		/// <param name="ContractId">The id of the contract to delete.</param>
		/// <returns>Smart Contract</returns>
		public async Task<Contract> DeleteContract(CaseInsensitiveString ContractId)
		{
			Contract Contract = await this.ContractsClient.DeleteContractAsync(ContractId);
			await ServiceRef.ContractStore.RemoveAsync(ContractId);
			return Contract;
		}

		/// <summary>
		/// Petitions a contract with the specified id and purpose.
		/// </summary>
		/// <param name="ContractId">The contract id.</param>
		/// <param name="PetitionId">The petition id.</param>
		/// <param name="Purpose">The purpose.</param>
		public async Task PetitionContract(CaseInsensitiveString ContractId, string PetitionId, string Purpose)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync(true);
			await this.ContractsClient.PetitionContractAsync(ContractId, PetitionId, Purpose);
		}

		/// <summary>
		/// Sends a response to a petitioning contract request.
		/// </summary>
		/// <param name="ContractId">The id of the contract.</param>
		/// <param name="PetitionId">The petition id.</param>
		/// <param name="RequestorFullJid">The full Jid of the requestor.</param>
		/// <param name="Response">If the petition is accepted (true) or rejected (false).</param>
		public Task SendPetitionContractResponse(CaseInsensitiveString ContractId, string PetitionId, string RequestorFullJid, bool Response)
		{
			return this.ContractsClient.PetitionContractResponseAsync(ContractId, PetitionId, RequestorFullJid, Response);
		}

		/// <summary>
		/// An event that fires when a petition for a contract is received.
		/// </summary>
		public event EventHandlerAsync<ContractPetitionEventArgs>? PetitionForContractReceived;

		private async Task ContractsClient_PetitionForContractReceived(object? Sender, ContractPetitionEventArgs e)
		{
			await this.PetitionForContractReceived.Raise(this, e);
		}

		/// <summary>
		/// An event that fires when a petitioned contract response is received.
		/// </summary>
		public event EventHandlerAsync<ContractPetitionResponseEventArgs>? PetitionedContractResponseReceived;

		private async Task ContractsClient_PetitionedContractResponseReceived(object? Sender, ContractPetitionResponseEventArgs e)
		{
			try
			{
				await this.PetitionedContractResponseReceived.Raise(this, e);
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		/// <summary>
		/// Event raised when a contract proposal has been received.
		/// </summary>
		public event EventHandlerAsync<ContractProposalEventArgs>? ContractProposalReceived;

		private async Task ContractsClient_ContractProposalReceived(object? Sender, ContractProposalEventArgs e)
		{
			await this.ContractProposalReceived.Raise(this, e);
		}

		/// <summary>
		/// Event raised when contract was updated.
		/// </summary>
		public event EventHandlerAsync<ContractReferenceEventArgs>? ContractUpdated;

		private async Task ContractsClient_ContractUpdated(object? Sender, ContractReferenceEventArgs e)
		{
			await this.ContractUpdated.Raise(this, e);
		}

		/// <summary>
		/// Event raised when contract was signed.
		/// </summary>
		public event EventHandlerAsync<ContractSignedEventArgs>? ContractSigned;

		private async Task ContractsClient_ContractSigned(object? Sender, ContractSignedEventArgs e)
		{
			await this.ContractSigned.Raise(this, e);
		}

		/// <summary>
		/// Event raised when a contract was created by the user's account, for example on another device.
		/// </summary>
		public event EventHandlerAsync<ContractReferenceEventArgs>? ContractCreated;

		private async Task ContractsClient_ContractCreated(object? Sender, ContractReferenceEventArgs e)
		{
			await this.RememberCreatedContractAsync(e.ContractId);
			await this.ContractCreated.Raise(this, e);
		}

		/// <summary>
		/// Event raised when a contract was deleted on the server.
		/// </summary>
		public event EventHandlerAsync<ContractReferenceEventArgs>? ContractDeleted;

		private async Task ContractsClient_ContractDeleted(object? Sender, ContractReferenceEventArgs e)
		{
			await this.ContractDeleted.Raise(this, e);
		}

		/// <summary>
		/// Sends a contract proposal to a recipient.
		/// </summary>
		/// <param name="Contract">Proposed contract.</param>
		/// <param name="Role">Proposed role of recipient.</param>
		/// <param name="To">Recipient Address (Bare or Full JID).</param>
		/// <param name="Message">Optional message included in message.</param>
		public Task SendContractProposal(Contract Contract, string Role, string To, string Message)
		{
			return this.ContractsClient.SendContractProposal(Contract, Role, To, Message);
		}

		#endregion

		#region Attachments

		/// <summary>
		/// Gets an attachment for a contract.
		/// </summary>
		/// <param name="Url">The url of the attachment.</param>
		/// <param name="Timeout">Max timeout allowed when retrieving an attachment.</param>
		/// <param name="SignWith">How the request is signed. For identity attachments, especially for attachments to an identity being created, <see cref="SignWith.CurrentKeys"/> should be used. For requesting attachments relating to a contract, <see cref="SignWith.LatestApprovedId"/> should be used.</param>
		/// <returns>Content-Type, and attachment file.</returns>
		public Task<KeyValuePair<string, TemporaryFile>> GetAttachment(string Url, SignWith SignWith, TimeSpan Timeout)
		{
			return this.ContractsClient.GetAttachmentAsync(Url, SignWith, (int)Timeout.TotalMilliseconds);
		}

		#endregion

		#region Peer Review

		/// <summary>
		/// Sends a petition to a third-party to review a legal identity.
		/// </summary>
		/// <param name="LegalId">The legal id to petition.</param>
		/// <param name="Identity">The legal id to peer review.</param>
		/// <param name="PetitionId">The petition id.</param>
		/// <param name="Purpose">The purpose.</param>
		public async Task PetitionPeerReviewId(CaseInsensitiveString LegalId, LegalIdentity Identity, string PetitionId, string Purpose)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync();
			await this.ContractsClient.AuthorizeAccessToIdAsync(Identity.Id, LegalId, true);

			await this.ContractsClient.PetitionPeerReviewIDAsync(LegalId, Identity, PetitionId, Purpose);
		}

		/// <summary>
		/// Adds an attachment for the peer review.
		/// </summary>
		/// <param name="Identity">The identity to which the attachment should be added.</param>
		/// <param name="ReviewerLegalIdentity">The identity of the reviewer.</param>
		/// <param name="PeerSignature">The raw signature data.</param>
		/// <returns>Legal Identity</returns>
		public async Task<LegalIdentity> AddPeerReviewIdAttachment(LegalIdentity Identity, LegalIdentity ReviewerLegalIdentity, byte[] PeerSignature)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync();
			return await this.ContractsClient.AddPeerReviewIDAttachment(Identity, ReviewerLegalIdentity, PeerSignature);
		}

		/// <summary>
		/// An event that fires when a petition for peer review is received.
		/// </summary>
		public event EventHandlerAsync<SignaturePetitionEventArgs>? PetitionForPeerReviewIdReceived;

		private async Task ContractsClient_PetitionForPeerReviewIdReceived(object? Sender, SignaturePetitionEventArgs e)
		{
			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Petitions,
				Title = ServiceRef.Localizer[nameof(AppResources.NotificationPeerReviewTitle), ToBareJid(e.RequestorBareJid)],
				Body = ServiceRef.Localizer[nameof(AppResources.NotificationPeerReviewBody)],
				Action = NotificationAction.OpenPetition,
				EntityId = e.RequestorBareJid,
				CorrelationId = e.PetitionId,
				Presentation = NotificationPresentation.StoreOnly
			};
			Intent.Extras[NotificationRequests.KindKey] = NotificationRequests.PeerReviewKind;
			Intent.Extras[NotificationRequests.PetitionIdKey] = e.PetitionId ?? string.Empty;
			Intent.Extras[NotificationRequests.SignatoryIdKey] = e.SignatoryIdentityId ?? string.Empty;
			Intent.Extras[NotificationRequests.RequestorIdentityIdKey] = e.RequestorIdentity?.Id ?? string.Empty;
			Intent.Extras[NotificationRequests.PurposeKey] = e.Purpose ?? string.Empty;
			Intent.Extras[NotificationRequests.ContentToSignKey] = Convert.ToBase64String(e.ContentToSign ?? []);
			await AddNotificationAsync(Intent, NotificationSource.Xmpp, SerializeIdentity(e.RequestorIdentity));
			await this.PetitionForPeerReviewIdReceived.Raise(this, e);
		}

		/// <summary>
		/// An event that fires when a petitioned peer review response is received.
		/// </summary>
		public event EventHandlerAsync<SignaturePetitionResponseEventArgs>? PetitionedPeerReviewIdResponseReceived;

		private async Task ContractsClient_PetitionedPeerReviewIdResponseReceived(object? Sender, SignaturePetitionResponseEventArgs e)
		{
			try
			{
				await this.PetitionedPeerReviewIdResponseReceived.Raise(this, e);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertServerAnswerFailedTitle)]);
			}
		}

		/// <summary>
		/// Gets available service providers for buying eDaler.
		/// </summary>
		/// <returns>Available service providers for peer review of identity applications.</returns>
		public async Task<ServiceProviderWithLegalId[]> GetServiceProvidersForPeerReviewAsync()
		{
			try
			{
				return await this.ContractsClient.GetPeerReviewIdServiceProvidersAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return [];
		}

		/// <summary>
		/// Selects a peer-review service as default, for the account, when sending a peer-review request to the
		/// Legal Identity of the Trust Provider hosting the account.
		/// </summary>
		/// <param name="ServiceId">Service ID</param>
		/// <param name="ServiceProvider">Service Provider</param>
		public async Task SelectPeerReviewService(string ServiceId, string ServiceProvider)
		{
			await this.ContractsClient.SelectPeerReviewServiceAsync(ServiceProvider, ServiceId);
		}

		/// <summary>
		/// Receives an address the server pushed for a petition. Only a review service pushes one, for a request the user sent
		/// it, so it is kept only for a request to a review service that still waits, also after the app restarted, when it
		/// comes from the address that holds the service's legal ID, and when it passes <see cref="KycServiceUrlRules"/>. The
		/// first address shortly after the user chose the service opens by itself while the application's page shows; any
		/// other opens when the user asks to open the service again.
		/// </summary>
		/// <param name="Sender">The contracts client.</param>
		/// <param name="e">The address and the petition it is for.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ContractsClient_PetitionClientUrlReceived(object? Sender, PetitionClientUrlEventArgs e)
		{
			try
			{
				await ServiceRef.KycService.ReviewRequests.ReceiveAddressAsync(e.PetitionId, e.ClientUrl, e.FromBareJID);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		#region Signatures

		/// <summary>
		/// Signs binary data with the corresponding private key.
		/// </summary>
		/// <param name="Data">The data to sign.</param>
		/// <param name="SignWith">What keys that can be used to sign the data.</param>
		/// <returns>Signature</returns>
		public async Task<byte[]> Sign(byte[] Data, SignWith SignWith)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync(SignWith != SignWith.CurrentKeys);
			return await this.ContractsClient.SignAsync(Data, SignWith);
		}

		/// <summary>Validates a signature of binary data.</summary>
		/// <param name="legalIdentity">Legal identity used to create the signature.</param>
		/// <param name="data">Binary data to sign-</param>
		/// <param name="signature">Digital signature of data</param>
		/// <returns>
		/// true = Signature is valid.
		/// false = Signature is invalid.
		/// null = Client key algorithm is unknown, and veracity of signature could not be established.
		/// </returns>
		public bool? ValidateSignature(LegalIdentity legalIdentity, byte[] data, byte[] signature)
		{
			return this.ContractsClient.ValidateSignature(legalIdentity, data, signature);
		}

		/// <summary>
		/// Sends a response to a petitioning signature request.
		/// </summary>
		/// <param name="LegalId">Legal Identity petitioned.</param>
		/// <param name="Content">Content to be signed.</param>
		/// <param name="Signature">Digital signature of content, made by the legal identity.</param>
		/// <param name="PetitionId">A petition identifier. This identifier will follow the petition, and can be used
		/// to identify the petition request.</param>
		/// <param name="RequestorFullJid">Full JID of requestor.</param>
		/// <param name="Response">If the petition is accepted (true) or rejected (false).</param>
		public Task SendPetitionSignatureResponse(CaseInsensitiveString LegalId, byte[] Content, byte[] Signature, string PetitionId, string RequestorFullJid, bool Response)
		{
			return this.ContractsClient.PetitionSignatureResponseAsync(LegalId, Content, Signature, PetitionId, RequestorFullJid, Response);
		}

		/// <summary>
		/// An event that fires when a petition for a signature is received.
		/// </summary>
		public event EventHandlerAsync<SignaturePetitionEventArgs>? PetitionForSignatureReceived;

		private async Task ContractsClient_PetitionForSignatureReceived(object? Sender, SignaturePetitionEventArgs e)
		{
			string Title = ServiceRef.Localizer[nameof(AppResources.NotificationPetitionSignatureTitle), ToBareJid(e.RequestorBareJid)];
			string Body = ServiceRef.Localizer[nameof(AppResources.NotificationPetitionSignatureBody)];

			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Petitions,
				Title = Title,
				Body = Body,
				Action = NotificationAction.OpenPetition,
				EntityId = e.RequestorBareJid,
				CorrelationId = e.PetitionId,
				Presentation = NotificationPresentation.StoreOnly
			};

			byte[] ContentToSign = e.ContentToSign ?? [];
			string ContentToSignBase64 = Convert.ToBase64String(ContentToSign);
			string Purpose = e.Purpose ?? string.Empty;
			string RequestorIdentityId = e.RequestorIdentity?.Id ?? string.Empty;

			Intent.Extras["signatoryId"] = e.SignatoryIdentityId ?? string.Empty;
			Intent.Extras["petitionId"] = e.PetitionId ?? string.Empty;
			Intent.Extras["requestorIdentityId"] = RequestorIdentityId;
			Intent.Extras["purpose"] = Purpose;
			Intent.Extras["contentToSign"] = ContentToSignBase64;

			// What the request wants of the ID, so the request page lists the same when it is opened again from Needs you.
			string? RequestedProperties = PetitionHints.Encode(e.Properties);
			if (RequestedProperties is not null)
				Intent.Extras[PetitionHints.PropertiesKey] = RequestedProperties;

			string? RequestedAttachments = PetitionHints.Encode(e.Attachments);
			if (RequestedAttachments is not null)
				Intent.Extras[PetitionHints.AttachmentsKey] = RequestedAttachments;

			await AddNotificationAsync(Intent, NotificationSource.Xmpp, null);
			await this.PetitionForSignatureReceived.Raise(this, e);
		}

		/// <summary>
		/// Event raised when a response to a signature petition has been received.
		/// </summary>
		public event EventHandlerAsync<SignaturePetitionResponseEventArgs>? SignaturePetitionResponseReceived;

		private async Task ContractsClient_PetitionedSignatureResponseReceived(object? Sender, SignaturePetitionResponseEventArgs e)
		{
			try
			{
				await this.SignaturePetitionResponseReceived.Raise(this, e);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertServerAnswerFailedTitle)]);
			}
		}

		#endregion

		#region Provisioning

		/// <summary>
		/// Access to provisioning client, for authorization control, with a check that one is created.
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		private ProvisioningClient ProvisioningClient
		{
			get
			{
				if (this.provisioningClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ProvisioningServiceNotFound)]);

				return this.provisioningClient;
			}
		}

		private async Task ProvisioningClient_IsFriendQuestion(object? Sender, IsFriendEventArgs e)
		{
			if (IsOwnProvisioningService(e.From))
			{
				ThingAccessRequest Request = new(ThingAccessKind.Connect, e.JID, e.RemoteJID, e.Key) { ProvisioningService = e.From };
				await StoreThingAccessRequestAsync(Request);
			}
		}

		private async Task ProvisioningClient_CanReadQuestion(object? Sender, CanReadEventArgs e)
		{
			if (IsOwnProvisioningService(e.From))
			{
				ThingAccessRequest Request = new(ThingAccessKind.Read, e.JID, e.RemoteJID, e.Key)
				{
					ProvisioningService = e.From,
					NodeId = e.NodeId ?? string.Empty,
					SourceId = e.SourceId ?? string.Empty,
					Partition = e.Partition ?? string.Empty,
					ReadingTypes = (ThingReadingTypes)(int)e.FieldTypes,
					Fields = e.Fields,
					UserTokens = e.UserTokens,
					ServiceTokens = e.ServiceTokens,
					DeviceTokens = e.DeviceTokens
				};
				await StoreThingAccessRequestAsync(Request);
			}
		}

		/// <summary>
		/// Gets if a question about one of the user's things comes from the account's own provisioning service, the only
		/// one whose questions are stored and answered. A question from anywhere else is ignored.
		/// </summary>
		/// <param name="From">The address the question came from.</param>
		/// <returns>If it is the account's provisioning service.</returns>
		private static bool IsOwnProvisioningService(string From)
		{
			string? Provisioning = ServiceRef.TagProfile.ProvisioningJid;
			return From.IndexOfAny(clientChars) < 0 && !string.IsNullOrEmpty(Provisioning) &&
				string.Equals(From, Provisioning, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Stores a question about one of the user's things as a notification, so it waits under Needs you.
		/// </summary>
		/// <param name="Request">The question.</param>
		private static async Task StoreThingAccessRequestAsync(ThingAccessRequest Request)
		{
			NotificationIntent Intent = await ThingAccessNotifications.CreateIntentAsync(Request);
			await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().AddAsync(Intent, NotificationSource.Xmpp, null, CancellationToken.None);
		}

		private async Task ProvisioningClient_CanControlQuestion(object? Sender, CanControlEventArgs e)
		{
			if (IsOwnProvisioningService(e.From))
			{
				ThingAccessRequest Request = new(ThingAccessKind.Control, e.JID, e.RemoteJID, e.Key)
				{
					ProvisioningService = e.From,
					NodeId = e.NodeId ?? string.Empty,
					SourceId = e.SourceId ?? string.Empty,
					Partition = e.Partition ?? string.Empty,
					Parameters = e.Parameters,
					UserTokens = e.UserTokens,
					ServiceTokens = e.ServiceTokens,
					DeviceTokens = e.DeviceTokens
				};
				await StoreThingAccessRequestAsync(Request);
			}
		}

		private static readonly char[] clientChars = ['@', '/'];

		/// <summary>
		/// JID of provisioning service.
		/// </summary>
		public string ProvisioningServiceJid => this.ProvisioningClient.ProvisioningServerAddress;

		/// <summary>
		/// Sends a response to a previous "Is Friend" question.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="IsFriend">If the response is yes or no.</param>
		/// <param name="Range">The range of the response.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void IsFriendResponse(string ProvisioningServiceJID, string JID, string RemoteJID, string Key, bool IsFriend,
			RuleRange Range, EventHandlerAsync<IqResultEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.IsFriendResponse(ProvisioningServiceJID, JID, RemoteJID, Key, IsFriend, Range, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Control" question, for all future requests.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanControl">If the caller is allowed to control the device.</param>
		/// <param name="ParameterNames">Parameter names allowed</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanControlResponseAll(string ProvisioningServiceJID, string JID, string RemoteJID, string Key, bool CanControl,
			string[]? ParameterNames, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.CanControlResponseAll(ProvisioningServiceJID, JID, RemoteJID, Key, CanControl, ParameterNames,
				Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Control" question, based on the JID of the caller.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanControl">If the caller is allowed to control the device.</param>
		/// <param name="ParameterNames">Parameter names allowed</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanControlResponseCaller(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanControl, string[]? ParameterNames, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.CanControlResponseCaller(ProvisioningServiceJID, JID, RemoteJID, Key, CanControl,
				ParameterNames, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Control" question, based on the domain of the caller.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanControl">If the caller is allowed to control the device.</param>
		/// <param name="ParameterNames">Parameter names allowed</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanControlResponseDomain(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanControl, string[]? ParameterNames, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.CanControlResponseDomain(ProvisioningServiceJID, JID, RemoteJID, Key, CanControl,
				ParameterNames, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Control" question, based on a device token.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanControl">If the caller is allowed to control the device.</param>
		/// <param name="ParameterNames">Parameter names allowed</param>
		/// <param name="Token">Token.</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanControlResponseDevice(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanControl, string[]? ParameterNames, string Token, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback,
			object? State)
		{
			this.ProvisioningClient.CanControlResponseDevice(ProvisioningServiceJID, JID, RemoteJID, Key, CanControl,
				ParameterNames, Token, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Control" question, based on a service token.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanControl">If the caller is allowed to control the device.</param>
		/// <param name="ParameterNames">Parameter names allowed</param>
		/// <param name="Token">Token.</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanControlResponseService(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanControl, string[]? ParameterNames, string Token, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback,
			object? State)
		{
			this.ProvisioningClient.CanControlResponseService(ProvisioningServiceJID, JID, RemoteJID, Key, CanControl,
				ParameterNames, Token, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Control" question, based on a user token.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanControl">If the caller is allowed to control the device.</param>
		/// <param name="ParameterNames">Parameter names allowed</param>
		/// <param name="Token">Token.</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanControlResponseUser(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanControl, string[]? ParameterNames, string Token, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback,
			object? State)
		{
			this.ProvisioningClient.CanControlResponseUser(ProvisioningServiceJID, JID, RemoteJID, Key, CanControl,
				ParameterNames, Token, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Read" question, for all future requests.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanRead">If the caller is allowed to control the device.</param>
		/// <param name="FieldTypes">Field types allowed.</param>
		/// <param name="FieldNames">Field names allowed</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanReadResponseAll(string ProvisioningServiceJID, string JID, string RemoteJID, string Key, bool CanRead,
			FieldType FieldTypes, string[]? FieldNames, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.CanReadResponseAll(ProvisioningServiceJID, JID, RemoteJID, Key, CanRead, FieldTypes, FieldNames,
				Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Read" question, based on the JID of the caller.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanRead">If the caller is allowed to control the device.</param>
		/// <param name="FieldTypes">Field types allowed.</param>
		/// <param name="FieldNames">Field names allowed</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanReadResponseCaller(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanRead, FieldType FieldTypes, string[]? FieldNames, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.CanReadResponseCaller(ProvisioningServiceJID, JID, RemoteJID, Key, CanRead,
				FieldTypes, FieldNames, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Read" question, based on the domain of the caller.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanRead">If the caller is allowed to control the device.</param>
		/// <param name="FieldTypes">Field types allowed.</param>
		/// <param name="FieldNames">Field names allowed</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanReadResponseDomain(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanRead, FieldType FieldTypes, string[]? FieldNames, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.CanReadResponseDomain(ProvisioningServiceJID, JID, RemoteJID, Key, CanRead,
				FieldTypes, FieldNames, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Read" question, based on a device token.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanRead">If the caller is allowed to control the device.</param>
		/// <param name="FieldTypes">Field types allowed.</param>
		/// <param name="FieldNames">Field names allowed</param>
		/// <param name="Token">Token.</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanReadResponseDevice(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanRead, FieldType FieldTypes, string[]? FieldNames, string Token, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback,
			object? State)
		{
			this.ProvisioningClient.CanReadResponseDevice(ProvisioningServiceJID, JID, RemoteJID, Key, CanRead,
				FieldTypes, FieldNames, Token, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Read" question, based on a service token.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanRead">If the caller is allowed to control the device.</param>
		/// <param name="FieldTypes">Field types allowed.</param>
		/// <param name="FieldNames">Field names allowed</param>
		/// <param name="Token">Token.</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanReadResponseService(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanRead, FieldType FieldTypes, string[]? FieldNames, string Token, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback,
			object? State)
		{
			this.ProvisioningClient.CanReadResponseService(ProvisioningServiceJID, JID, RemoteJID, Key, CanRead,
				FieldTypes, FieldNames, Token, Node, Callback, State);
		}

		/// <summary>
		/// Sends a response to a previous "Can Read" question, based on a user token.
		/// </summary>
		/// <param name="ProvisioningServiceJID">Provisioning service JID.</param>
		/// <param name="JID">JID of device asking the question.</param>
		/// <param name="RemoteJID">JID of caller.</param>
		/// <param name="Key">Key corresponding to request.</param>
		/// <param name="CanRead">If the caller is allowed to control the device.</param>
		/// <param name="FieldTypes">Field types allowed.</param>
		/// <param name="FieldNames">Field names allowed</param>
		/// <param name="Token">Token.</param>
		/// <param name="Node">Optional node reference. Can be null or Waher.Things.ThingReference.Empty.</param>
		/// <param name="Callback">Optional callback method to call, when response to request has been received.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void CanReadResponseUser(string ProvisioningServiceJID, string JID, string RemoteJID, string Key,
			bool CanRead, FieldType FieldTypes, string[]? FieldNames, string Token, IThingReference Node, EventHandlerAsync<IqResultEventArgs> Callback,
			object? State)
		{
			this.ProvisioningClient.CanReadResponseUser(ProvisioningServiceJID, JID, RemoteJID, Key, CanRead,
				FieldTypes, FieldNames, Token, Node, Callback, State);
		}

		/// <summary>
		/// Deletes the rules of a device.
		/// </summary>
		/// <param name="ServiceJID">JID of provisioning service.</param>
		/// <param name="DeviceJID">Bare JID of device whose rules are to be deleted. If null, all owned devices will get their rules deleted.</param>
		/// <param name="NodeId">Optional Node ID of device.</param>
		/// <param name="SourceId">Optional Source ID of device.</param>
		/// <param name="Partition">Optional Partition of device.</param>
		/// <param name="Callback">Method to call when response is returned.</param>
		/// <param name="State">State object to pass on to callback method.</param>
		public void DeleteDeviceRules(string ServiceJID, string DeviceJID, string NodeId, string SourceId, string Partition,
			EventHandlerAsync<IqResultEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.DeleteDeviceRules(ServiceJID, DeviceJID, NodeId, SourceId, Partition, Callback, State);
		}

		#endregion

		#region IoT

		/// <summary>
		/// Access to sensor client, for sensor data readout and subscription, with a check that one is created.
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		private SensorClient SensorClient
		{
			get
			{
				if (this.sensorClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.SensorServiceNotFound)]);

				return this.sensorClient;
			}
		}

		/// <summary>
		/// Access to control client, for access to actuators, with a check that one is created.
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		private ControlClient ControlClient
		{
			get
			{
				if (this.controlClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ControlServiceNotFound)]);

				return this.controlClient;
			}
		}

		/// <summary>
		/// Access to concentrator client, for administrative purposes of concentrators, with a check that one is created.
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		private ConcentratorClient ConcentratorClient
		{
			get
			{
				if (this.concentratorClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.ConcentratorServiceNotFound)]);

				return this.concentratorClient;
			}
		}

		/// <summary>
		/// Gets a (partial) list of my devices.
		/// </summary>
		/// <param name="Offset">Start offset of list</param>
		/// <param name="MaxCount">Maximum number of items in response.</param>
		/// <returns>Found devices, and if there are more devices available.</returns>
		public Task<(SearchResultThing[], bool)> GetMyDevices(int Offset, int MaxCount)
		{
			TaskCompletionSource<(SearchResultThing[], bool)> Result = new();

			this.ProvisioningClient.GetDevices(Offset, MaxCount, (sender, e) =>
			{
				if (e.Ok)
					Result.TrySetResult((e.Things, e.More));
				else
					Result.TrySetException(e.StanzaError ?? new Exception(ServiceRef.Localizer[nameof(AppResources.UnableToGetListOfMyDevices)]));

				return Task.CompletedTask;
			}, null);

			return Result.Task;
		}

		/// <summary>
		/// Gets the full list of my devices.
		/// </summary>
		/// <returns>Complete list of my devices.</returns>
		public async Task<SearchResultThing[]> GetAllMyDevices()
		{
			(SearchResultThing[] Things, bool More) = await this.GetMyDevices(0, Constants.BatchSizes.DeviceBatchSize);
			if (!More)
				return Things;

			List<SearchResultThing> Result = [];
			int Offset = Things.Length;

			Result.AddRange(Things);

			while (More)
			{
				(Things, More) = await this.GetMyDevices(Offset, Constants.BatchSizes.DeviceBatchSize);
				Result.AddRange(Things);
				Offset += Things.Length;
			}

			return [.. Result];
		}

		/// <summary>
		/// Gets the certificate the corresponds to a token. This certificate can be used
		/// to identify services, devices or users. Tokens are challenged to make sure they
		/// correspond to the holder of the private part of the corresponding certificate.
		/// </summary>
		/// <param name="Token">Token corresponding to the requested certificate.</param>
		/// <param name="Callback">Callback method called, when certificate is available.</param>
		/// <param name="State">State object that will be passed on to the callback method.</param>
		public void GetCertificate(string Token, EventHandlerAsync<CertificateEventArgs> Callback, object? State)
		{
			this.ProvisioningClient.GetCertificate(Token, Callback, State);
		}

		/// <summary>
		/// Gets a control form from an actuator.
		/// </summary>
		/// <param name="To">Address of actuator.</param>
		/// <param name="Language">Language</param>
		/// <param name="Callback">Method to call when response is returned.</param>
		/// <param name="State">State object.</param>
		/// <param name="Nodes">Node references</param>
		public void GetControlForm(string To, string Language, EventHandlerAsync<DataFormEventArgs> Callback, object? State,
			params ThingReference[] Nodes)
		{
			this.ControlClient.GetForm(To, Language, Callback, State, Nodes);
		}

		/// <summary>
		/// Sends the values the user changed in a thing's control form to the thing that sent the form, for the nodes the form
		/// was fetched for, and waits for the thing's answer. The request goes through the client connected now, even when the
		/// form was fetched through an earlier one.
		/// </summary>
		/// <remarks>
		/// The request is the one <see cref="Waher.Networking.XMPP.Control.ControlClient"/> sends from a control form. The
		/// library sends it through the client the form was fetched with, which is disposed when the app goes to the background
		/// and connects again with a new client, so a form kept open meanwhile could never be sent.
		/// </remarks>
		/// <param name="Form">The control form, as <see cref="GetControlForm"/> got it, with the user's values set. Fields whose
		/// value is not known, and read-only fields, are left out.</param>
		/// <param name="Timeout">How long to wait for the answer.</param>
		/// <param name="Cancellation">Stops waiting, when the user leaves.</param>
		/// <returns>The answer, or null if none came in time. When the thing applied the changes, the answer's first element is
		/// the control protocol's <c>resp</c> element, which lists the nodes and parameters the owner allowed when it allowed only
		/// some.</returns>
		/// <exception cref="OperationCanceledException">If <paramref name="Cancellation"/> stopped the wait.</exception>
		public async Task<IqResultEventArgs?> SetControlFormAsync(DataForm Form, TimeSpan Timeout, CancellationToken Cancellation)
		{
			TaskCompletionSource<IqResultEventArgs> Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
			ThingReference[] Nodes = Form.State as ThingReference[] ?? [];
			StringBuilder Xml = new();

			Xml.Append("<set xmlns='");
			Xml.Append(Waher.Networking.XMPP.Control.ControlClient.NamespaceControlCurrent);
			Xml.Append("'>");

			foreach (ThingReference Node in Nodes)
			{
				Xml.Append("<nd id='");
				Xml.Append(XML.Encode(Node.NodeId));

				if (!string.IsNullOrEmpty(Node.SourceId))
				{
					Xml.Append("' src='");
					Xml.Append(XML.Encode(Node.SourceId));
				}

				if (!string.IsNullOrEmpty(Node.Partition))
				{
					Xml.Append("' pt='");
					Xml.Append(XML.Encode(Node.Partition));
				}

				Xml.Append("'/>");
			}

			Form.SerializeSubmit(Xml);
			Xml.Append("</set>");

			Task Callback(object? Sender, IqResultEventArgs Args)
			{
				Done.TrySetResult(Args);
				return Task.CompletedTask;
			}

			await this.XmppClient.SendIqSet(Form.From, Xml.ToString(), Callback, null);

			try
			{
				return await Done.Task.WaitAsync(Timeout, Cancellation);
			}
			catch (TimeoutException)
			{
				return null;
			}
		}

		/// <summary>
		/// Requests a sensor data readout.
		/// </summary>
		/// <param name="Destination">JID of sensor to read.</param>
		/// <param name="Types">Field Types to read.</param>
		/// <returns>Request object maintaining the current status of the request.</returns>
		public Task<SensorDataClientRequest> RequestSensorReadout(string Destination, FieldType Types)
		{
			return this.SensorClient.RequestReadout(Destination, Types);
		}

		/// <summary>
		/// Requests a sensor data readout.
		/// </summary>
		/// <param name="Destination">JID of sensor to read.</param>
		/// <param name="Nodes">Array of nodes to read. Can be null or empty, if reading a sensor that is not a concentrator.</param>
		/// <param name="Types">Field Types to read.</param>
		/// <returns>Request object maintaining the current status of the request.</returns>
		public Task<SensorDataClientRequest> RequestSensorReadout(string Destination, ThingReference[] Nodes, FieldType Types)
		{
			return this.SensorClient.RequestReadout(Destination, Nodes, Types);
		}

		#endregion

		#region e-Daler

		private readonly Dictionary<string, Wallet.Transaction> currentTransactions = [];
		private readonly object balanceSynch = new();
		private Balance? lastBalance = null;
		private string? lastBalanceAccount = null;
		private DateTime lastBalanceReceived = DateTime.MinValue;
		private bool lastBalanceStored = false;
		private DateTime lastEDalerEvent = DateTime.MinValue;

		/// <summary>
		/// Reference to the e-Daler client implementing the e-Daler XMPP extension
		/// Note: Do not make public. Reference only from inside the XmppService class.
		/// </summary>
		private EDalerClient EDalerClient
		{
			get
			{
				if (this.eDalerClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.EDalerServiceNotFound)]);

				return this.eDalerClient;
			}
		}

		private void RegisterEDalerEventHandlers(EDalerClient Client)
		{
			Client.BalanceUpdated += this.EDalerClient_BalanceUpdated;
			Client.BuyEDalerOptionsClientUrlReceived += this.NeuroWallet_BuyEDalerOptionsClientUrlReceived;
			Client.BuyEDalerOptionsCompleted += this.NeuroWallet_BuyEDalerOptionsCompleted;
			Client.BuyEDalerOptionsError += this.NeuroWallet_BuyEDalerOptionsError;
			Client.BuyEDalerClientUrlReceived += this.NeuroWallet_BuyEDalerClientUrlReceived;
			Client.BuyEDalerCompleted += this.NeuroWallet_BuyEDalerCompleted;
			Client.BuyEDalerError += this.NeuroWallet_BuyEDalerError;
			Client.SellEDalerOptionsClientUrlReceived += this.NeuroWallet_SellEDalerOptionsClientUrlReceived;
			Client.SellEDalerOptionsCompleted += this.NeuroWallet_SellEDalerOptionsCompleted;
			Client.SellEDalerOptionsError += this.NeuroWallet_SellEDalerOptionsError;
			Client.SellEDalerClientUrlReceived += this.NeuroWallet_SellEDalerClientUrlReceived;
			Client.SellEDalerCompleted += this.NeuroWallet_SellEDalerCompleted;
			Client.SellEDalerError += this.NeuroWallet_SellEDalerError;
		}

		private async Task EDalerClient_BalanceUpdated(object? _, BalanceEventArgs e)
		{
			this.KeepBalance(e.Balance);
			this.lastEDalerEvent = DateTime.Now;

			string Title = ServiceRef.Localizer[nameof(AppResources.NotificationBalanceUpdatedTitle)];
			string Body = ServiceRef.Localizer[nameof(AppResources.NotificationBalanceUpdatedBody)];

			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.EDaler,
				Title = Title,
				Body = Body,
				Action = NotificationAction.OpenBalance,
				EntityId = e.Balance?.Currency,
				CorrelationId = e.Balance?.Currency,
				Presentation = NotificationPresentation.StoreOnly
			};

			await AddNotificationAsync(Intent, NotificationSource.Xmpp, null);
			await this.EDalerBalanceUpdated.Raise(this, e);
		}

		/// <summary>
		/// Event raised when balance has been updated
		/// </summary>
		public event EventHandlerAsync<BalanceEventArgs>? EDalerBalanceUpdated;

		/// <summary>
		/// Last balance of the account signed in now: the last one received from the server, or, before the first one since
		/// the app started, the one stored on the phone. Null when there is none.
		/// </summary>
		public Balance? LastEDalerBalance => this.GetLastEDalerBalance(out _);

		/// <summary>
		/// When, in UTC, the server last sent the balance or answered a request for it, also before the app started for a
		/// balance stored on the phone. <see cref="DateTime.MinValue"/> when there is no balance of the account signed in
		/// now.
		/// </summary>
		public DateTime LastEDalerBalanceReceived
		{
			get
			{
				_ = this.GetLastEDalerBalance(out DateTime Received);
				return Received;
			}
		}

		/// <summary>
		/// Gets the last balance of the account signed in now, as <see cref="LastEDalerBalance"/>, and when it was received,
		/// as <see cref="LastEDalerBalanceReceived"/>, read together.
		/// </summary>
		/// <param name="Received">When, in UTC, the balance was received, or <see cref="DateTime.MinValue"/> when there is
		/// none.</param>
		/// <returns>The balance, or null when there is none.</returns>
		public Balance? GetLastEDalerBalance(out DateTime Received)
		{
			lock (this.balanceSynch)
			{
				Balance? Kept = this.KeptBalance();
				Received = Kept is null ? DateTime.MinValue : this.lastBalanceReceived;
				return Kept;
			}
		}

		/// <summary>
		/// The balance last received over the current connection, or null when none has been received since the app
		/// connected. While connected, the server sends each change of the balance, so it stays current. A balance stored on
		/// the phone before the app started is never current.
		/// </summary>
		public Balance? CurrentEDalerBalance
		{
			get
			{
				if (!this.IsOnline)
					return null;

				lock (this.balanceSynch)
				{
					Balance? Kept = this.KeptBalance();
					if (Kept is null || this.lastBalanceStored || this.lastBalanceReceived < this.connectedSince)
						return null;

					return Kept;
				}
			}
		}

		/// <summary>
		/// Timepoint of last event.
		/// </summary>
		public DateTime LastEDalerEvent => this.lastEDalerEvent;

		/// <summary>
		/// Tries to parse an eDaler URI.
		/// </summary>
		/// <param name="Uri">URI string.</param>
		/// <param name="Parsed">Parsed eDaler URI, if successful.</param>
		/// <param name="Reason">Error message, if not able to parse URI.</param>
		/// <returns>If URI string could be parsed.</returns>
		public bool TryParseEDalerUri(string Uri, out EDalerUri Parsed, out string Reason)
		{
			return EDalerUri.TryParse(Uri, out Parsed, out Reason);
		}

		/// <summary>
		/// Tries to decrypt an encrypted private message.
		/// </summary>
		/// <param name="EncryptedMessage">Encrypted message.</param>
		/// <param name="PublicKey">Public key used.</param>
		/// <param name="TransactionId">ID of transaction containing the encrypted message.</param>
		/// <param name="RemoteEndpoint">Remote endpoint</param>
		/// <returns>Decrypted string, if successful, or null, if not.</returns>
		public async Task<string> TryDecryptMessage(byte[] EncryptedMessage, byte[] PublicKey, Guid TransactionId, string RemoteEndpoint, bool LocalIsRecipient)
		{
			try
			{
				return await this.EDalerClient.DecryptMessage(EncryptedMessage, PublicKey, TransactionId, RemoteEndpoint, LocalIsRecipient);
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
				return string.Empty;
			}
		}

		/// <summary>
		/// Sends an eDaler URI to the eDaler service.
		/// </summary>
		/// <param name="Uri">eDaler URI</param>
		/// <returns>Transaction object containing information about the processed URI.</returns>
		public Task<EDaler.Transaction> SendEDalerUri(string Uri)
		{
			return this.EDalerClient.SendEDalerUriAsync(Uri);
		}

		/// <summary>
		/// Gets account events available for the wallet.
		/// </summary>
		/// <param name="MaxCount">Maximum number of events to return.</param>
		/// <returns>Events found, and if more events are available.</returns>
		public Task<(AccountEvent[], bool)> GetEDalerAccountEvents(int MaxCount)
		{
			return this.EDalerClient.GetAccountEventsAsync(MaxCount);
		}

		/// <summary>
		/// Gets account events available for the wallet.
		/// </summary>
		/// <param name="MaxCount">Maximum number of events to return.</param>
		/// <param name="From">From what point in time events should be returned.</param>
		/// <returns>Events found, and if more events are available.</returns>
		public Task<(AccountEvent[], bool)> GetEDalerAccountEvents(int MaxCount, DateTime From)
		{
			return this.EDalerClient.GetAccountEventsAsync(MaxCount, From);
		}

		/// <summary>
		/// Gets the current account balance.
		/// </summary>
		/// <returns>Current account balance.</returns>
		public async Task<Balance> GetEDalerBalance()
		{
			Balance Balance = await this.EDalerClient.GetBalanceAsync();

			return this.KeepBalance(Balance);
		}

		/// <summary>
		/// Keeps a balance received from the server, and stores it on the phone, unless the balance already received for the
		/// account since the app started is newer. A request's answer can arrive after the server sent a newer balance. A
		/// balance that arrives after the account was removed from the phone is neither kept nor stored.
		/// </summary>
		/// <param name="Balance">The balance received.</param>
		/// <returns>The balance kept: the one received, or the newer one kept before it.</returns>
		private Balance KeepBalance(Balance Balance)
		{
			lock (this.balanceSynch)
			{
				if (string.IsNullOrEmpty(this.accountName) || string.IsNullOrEmpty(this.domainName))
					return Balance;

				Balance? Kept = this.KeptBalance();

				if (Kept is not null && !BalanceRules.Replaces(Kept.Timestamp, this.lastBalanceStored, Balance.Timestamp))
					return Kept;

				this.lastBalance = Balance;
				this.lastBalanceAccount = this.BalanceAccount;
				this.lastBalanceReceived = DateTime.UtcNow;
				this.lastBalanceStored = false;
				this.StoreBalance(Balance, this.lastBalanceReceived);

				return Balance;
			}
		}

		/// <summary>
		/// Gets the balance kept, if it is of the account signed in now. A balance of an account removed from the phone is
		/// never shown for the next one, whose server timestamp may be older. Until a balance of the account is received, the
		/// one stored on the phone for it is kept, if any. Called while <see cref="balanceSynch"/> is held.
		/// </summary>
		/// <returns>The balance kept, or null.</returns>
		private Balance? KeptBalance()
		{
			string Account = this.BalanceAccount;

			if (!string.Equals(this.lastBalanceAccount, Account, StringComparison.OrdinalIgnoreCase))
			{
				ITagProfile Profile = ServiceRef.TagProfile;
				Balance? Stored = StoredBalance(Profile, Account);

				this.lastBalance = Stored;
				this.lastBalanceAccount = Stored is null ? null : Account;
				this.lastBalanceReceived = Stored is null ? DateTime.MinValue : Profile.LastEDalerBalanceUpdate ?? DateTime.MinValue;
				this.lastBalanceStored = Stored is not null;
			}

			return this.lastBalance;
		}

		/// <summary>
		/// Gets the balance stored on the phone for an account.
		/// </summary>
		/// <param name="Profile">The profile the balance is stored in.</param>
		/// <param name="Account">The account, as account@domain.</param>
		/// <returns>The stored balance, or null when none is stored for the account.</returns>
		private static Balance? StoredBalance(ITagProfile Profile, string Account)
		{
			if (Profile.LastEDalerBalanceTimestamp is not DateTime Timestamp || string.IsNullOrEmpty(Profile.LastEDalerBalanceCurrency) ||
				!string.Equals(Profile.LastEDalerBalanceAccount, Account, StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}

			return new Balance(Timestamp, Profile.LastEDalerBalanceDecimal, Profile.LastEDalerBalanceReserved, Profile.LastEDalerBalanceCurrency,
				null);
		}

		/// <summary>
		/// Stores a balance received from the server on the phone, so it is shown after a restart, also offline. Called while
		/// <see cref="balanceSynch"/> is held, so balances are stored in the order they are kept. The account is cleared
		/// first and set last, so a profile saved while the balance is written never names an account for another account's
		/// balance. A failure is logged, since the balance is still kept and shown.
		/// </summary>
		/// <param name="Balance">The balance received.</param>
		/// <param name="Received">When, in UTC, it was received.</param>
		private void StoreBalance(Balance Balance, DateTime Received)
		{
			try
			{
				ITagProfile Profile = ServiceRef.TagProfile;

				Profile.LastEDalerBalanceAccount = null;
				Profile.LastEDalerBalanceDecimal = Balance.Amount;
				Profile.LastEDalerBalanceReserved = Balance.Reserved;
				Profile.LastEDalerBalanceCurrency = Balance.Currency?.Value;
				Profile.LastEDalerBalanceTimestamp = Balance.Timestamp;
				Profile.LastEDalerBalanceUpdate = Received;
				Profile.LastEDalerBalanceAccount = this.BalanceAccount;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// The account signed in now, which the balance kept belongs to.
		/// </summary>
		private string BalanceAccount => this.accountName + "@" + this.domainName;

		/// <summary>
		/// Gets pending payments
		/// </summary>
		/// <returns>(Total amount, currency, items)</returns>
		public Task<(decimal, string, PendingPayment[])> GetPendingEDalerPayments()
		{
			return this.EDalerClient.GetPendingPayments();
		}

		/// <summary>
		/// Creates a full payment URI.
		/// </summary>
		/// <param name="ToBareJid">To whom the payment is to be made.</param>
		/// <param name="Amount">Amount of eDaler to pay.</param>
		/// <param name="AmountExtra">Any amount extra of eDaler to pay.</param>
		/// <param name="Currency">Currency to pay.</param>
		/// <param name="ValidNrDays">For how many days the URI should be valid.</param>
		/// <returns>Signed payment URI.</returns>
		public async Task<string> CreateFullEDalerPaymentUri(string ToBareJid, decimal Amount, decimal? AmountExtra, string Currency, int ValidNrDays)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync(true);
			this.lastEDalerEvent = DateTime.Now;
			return await this.EDalerClient.CreateFullPaymentUri(ToBareJid, Amount, AmountExtra, Currency, ValidNrDays);
		}

		/// <summary>
		/// Creates a full payment URI.
		/// </summary>
		/// <param name="ToBareJid">To whom the payment is to be made.</param>
		/// <param name="Amount">Amount of eDaler to pay.</param>
		/// <param name="AmountExtra">Any amount extra of eDaler to pay.</param>
		/// <param name="Currency">Currency to pay.</param>
		/// <param name="ValidNrDays">For how many days the URI should be valid.</param>
		/// <param name="Message">Unencrypted message to send to recipient.</param>
		/// <returns>Signed payment URI.</returns>
		public async Task<string> CreateFullEDalerPaymentUri(string ToBareJid, decimal Amount, decimal? AmountExtra, string Currency, int ValidNrDays, string Message)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync(true);
			this.lastEDalerEvent = DateTime.Now;
			return await this.EDalerClient.CreateFullPaymentUri(ToBareJid, Amount, AmountExtra, Currency, ValidNrDays, Message);
		}

		/// <summary>
		/// Creates a full payment URI.
		/// </summary>
		/// <param name="To">To whom the payment is to be made.</param>
		/// <param name="Amount">Amount of eDaler to pay.</param>
		/// <param name="AmountExtra">Any amount extra of eDaler to pay.</param>
		/// <param name="Currency">Currency to pay.</param>
		/// <param name="ValidNrDays">For how many days the URI should be valid.</param>
		/// <returns>Signed payment URI.</returns>
		public async Task<string> CreateFullEDalerPaymentUri(LegalIdentity To, decimal Amount, decimal? AmountExtra, string Currency, int ValidNrDays)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync(true);
			this.lastEDalerEvent = DateTime.Now;
			return await this.EDalerClient.CreateFullPaymentUri(To, Amount, AmountExtra, Currency, ValidNrDays);
		}

		/// <summary>
		/// Creates a full payment URI.
		/// </summary>
		/// <param name="To">To whom the payment is to be made.</param>
		/// <param name="Amount">Amount of eDaler to pay.</param>
		/// <param name="AmountExtra">Any amount extra of eDaler to pay.</param>
		/// <param name="Currency">Currency to pay.</param>
		/// <param name="ValidNrDays">For how many days the URI should be valid.</param>
		/// <param name="PrivateMessage">Message to be sent to recipient. Message will be end-to-end encrypted.</param>
		/// <returns>Signed payment URI.</returns>
		public async Task<string> CreateFullEDalerPaymentUri(LegalIdentity To, decimal Amount, decimal? AmountExtra, string Currency, int ValidNrDays, string PrivateMessage)
		{
			await BurnedKeyBlocking.EnsureKeysNotBurnedAsync(true);
			this.lastEDalerEvent = DateTime.Now;
			return await this.EDalerClient.CreateFullPaymentUri(To, Amount, AmountExtra, Currency, ValidNrDays, PrivateMessage);
		}

		/// <summary>
		/// Creates an incomplete PayMe-URI.
		/// </summary>
		/// <param name="BareJid">To whom the payment is to be made.</param>
		/// <param name="Amount">Amount of eDaler to pay.</param>
		/// <param name="AmountExtra">Any amount extra of eDaler to pay.</param>
		/// <param name="Currency">Currency to pay.</param>
		/// <param name="Message">Message to be sent to recipient (not encrypted).</param>
		/// <returns>Incomplete PayMe-URI.</returns>
		public string CreateIncompleteEDalerPayMeUri(string BareJid, decimal? Amount, decimal? AmountExtra, string Currency, string Message)
		{
			return this.EDalerClient.CreateIncompletePayMeUri(BareJid, Amount, AmountExtra, Currency, Message);
		}

		/// <summary>
		/// Creates an incomplete PayMe-URI.
		/// </summary>
		/// <param name="To">To whom the payment is to be made.</param>
		/// <param name="Amount">Amount of eDaler to pay.</param>
		/// <param name="AmountExtra">Any amount extra of eDaler to pay.</param>
		/// <param name="Currency">Currency to pay.</param>
		/// <param name="PrivateMessage">Message to be sent to recipient. Message will be end-to-end encrypted in payment.
		/// But the message will be unencrypted in the incomplete PeyMe URI.</param>
		/// <returns>Incomplete PayMe-URI.</returns>
		public string CreateIncompleteEDalerPayMeUri(LegalIdentity To, decimal? Amount, decimal? AmountExtra, string Currency, string PrivateMessage)
		{
			return this.EDalerClient.CreateIncompletePayMeUri(To, Amount, AmountExtra, Currency, PrivateMessage);
		}

		/// <summary>
		/// Gets available service providers for buying eDaler.
		/// </summary>
		/// <returns>Available service providers.</returns>
		public async Task<IBuyEDalerServiceProvider[]> GetServiceProvidersForBuyingEDalerAsync()
		{
			return await this.EDalerClient.GetServiceProvidersForBuyingEDalerAsync();
		}

		/// <summary>
		/// Initiates the process of getting available options for buying of eDaler using a service provider that
		/// uses a smart contract.
		/// </summary>
		/// <param name="ServiceId">Service ID</param>
		/// <param name="ServiceProvider">Service Provider</param>
		/// <returns>Transaction ID</returns>
		public async Task<OptionsTransaction> InitiateBuyEDalerGetOptions(string ServiceId, string ServiceProvider)
		{
			string TransactionId = Guid.NewGuid().ToString();
			string SuccessUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "beos"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));
			string FailureUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "beof"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));
			string CancelUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "beoc"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));

			TransactionId = await this.EDalerClient.InitiateGetOptionsBuyEDalerAsync(ServiceId, ServiceProvider, TransactionId, SuccessUrl, FailureUrl, CancelUrl);
			OptionsTransaction Result = new(TransactionId, this.ForgetTransaction);

			lock (this.currentTransactions)
			{
				this.currentTransactions[TransactionId] = Result;
			}

			return Result;
		}

		private async Task NeuroWallet_BuyEDalerOptionsClientUrlReceived(object? Sender, BuyEDalerClientUrlEventArgs e)
		{
			if (!this.TryOpenOptionsPage(e.TransactionId))
			{
				ServiceRef.LogService.LogWarning("Client URL message for getting options for buying eDaler ignored. Transaction ID not recognized, or no longer waited for.",
					new KeyValuePair<string, object?>("TransactionId", e.TransactionId),
					new KeyValuePair<string, object?>("ClientUrl", e.ClientUrl));
				return;
			}

			await Wallet.Transaction.OpenUrl(e.ClientUrl);
		}

		/// <summary>
		/// Checks that the app still waits for the payment options a page from the service is for, and notes that the page
		/// opens, so the wait isn't given up while the user is on it.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <returns>If the page may open.</returns>
		private bool TryOpenOptionsPage(string TransactionId)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return false;
			}

			// A transaction the app has stopped waiting for is forgotten as it stops, see ForgetTransaction.
			return Transaction is not OptionsTransaction Options || Options.TryOpenPage();
		}

		/// <summary>
		/// Forgets a transaction the app no longer waits for, so a later message for it is ignored.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		private void ForgetTransaction(string TransactionId)
		{
			lock (this.currentTransactions)
			{
				this.currentTransactions.Remove(TransactionId);
			}
		}

		private Task NeuroWallet_BuyEDalerOptionsCompleted(object? _, PaymentOptionsEventArgs e)
		{
			this.BuyEDalerGetOptionsCompleted(e.TransactionId, e.Options);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Registers an initiated getting of payment options for buying eDaler as completed.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <param name="Options">Available options.</param>
		public void BuyEDalerGetOptionsCompleted(string TransactionId, IDictionary<CaseInsensitiveString, object>[] Options)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return;

				this.currentTransactions.Remove(TransactionId);
			}

			if (Transaction is OptionsTransaction OptionsTransaction)
				OptionsTransaction.Completed(Options);
		}

		private Task NeuroWallet_BuyEDalerOptionsError(object? _, PaymentErrorEventArgs e)
		{
			this.BuyEDalerGetOptionsFailed(e.TransactionId, e.Message);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Registers an initiated getting of payment options for buying eDaler as failed.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <param name="Message">Error message.</param>
		public void BuyEDalerGetOptionsFailed(string TransactionId, string Message)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return;

				this.currentTransactions.Remove(TransactionId);
			}

			Transaction.ErrorReported(Message);
		}

		/// <summary>
		/// Initiates the buying of eDaler using a service provider that does not use a smart contract.
		/// </summary>
		/// <param name="ServiceId">Service ID</param>
		/// <param name="ServiceProvider">Service Provider</param>
		/// <param name="Amount">Amount</param>
		/// <param name="Currency">Currency</param>
		/// <returns>Transaction ID</returns>
		public async Task<PaymentTransaction> InitiateBuyEDaler(string ServiceId, string ServiceProvider, decimal Amount, string Currency)
		{
			string TransactionId = Guid.NewGuid().ToString();
			string SuccessUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "bes"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>("amt", Amount),
				new KeyValuePair<string, object?>("cur", Currency),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));
			string FailureUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "bef"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));
			string CancelUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "bec"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));

			TransactionId = await this.EDalerClient.InitiateBuyEDalerAsync(ServiceId, ServiceProvider, Amount, Currency, TransactionId, SuccessUrl, FailureUrl, CancelUrl);
			PaymentTransaction Result = new(TransactionId, Currency);

			lock (this.currentTransactions)
			{
				this.currentTransactions[TransactionId] = Result;
			}

			return Result;
		}

		private static async Task<string> GenerateNeuroAccessUrl(params KeyValuePair<string, object?>[] Claims)
		{
			string Token = await ServiceRef.CryptoService.GenerateJwtToken(Claims);
			return Constants.UriSchemes.NeuroAccess + ":" + Token;
		}

		private async Task NeuroWallet_BuyEDalerClientUrlReceived(object? Sender, BuyEDalerClientUrlEventArgs e)
		{
			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.ContainsKey(e.TransactionId))
				{
					ServiceRef.LogService.LogWarning("Client URL message for buying eDaler ignored. Transaction ID not recognized.",
						new KeyValuePair<string, object?>("TransactionId", e.TransactionId),
						new KeyValuePair<string, object?>("ClientUrl", e.ClientUrl));
					return;
				}
			}

			await Wallet.Transaction.OpenUrl(e.ClientUrl);
		}

		private Task NeuroWallet_BuyEDalerCompleted(object? _, PaymentCompletedEventArgs e)
		{
			this.BuyEDalerCompleted(e.TransactionId, e.Amount, e.Currency);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Registers an initiated payment as completed.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <param name="Amount">Amount</param>
		/// <param name="Currency">Currency</param>
		public void BuyEDalerCompleted(string TransactionId, decimal Amount, string Currency)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return;

				this.currentTransactions.Remove(TransactionId);
			}

			if (Transaction is PaymentTransaction PaymentTransaction)
				PaymentTransaction.Completed(Amount, Currency);
		}

		private Task NeuroWallet_BuyEDalerError(object? _, PaymentErrorEventArgs e)
		{
			this.BuyEDalerFailed(e.TransactionId, e.Message);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Registers an initiated payment as failed.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <param name="Message">Error message.</param>
		public void BuyEDalerFailed(string TransactionId, string Message)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return;

				this.currentTransactions.Remove(TransactionId);
			}

			Transaction.ErrorReported(Message);
		}

		/// <summary>
		/// Gets available service providers for selling eDaler.
		/// </summary>
		/// <returns>Available service providers.</returns>
		public async Task<ISellEDalerServiceProvider[]> GetServiceProvidersForSellingEDalerAsync()
		{
			return await this.EDalerClient.GetServiceProvidersForSellingEDalerAsync();
		}

		/// <summary>
		/// Initiates the process of getting available options for selling of eDaler using a service provider that
		/// uses a smart contract.
		/// </summary>
		/// <param name="ServiceId">Service ID</param>
		/// <param name="ServiceProvider">Service Provider</param>
		/// <returns>Transaction ID</returns>
		public async Task<OptionsTransaction> InitiateSellEDalerGetOptions(string ServiceId, string ServiceProvider)
		{
			string TransactionId = Guid.NewGuid().ToString();
			string SuccessUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "seos"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));
			string FailureUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "seof"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));
			string CancelUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "seoc"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));

			TransactionId = await this.EDalerClient.InitiateGetOptionsSellEDalerAsync(ServiceId, ServiceProvider, TransactionId, SuccessUrl, FailureUrl, CancelUrl);
			OptionsTransaction Result = new(TransactionId, this.ForgetTransaction);

			lock (this.currentTransactions)
			{
				this.currentTransactions[TransactionId] = Result;
			}

			return Result;
		}

		private async Task NeuroWallet_SellEDalerOptionsClientUrlReceived(object? Sender, SellEDalerClientUrlEventArgs e)
		{
			if (!this.TryOpenOptionsPage(e.TransactionId))
			{
				ServiceRef.LogService.LogWarning("Client URL message for getting options for selling eDaler ignored. Transaction ID not recognized, or no longer waited for.",
					new KeyValuePair<string, object?>("TransactionId", e.TransactionId),
					new KeyValuePair<string, object?>("ClientUrl", e.ClientUrl));
				return;
			}

			await Wallet.Transaction.OpenUrl(e.ClientUrl);
		}

		private Task NeuroWallet_SellEDalerOptionsCompleted(object? _, PaymentOptionsEventArgs e)
		{
			this.SellEDalerGetOptionsCompleted(e.TransactionId, e.Options);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Registers an initiated getting of payment options for selling eDaler as completed.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <param name="Options">Available options.</param>
		public void SellEDalerGetOptionsCompleted(string TransactionId, IDictionary<CaseInsensitiveString, object>[] Options)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return;

				this.currentTransactions.Remove(TransactionId);
			}

			if (Transaction is OptionsTransaction OptionsTransaction)
				OptionsTransaction.Completed(Options);
		}

		private Task NeuroWallet_SellEDalerOptionsError(object? _, PaymentErrorEventArgs e)
		{
			this.SellEDalerGetOptionsFailed(e.TransactionId, e.Message);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Registers an initiated getting of payment options for selling eDaler as failed.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <param name="Message">Error message.</param>
		public void SellEDalerGetOptionsFailed(string TransactionId, string Message)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return;

				this.currentTransactions.Remove(TransactionId);
			}

			Transaction.ErrorReported(Message);
		}

		/// <summary>
		/// Initiates the selling of eDaler using a service provider that does not use a smart contract.
		/// </summary>
		/// <param name="ServiceId">Service ID</param>
		/// <param name="ServiceProvider">Service Provider</param>
		/// <param name="Amount">Amount</param>
		/// <param name="Currency">Currency</param>
		/// <returns>Transaction ID</returns>
		public async Task<PaymentTransaction> InitiateSellEDaler(string ServiceId, string ServiceProvider, decimal Amount, string Currency)
		{
			string TransactionId = Guid.NewGuid().ToString();
			string SuccessUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "ses"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>("amt", Amount),
				new KeyValuePair<string, object?>("cur", Currency),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));
			string FailureUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "sef"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));
			string CancelUrl = await GenerateNeuroAccessUrl(
				new KeyValuePair<string, object?>("cmd", "sec"),
				new KeyValuePair<string, object?>("tid", TransactionId),
				new KeyValuePair<string, object?>(JwtClaims.ClientId, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Issuer, ServiceRef.CryptoService.DeviceID),
				new KeyValuePair<string, object?>(JwtClaims.Subject, ServiceRef.XmppService.BareJid),
				new KeyValuePair<string, object?>(JwtClaims.ExpirationTime, (int)DateTime.UtcNow.AddHours(1).Subtract(JSON.UnixEpoch).TotalSeconds));

			TransactionId = await this.EDalerClient.InitiateSellEDalerAsync(ServiceId, ServiceProvider, Amount, Currency, TransactionId, SuccessUrl, FailureUrl, CancelUrl);
			PaymentTransaction Result = new(TransactionId, Currency);

			lock (this.currentTransactions)
			{
				this.currentTransactions[TransactionId] = Result;
			}

			return Result;
		}

		private async Task NeuroWallet_SellEDalerClientUrlReceived(object? Sender, SellEDalerClientUrlEventArgs e)
		{
			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.ContainsKey(e.TransactionId))
				{
					ServiceRef.LogService.LogWarning("Client URL message ignored. Transaction ID not recognized.",
						new KeyValuePair<string, object?>("TransactionId", e.TransactionId),
						new KeyValuePair<string, object?>("ClientUrl", e.ClientUrl));
					return;
				}
			}

			await Wallet.Transaction.OpenUrl(e.ClientUrl);
		}

		private Task NeuroWallet_SellEDalerError(object? _, PaymentErrorEventArgs e)
		{
			this.SellEDalerFailed(e.TransactionId, e.Message);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Registers an initiated payment as failed.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <param name="Message">Error message.</param>
		public void SellEDalerFailed(string TransactionId, string Message)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return;

				this.currentTransactions.Remove(TransactionId);
			}

			Transaction.ErrorReported(Message);
		}

		private Task NeuroWallet_SellEDalerCompleted(object? _, PaymentCompletedEventArgs e)
		{
			this.SellEDalerCompleted(e.TransactionId, e.Amount, e.Currency);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Registers an initiated payment as completed.
		/// </summary>
		/// <param name="TransactionId">Transaction ID</param>
		/// <param name="Amount">Amount</param>
		/// <param name="Currency">Currency</param>
		public void SellEDalerCompleted(string TransactionId, decimal Amount, string Currency)
		{
			Wallet.Transaction? Transaction;

			lock (this.currentTransactions)
			{
				if (!this.currentTransactions.TryGetValue(TransactionId, out Transaction))
					return;

				this.currentTransactions.Remove(TransactionId);
			}

			if (Transaction is PaymentTransaction PaymentTransaction)
				PaymentTransaction.Completed(Amount, Currency);
		}

		#endregion

		#region Neuro-Features

		private DateTime lastTokenEvent = DateTime.MinValue;

		/// <summary>
		/// Reference to the Neuro-Features client implementing the Neuro-Features XMPP extension
		/// </summary>
		private NeuroFeaturesClient NeuroFeaturesClient
		{
			get
			{
				if (this.neuroFeaturesClient is null)
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.NeuroFeaturesServiceNotFound)]);

				return this.neuroFeaturesClient;
			}
		}

		private void RegisterNeuroFeatureEventHandlers(NeuroFeaturesClient Client)
		{
			Client.TokenAdded += this.NeuroFeaturesClient_TokenAdded;
			Client.TokenRemoved += this.NeuroFeaturesClient_TokenRemoved;

			Client.StateUpdated += this.NeuroFeaturesClient_StateUpdated;
			Client.VariablesUpdated += this.NeuroFeaturesClient_VariablesUpdated;
		}

		/// <summary>
		/// Timepoint of last event.
		/// </summary>
		public DateTime LastNeuroFeatureEvent => this.lastTokenEvent;

		private async Task NeuroFeaturesClient_TokenRemoved(object _, NeuroFeatures.EventArguments.TokenEventArgs e)
		{
			this.lastTokenEvent = DateTime.Now;

			string Title = ServiceRef.Localizer[nameof(AppResources.NotificationTokenRemovedTitle)];
			string? Name = e.Token?.FriendlyName;
			string Body = string.IsNullOrWhiteSpace(Name) ? ServiceRef.Localizer[nameof(AppResources.NotificationTokenRemovedBody)] : Name;

			ServiceRef.TokenNameCache.Remember(e.Token);

			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Tokens,
				Title = Title,
				Body = Body,
				Action = NotificationAction.OpenToken,
				EntityId = e.Token?.TokenId,
				CorrelationId = e.Token?.TokenId,
				Presentation = NotificationPresentation.StoreOnly
			};

			await AddNotificationAsync(Intent, NotificationSource.Xmpp, null);
			await this.NeuroFeatureRemoved.Raise(this, e);
		}

		/// <summary>
		/// Event raised when a token has been removed from the wallet.
		/// </summary>
		public event EventHandlerAsync<NeuroFeatures.EventArguments.TokenEventArgs>? NeuroFeatureRemoved;

		private async Task NeuroFeaturesClient_TokenAdded(object _, NeuroFeatures.EventArguments.TokenEventArgs e)
		{
			this.lastTokenEvent = DateTime.Now;

			string Title = ServiceRef.Localizer[nameof(AppResources.NotificationTokenAddedTitle)];
			string? Name = e.Token?.FriendlyName;
			string Body = string.IsNullOrWhiteSpace(Name) ? ServiceRef.Localizer[nameof(AppResources.NotificationTokenAddedBody)] : Name;

			ServiceRef.TokenNameCache.Remember(e.Token);

			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Tokens,
				Title = Title,
				Body = Body,
				Action = NotificationAction.OpenToken,
				EntityId = e.Token?.TokenId,
				CorrelationId = e.Token?.TokenId,
				Presentation = NotificationPresentation.StoreOnly
			};

			await AddNotificationAsync(Intent, NotificationSource.Xmpp, null);
			await this.NeuroFeatureAdded.Raise(this, e);
		}

		/// <summary>
		/// Event raised when a token has been added to the wallet.
		/// </summary>
		public event EventHandlerAsync<NeuroFeatures.EventArguments.TokenEventArgs>? NeuroFeatureAdded;

		private async Task NeuroFeaturesClient_VariablesUpdated(object? _, VariablesUpdatedEventArgs e)
		{
			await this.NeuroFeatureVariablesUpdated.Raise(this, e);
		}

		/// <summary>
		/// Event raised when variables have been updated in a state-machine.
		/// </summary>
		public event EventHandlerAsync<VariablesUpdatedEventArgs>? NeuroFeatureVariablesUpdated;

		private async Task NeuroFeaturesClient_StateUpdated(object? _, NewStateEventArgs e)
		{
			await this.NeuroFeatureStateUpdated.Raise(this, e);

			// One record per token, so repeated state changes update the same notification.
			try
			{
				string Title = await ServiceRef.TokenNameCache.GetNameAsync(e.TokenId) ?? ServiceRef.Localizer[nameof(AppResources.State)];
				string Body = string.IsNullOrEmpty(e.NewState)
					? ServiceRef.Localizer[nameof(AppResources.TokenStateEnded)]
					: ServiceRef.Localizer[nameof(AppResources.TokenStateBody), e.NewState];

				NotificationIntent Intent = new()
				{
					Channel = Constants.PushChannels.Tokens,
					Title = Title,
					Body = Body,
					Action = NotificationAction.OpenToken,
					EntityId = e.TokenId,
					CorrelationId = e.TokenId + "/state",
					Presentation = NotificationPresentation.StoreOnly
				};

				await AddNotificationAsync(Intent, NotificationSource.Xmpp, null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Event raised when a state-machine has received a new state.
		/// </summary>
		public event EventHandlerAsync<NewStateEventArgs>? NeuroFeatureStateUpdated;

		/// <summary>
		/// Gets available tokens
		/// </summary>
		/// <returns>Response with tokens.</returns>
		public Task<TokensEventArgs> GetNeuroFeatures()
		{
			return this.GetNeuroFeatures(0, int.MaxValue);
		}

		/// <summary>
		/// Gets a section of available tokens
		/// </summary>
		/// <param name="Offset">Start offset of list</param>
		/// <param name="MaxCount">Maximum number of items in response.</param>
		/// <returns>Response with tokens.</returns>
		public Task<TokensEventArgs> GetNeuroFeatures(int Offset, int MaxCount)
		{
			return this.NeuroFeaturesClient.GetTokensAsync(Offset, MaxCount);
		}

		/// <summary>
		/// Gets references to available tokens
		/// </summary>
		/// <returns>Response with tokens.</returns>
		public Task<string[]> GetNeuroFeatureReferences()
		{
			return this.GetNeuroFeatureReferences(0, int.MaxValue);
		}

		/// <summary>
		/// Gets references to a section of available tokens
		/// </summary>
		/// <param name="Offset">Start offset of list</param>
		/// <param name="MaxCount">Maximum number of items in response.</param>
		/// <returns>Response with tokens.</returns>
		public Task<string[]> GetNeuroFeatureReferences(int Offset, int MaxCount)
		{
			return this.NeuroFeaturesClient.GetTokenReferencesAsync(Offset, MaxCount);
		}

		/// <summary>
		/// Gets the value totals of tokens available in the wallet, grouped and ordered by currency.
		/// </summary>
		/// <returns>Response with tokens.</returns>
		public Task<TokenTotalsEventArgs> GetNeuroFeatureTotals()
		{
			return this.NeuroFeaturesClient.GetTotalsAsync();
		}

		/// <summary>
		/// Gets tokens created by a smart contract
		/// </summary>
		/// <param name="ContractId">Contract ID</param>
		/// <returns>Response with tokens.</returns>
		public Task<TokensEventArgs> GetNeuroFeaturesForContract(string ContractId)
		{
			return this.NeuroFeaturesClient.GetContractTokensAsync(ContractId);
		}

		/// <summary>
		/// Gets tokens created by a smart contract
		/// </summary>
		/// <param name="ContractId">Contract ID</param>
		/// <param name="Offset">Start offset of list</param>
		/// <param name="MaxCount">Maximum number of items in response.</param>
		/// <returns>Response with tokens.</returns>
		public Task<TokensEventArgs> GetNeuroFeaturesForContract(string ContractId, int Offset, int MaxCount)
		{
			return this.NeuroFeaturesClient.GetContractTokensAsync(ContractId, Offset, MaxCount);
		}

		/// <summary>
		/// Gets token references created by a smart contract
		/// </summary>
		/// <param name="ContractId">Contract ID</param>
		/// <returns>Response with tokens.</returns>
		public Task<string[]> GetNeuroFeatureReferencesForContract(string ContractId)
		{
			return this.NeuroFeaturesClient.GetContractTokenReferencesAsync(ContractId);
		}

		/// <summary>
		/// Gets token references created by a smart contract
		/// </summary>
		/// <param name="ContractId">Contract ID</param>
		/// <param name="Offset">Start offset of list</param>
		/// <param name="MaxCount">Maximum number of items in response.</param>
		/// <returns>Response with tokens.</returns>
		public Task<string[]> GetNeuroFeatureReferencesForContract(string ContractId, int Offset, int MaxCount)
		{
			return this.NeuroFeaturesClient.GetContractTokenReferencesAsync(ContractId, Offset, MaxCount);
		}

		/// <summary>
		/// Gets a specific token.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <returns>Token</returns>
		public Task<Token> GetNeuroFeature(string TokenId)
		{
			return this.NeuroFeaturesClient.GetTokenAsync(TokenId);
		}

		/// <summary>
		/// Gets events relating to a specific token.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <returns>Token events.</returns>
		public Task<TokenEvent[]> GetNeuroFeatureEvents(string TokenId)
		{
			return this.GetNeuroFeatureEvents(TokenId, 0, int.MaxValue);
		}

		/// <summary>
		/// Gets events relating to a specific token.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <param name="Offset">Offset </param>
		/// <param name="MaxCount">Maximum number of events to return.</param>
		/// <returns>Token events.</returns>
		public Task<TokenEvent[]> GetNeuroFeatureEvents(string TokenId, int Offset, int MaxCount)
		{
			return this.NeuroFeaturesClient.GetEventsAsync(TokenId, Offset, MaxCount);
		}

		/// <summary>
		/// Adds a text note on a token.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <param name="TextNote">Text Note</param>
		public Task AddNeuroFeatureTextNote(string TokenId, string TextNote)
		{
			return this.AddNeuroFeatureTextNote(TokenId, TextNote, false);
		}

		/// <summary>
		/// Adds a text note on a token.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <param name="TextNote">Text Note</param>
		/// <param name="Personal">If the text note contains personal information. (default=false).
		///
		/// Note: Personal notes are deleted when ownership of token is transferred.</param>
		public Task AddNeuroFeatureTextNote(string TokenId, string TextNote, bool Personal)
		{
			this.lastTokenEvent = DateTime.Now;

			return this.NeuroFeaturesClient.AddTextNoteAsync(TokenId, TextNote, Personal);
		}

		/// <summary>
		/// Adds a xml note on a token.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <param name="XmlNote">Xml Note</param>
		public Task AddNeuroFeatureXmlNote(string TokenId, string XmlNote)
		{
			return this.AddNeuroFeatureXmlNote(TokenId, XmlNote, false);
		}

		/// <summary>
		/// Adds a xml note on a token.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <param name="XmlNote">Xml Note</param>
		/// <param name="Personal">If the xml note contains personal information. (default=false).
		///
		/// Note: Personal notes are deleted when ownership of token is transferred.</param>
		public Task AddNeuroFeatureXmlNote(string TokenId, string XmlNote, bool Personal)
		{
			this.lastTokenEvent = DateTime.Now;

			return this.NeuroFeaturesClient.AddXmlNoteAsync(TokenId, XmlNote, Personal);
		}

		/// <summary>
		/// Gets token creation attributes from the broker.
		/// </summary>
		/// <returns>Token creation attributes.</returns>
		/// <remarks>
		/// The Neuron reads the attributes from its own settings, so they are asked for once per token service while the app
		/// runs. A request that fails isn't kept, so it is made again the next time.
		/// </remarks>
		public Task<CreationAttributesEventArgs> GetNeuroFeatureCreationAttributes()
		{
			string? Source = ServiceRef.TagProfile.NeuroFeaturesJid;

			lock (this.creationAttributesLock)
			{
				if (this.creationAttributes is null ||
					!string.Equals(Source, this.creationAttributesSource, StringComparison.OrdinalIgnoreCase))
				{
					Task<CreationAttributesEventArgs> Request = this.NeuroFeaturesClient.GetCreationAttributesAsync();

					this.creationAttributes = Request;
					this.creationAttributesSource = Source;

					_ = this.ForgetFailedCreationAttributesAsync(Request);

					return Request;
				}

				return this.creationAttributes;
			}
		}

		/// <summary>
		/// Forgets a request for token creation attributes that failed, so the next caller asks again.
		/// </summary>
		/// <param name="Request">The request.</param>
		private async Task ForgetFailedCreationAttributesAsync(Task<CreationAttributesEventArgs> Request)
		{
			bool Ok;

			try
			{
				CreationAttributesEventArgs e = await Request;
				Ok = e.Ok;
			}
			catch (Exception)
			{
				// The caller that awaits the request handles the error.
				Ok = false;
			}

			if (Ok)
				return;

			lock (this.creationAttributesLock)
			{
				if (ReferenceEquals(this.creationAttributes, Request))
					this.creationAttributes = null;
			}
		}


		/// <summary>
		/// Generates a report with a state diagram of the token, as markdown.
		/// </summary>
		/// <returns>Markdown of the report.</returns>
		public async Task<string> GenerateNeuroFeatureStateDiagramReportMarkdown(string TokenId)
		{
			ReportEventArgs e = await this.NeuroFeaturesClient.GenerateStateDiagramAsync(TokenId, ReportFormat.Markdown);
			if (!e.Ok)
				throw e.StanzaError ?? new Exception(ServiceRef.Localizer[nameof(AppResources.UnableToGetStateDiagram)]);

			return e.ReportText ?? string.Empty;
		}


		/// <summary>
		/// Generates a report with a timing diagram of the token, as markdown.
		/// </summary>
		/// <returns>Markdown of the report.</returns>
		public async Task<string> GenerateNeuroFeatureProfilingReportMarkdown(string TokenId)
		{
			ReportEventArgs e = await this.NeuroFeaturesClient.GenerateProfilingReportAsync(TokenId, ReportFormat.Markdown);
			if (!e.Ok)
				throw e.StanzaError ?? new Exception(ServiceRef.Localizer[nameof(AppResources.UnableToGetProfiling)]);

			return e.ReportText ?? string.Empty;
		}


		/// <summary>
		/// Generates a report of the token's present state, as markdown.
		/// </summary>
		/// <returns>Markdown of the report.</returns>
		public async Task<string> GenerateNeuroFeaturePresentReportMarkdown(string TokenId)
		{
			ReportEventArgs e = await this.NeuroFeaturesClient.GeneratePresentReportAsync(TokenId, ReportFormat.Markdown);
			if (!e.Ok)
				throw e.StanzaError ?? new Exception(ServiceRef.Localizer[nameof(AppResources.UnableToGetPresent)]);

			return e.ReportText ?? string.Empty;
		}


		/// <summary>
		/// Generates a report of the token's history, as markdown.
		/// </summary>
		/// <returns>Markdown of the report.</returns>
		public async Task<string> GenerateNeuroFeatureHistoryReportMarkdown(string TokenId)
		{
			ReportEventArgs e = await this.NeuroFeaturesClient.GenerateHistoryReportAsync(TokenId, ReportFormat.Markdown);
			if (!e.Ok)
				throw e.StanzaError ?? new Exception(ServiceRef.Localizer[nameof(AppResources.UnableToGetHistory)]);

			return e.ReportText ?? string.Empty;
		}

		/// <summary>
		/// Gets the description of a token as its Neuron renders it, as markdown.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <returns>The rendered description.</returns>
		/// <remarks>
		/// The Neuron renders the description from the token's description and tags, which don't change, so the rendered
		/// text is kept for each token while the app runs.
		/// </remarks>
		public async Task<string> GenerateNeuroFeatureDescriptionMarkdown(string TokenId)
		{
			string? Markdown;

			lock (this.tokenDescriptionsLock)
			{
				this.tokenDescriptions.TryGetValue(TokenId, out Markdown);
			}

			if (Markdown is null)
			{
				ReportEventArgs e = await this.NeuroFeaturesClient.GenerateDescriptionAsync(TokenId, ReportFormat.Markdown);
				if (!e.Ok)
					throw e.StanzaError ?? new Exception(e.ErrorText);

				Markdown = e.ReportText ?? string.Empty;

				lock (this.tokenDescriptionsLock)
				{
					if (this.tokenDescriptions.Count >= maxCachedTokenDescriptions)
						this.tokenDescriptions.Clear();

					this.tokenDescriptions[TokenId] = Markdown;
				}
			}

			return Markdown;
		}


		/// <summary>
		/// Gets the current state of a Neuro-Feature token.
		/// </summary>
		/// <param name="TokenId">Token ID</param>
		/// <returns>Current state</returns>
		public Task<CurrentStateEventArgs> GetNeuroFeatureCurrentState(string TokenId)
		{
			return this.NeuroFeaturesClient.GetCurrentStateAsync(TokenId);
		}

		#endregion

		#region Private XML

		/// <summary>
		/// Saves Private XML to the server. Private XML are separated by
		/// Local Name and Namespace of the root element. Only one document
		/// per fully qualified name. When saving private XML, the XML overwrites
		/// any existing XML having the same local name and namespace.
		/// </summary>
		/// <param name="Xml">XML to save.</param>
		public Task SavePrivateXml(string Xml)
		{
			return this.xmppClient?.SetPrivateXmlElementAsync(Xml)
				?? throw new Exception("Not connected to XMPP network.");
		}

		/// <summary>
		/// Saves Private XML to the server. Private XML are separated by
		/// Local Name and Namespace of the root element. Only one document
		/// per fully qualified name. When saving private XML, the XML overwrites
		/// any existing XML having the same local name and namespace.
		/// </summary>
		/// <param name="Xml">XML to save.</param>
		public Task SavePrivateXml(XmlElement Xml)
		{
			return this.xmppClient?.SetPrivateXmlElementAsync(Xml)
				?? throw new Exception("Not connected to XMPP network.");
		}

		/// <summary>
		/// Loads private XML previously stored, given the local name and
		/// namespace of the XML.
		/// </summary>
		/// <param name="LocalName">Local Name</param>
		/// <param name="Namespace">Namespace</param>
		/// <returns>XML Element, if found.</returns>
		public async Task<XmlElement?> LoadPrivateXml(string LocalName, string Namespace)
		{
			return await this.XmppClient.GetPrivateXmlElementAsync(LocalName, Namespace);
		}

		/// <summary>
		/// Deletes private XML previously saved to the account.
		/// </summary>
		/// <param name="LocalName">Local Name</param>
		/// <param name="Namespace">Namespace</param>
		public Task DeletePrivateXml(string LocalName, string Namespace)
		{
			StringBuilder Xml = new();

			Xml.Append('<');
			Xml.Append(XML.Encode(LocalName));
			Xml.Append(" xmlns='");
			Xml.Append(XML.Encode(Namespace));
			Xml.Append("'/>");
			return this.SavePrivateXml(Xml.ToString());
		}

		#endregion

		#region PubSub

		/// <summary>
		/// Reference to the PubSub client implementing the PubSub XMPP extension
		/// </summary>
		private PubSubClient PubSubClient
		{
			get
			{
				if (this.pepClient is null)
				{
					throw new InvalidOperationException(ServiceRef.Localizer[nameof(AppResources.PubSubServiceNotFound)]);
				}

				return this.pepClient.PubSubClient;
			}
		}

		/// <inheritdoc />
		public async Task<Item[]?> GetAllNodeIdsAsync()
		{
			try
			{
				TaskCompletionSource<ServiceItemsDiscoveryEventArgs> Tcs = new();
				await this.XmppClient.SendServiceItemsDiscoveryRequest(
					this.PubSubClient.ComponentAddress,
					(s, e) => { Tcs.TrySetResult(e); return Task.CompletedTask; },
					null);
				ServiceItemsDiscoveryEventArgs Result = await Tcs.Task;
				return Result.Items;
			}
			catch
			{
				return null;
			}
		}

		/// <inheritdoc />
		public async Task<PubSubItem[]?> GetItemsAsync(string NodeId)
		{
			try
			{
				TaskCompletionSource<ItemsEventArgs> Tcs = new();
				await this.PubSubClient.GetItems(NodeId, (s, e) => HandleResult(e, Tcs), null);
				ItemsEventArgs Result = await Tcs.Task;
				return Result.Items;
			}
			catch
			{
				return null;
			}
		}

		/// <inheritdoc />
		public async Task<PubSubItem[]?> GetItemsAsync(string NodeId, string[] ItemIds)
		{
			try
			{
				TaskCompletionSource<ItemsEventArgs> Tcs = new();
				await this.PubSubClient.GetItems(NodeId, ItemIds, (s, e) => HandleResult(e, Tcs), null);
				ItemsEventArgs Result = await Tcs.Task;
				return Result.Items;
			}
			catch
			{
				return null;
			}
		}

		/// <inheritdoc />
		public async Task<PubSubItem?> GetItemAsync(string NodeId, string ItemId)
		{
			try
			{
				TaskCompletionSource<ItemsEventArgs> Tcs = new();
				await this.PubSubClient.GetItems(NodeId, [ItemId], (s, e) => HandleResult(e, Tcs), null);
				ItemsEventArgs Result = await Tcs.Task;
				return Result.Items.FirstOrDefault();
			}
			catch
			{
				return null;
			}
		}

		/// <inheritdoc />
		public async Task<PubSubItem[]?> GetLatestItemsAsync(string NodeId, int Count)
		{
			try
			{
				TaskCompletionSource<ItemsEventArgs> Tcs = new();
				await this.PubSubClient.GetLatestItems(NodeId, Count, (s, e) => HandleResult(e, Tcs), null);
				ItemsEventArgs Result = await Tcs.Task;
				return Result.Items;
			}
			catch
			{
				return null;
			}
		}

		/// <inheritdoc />
		public async Task<PubSubPageResult?> GetItemsPageAsync(string NodeId, string? ServiceAddress = null, string? After = null, string? Before = null, int? Index = null, int? Max = null)
		{
			try
			{
				RestrictedQuery? Query = null;
				bool HasCursor = !string.IsNullOrWhiteSpace(After) || !string.IsNullOrWhiteSpace(Before) || Index.HasValue || Max.HasValue;
				if (HasCursor)
				{
					Query = new RestrictedQuery(After, Before, Index, Max);
				}

				TaskCompletionSource<ItemsEventArgs> Tcs = new();
				string? EffectiveServiceAddress = ServiceAddress ?? this.PubSubClient.ComponentAddress;

				if (Query is null)
				{
					if (string.IsNullOrWhiteSpace(EffectiveServiceAddress))
					{
						await this.PubSubClient.GetItems(NodeId, (s, e) => HandleResult(e, Tcs), null);
					}
					else
					{
						await this.PubSubClient.GetItems(EffectiveServiceAddress, NodeId, (s, e) => HandleResult(e, Tcs), null);
					}
				}
				else
				{
					if (string.IsNullOrWhiteSpace(EffectiveServiceAddress))
					{
						await this.PubSubClient.GetItems(NodeId, Query, (s, e) => HandleResult(e, Tcs), null);
					}
					else
					{
						await this.PubSubClient.GetItems(EffectiveServiceAddress, NodeId, Query, (s, e) => HandleResult(e, Tcs), null);
					}
				}

				ItemsEventArgs Result = await Tcs.Task;
				PubSubItem[] Items = Result.Items ?? [];
				ResultPage? Page = Result.Page;
				return new PubSubPageResult(NodeId, Items, Page);
			}
			catch
			{
				return null;
			}
		}

		/// <inheritdoc />
		public async Task<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs?> CreateNodeAsync(string NodeId, NodeConfiguration? Config = null)
		{
			TaskCompletionSource<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs> Tcs = new();
			if (Config is null)
				await this.PubSubClient.CreateNode(NodeId, (s, e) => HandleResult(e, Tcs), null);
			else
				await this.PubSubClient.CreateNode(NodeId, Config, (s, e) => HandleResult(e, Tcs), null);
			return await Tcs.Task;
		}

		/// <inheritdoc />
		public async Task<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs?> TryCreateNodeAsync(string NodeId, NodeConfiguration? Config = null)
		{
			try { return await this.CreateNodeAsync(NodeId, Config); }
			catch { return null; }
		}

		/// <inheritdoc />
		public async Task<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs?> DeleteNodeAsync(string NodeId, string? RedirectUri = null)
		{
			TaskCompletionSource<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs> Tcs = new();
			await this.PubSubClient.DeleteNode(NodeId, RedirectUri, (s, e) => HandleResult(e, Tcs), null);
			return await Tcs.Task;
		}

		/// <inheritdoc />
		public async Task<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs?> TryDeleteNodeAsync(string NodeId, string? RedirectUri = null)
		{
			try { return await this.DeleteNodeAsync(NodeId, RedirectUri); }
			catch { return null; }
		}

		/// <inheritdoc />
		public async Task<SubscriptionEventArgs> SubscribeAsync(string NodeId, string? Jid = null, SubscriptionOptions? Options = null)
		{
			TaskCompletionSource<SubscriptionEventArgs> Tcs = new();
			if (Options is null)
				await this.PubSubClient.Subscribe(NodeId, Jid, (s, e) => HandleResult(e, Tcs), null);
			else
				await this.PubSubClient.Subscribe(NodeId, Jid, Options, (s, e) => HandleResult(e, Tcs), null);
			return await Tcs.Task;
		}

		/// <inheritdoc />
		public async Task<SubscriptionEventArgs?> TrySubscribeAsync(string NodeId, string? Jid = null, SubscriptionOptions? Options = null)
		{
			try { return await this.SubscribeAsync(NodeId, Jid, Options); }
			catch { return null; }
		}

		/// <inheritdoc />
		public async Task<SubscriptionEventArgs> UnsubscribeAsync(string NodeId, string? Jid = null, string? SubscriptionId = null)
		{
			TaskCompletionSource<SubscriptionEventArgs> Tcs = new();
			await this.PubSubClient.Unsubscribe(NodeId, Jid, SubscriptionId, (s, e) => HandleResult(e, Tcs), null);
			return await Tcs.Task;
		}

		/// <inheritdoc />
		public async Task<SubscriptionEventArgs?> TryUnsubscribeAsync(string NodeId, string? Jid = null, string? SubscriptionId = null)
		{
			try { return await this.UnsubscribeAsync(NodeId, Jid, SubscriptionId); }
			catch { return null; }
		}

		/// <inheritdoc />
		public async Task<ItemResultEventArgs> PublishAsync(string NodeId, string? ItemId = null, string PayloadXml = "")
		{
			TaskCompletionSource<ItemResultEventArgs> Tcs = new();
			await this.PubSubClient.Publish(NodeId, ItemId ?? string.Empty, PayloadXml, (s, e) => HandleResult(e, Tcs), null);
			return await Tcs.Task;
		}

		/// <inheritdoc />
		public async Task<ItemResultEventArgs?> TryPublishAsync(string NodeId, string? ItemId = null, string PayloadXml = "")
		{
			try { return await this.PublishAsync(NodeId, ItemId, PayloadXml); }
			catch { return null; }
		}

		/// <inheritdoc />
		public async Task<IqResultEventArgs> RetractAsync(string NodeId, string ItemId)
		{
			TaskCompletionSource<IqResultEventArgs> Tcs = new();
			await this.PubSubClient.Retract(NodeId, ItemId, (s, e) => HandleResult(e, Tcs), null);
			return await Tcs.Task;
		}

		/// <inheritdoc />
		public async Task<IqResultEventArgs?> TryRetractAsync(string NodeId, string ItemId)
		{
			try { return await this.RetractAsync(NodeId, ItemId); }
			catch { return null; }
		}

		/// <inheritdoc />
		public async Task<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs> PurgeNodeAsync(string NodeId)
		{
			TaskCompletionSource<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs> Tcs = new();
			await this.PubSubClient.PurgeNode(NodeId, (s, e) => HandleResult(e, Tcs), null);
			return await Tcs.Task;
		}

		/// <inheritdoc />
		public async Task<Waher.Networking.XMPP.PubSub.Events.NodeEventArgs?> TryPurgeNodeAsync(string NodeId)
		{
			try { return await this.PurgeNodeAsync(NodeId); }
			catch { return null; }
		}

		private static Task HandleResult<T>(T e, TaskCompletionSource<T> Tcs) where T : IqResultEventArgs
		{
			if (e.Ok)
				Tcs.TrySetResult(e);
			else
				Tcs.TrySetException(e.StanzaError ?? new Exception());
			return Task.CompletedTask;
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Serializes a legal identity, so a notification can keep it as its raw payload.
		/// </summary>
		/// <param name="Identity">The identity, if any.</param>
		/// <returns>The identity's XML, or null.</returns>
		internal static string? SerializeIdentity(LegalIdentity? Identity)
		{
			if (Identity is null)
				return null;

			try
			{
				StringBuilder Xml = new();
				Identity.Serialize(Xml, true, true, true, true, true, true, true);
				return Xml.ToString();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		private static async Task AddNotificationAsync(NotificationIntent Intent, NotificationSource Source, string? RawPayload)
		{
			try
			{
				INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				await NotificationService.AddAsync(Intent, Source, RawPayload, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private static string ToBareJid(string Jid)
		{
			if (string.IsNullOrWhiteSpace(Jid))
				return Jid;

			int SlashIndex = Jid.IndexOf('/');
			return SlashIndex > -1 ? Jid.Substring(0, SlashIndex) : Jid;
		}
		#endregion
	}
}
