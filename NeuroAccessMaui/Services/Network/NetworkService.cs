using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using NeuroAccessMaui.Exceptions;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.Xmpp;
using Waher.Content.Getters;
using Waher.Events;
using Waher.Networking;
using Waher.Networking.DNS;
using Waher.Networking.DNS.ResourceRecords;
using Waher.Networking.XMPP;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Network
{
	[Singleton]
	internal class NetworkService : LoadableService, INetworkService
	{
		private const int defaultXmppPortNumber = 5222;

		public event EventHandler<ConnectivityChangedEventArgs>? ConnectivityChanged;

		public NetworkService()
		{
		}

		/// <inheritdoc/>
		public override Task Load(bool IsResuming, CancellationToken CancellationToken)
		{
			if (this.BeginLoad(IsResuming, CancellationToken))
			{
				if (DeviceInfo.Platform != DevicePlatform.Unknown && !DesignMode.IsDesignModeEnabled) // Need to check this, as Xamarin.Essentials doesn't work in unit tests. It has no effect when running on a real phone.
					Connectivity.ConnectivityChanged += this.Connectivity_ConnectivityChanged;

				this.EndLoad(true);
			}

			return Task.CompletedTask;
		}

		/// <inheritdoc/>
		public override Task Unload()
		{
			if (this.IsLoading || this.BeginUnload())
			{
				if (DeviceInfo.Platform != DevicePlatform.Unknown && !DesignMode.IsDesignModeEnabled)
					Connectivity.ConnectivityChanged -= this.Connectivity_ConnectivityChanged;

				this.IsLoading = false;
				this.EndUnload();
			}

			return Task.CompletedTask;
		}

		private void Connectivity_ConnectivityChanged(object? Sender, ConnectivityChangedEventArgs e)
		{
			this.ConnectivityChanged.Raise(this, e);
		}

		public virtual bool IsOnline =>
			Connectivity.NetworkAccess == NetworkAccess.Internet ||
			Connectivity.NetworkAccess == NetworkAccess.ConstrainedInternet;

		public async Task<(string HostName, int Port, bool IsIpAddress)> LookupXmppHostnameAndPort(string DomainName)
		{
			if (IPAddress.TryParse(DomainName, out IPAddress? _))
				return (DomainName, defaultXmppPortNumber, true);

			try
			{
				// .NET 11 has a DnsResolver of its own, so the name is qualified.
				SRV endpoint = await Waher.Networking.DNS.DnsResolver.LookupServiceEndpoint(DomainName, "xmpp-client", "tcp");

				if (endpoint is not null && !string.IsNullOrWhiteSpace(endpoint.TargetHost) && endpoint.Port > 0)
					return (endpoint.TargetHost, endpoint.Port, false);
			}
			catch (Exception)
			{
				// No service endpoint registered
			}

			return (DomainName, defaultXmppPortNumber, false);
		}

		/// <inheritdoc/>
		public async Task<IDisposable> EnableNeuronHttpProxyAsync(int TokenSeconds, ICommunicationLayer? CommunicationLayer, CancellationToken CancellationToken)
		{
			CancellationToken.ThrowIfCancellationRequested();

			string? Domain = null;
			string? Token = null;

			try
			{
				Domain = ServiceRef.TagProfile.Domain?.Trim();
				if (string.IsNullOrWhiteSpace(Domain))
				{
					ServiceRef.LogService.LogWarning("Neuron HTTP proxy error. Missing broker domain.");
					CommunicationLayer?.Warning("Neuron HTTP proxy error. Missing broker domain.");
				}
				else
				{
					Token = await ServiceRef.XmppService.GetApiToken(TokenSeconds);
					CancellationToken.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(Token))
					{
						ServiceRef.LogService.LogWarning("Neuron HTTP proxy error. Unable to get API token.");
						CommunicationLayer?.Warning("Neuron HTTP proxy error. Unable to get API token.");
					}
				}
			}
			catch (Exception Ex) when (Ex is not OperationCanceledException)
			{
				ServiceRef.LogService.LogException(Ex);
				CommunicationLayer?.Warning("Neuron HTTP proxy error. " + Ex.Message);
				Domain = null;
				Token = null;
			}

			return new NeuronHttpProxyScope(Domain, Token);
		}

		public async Task<bool> TryRequest(Func<Task> func, bool rethrowException = false, bool displayAlert = true,
			[CallerMemberName] string memberName = "")
		{
			(bool succeeded, bool _) = await this.PerformRequestInner(async () =>
			{
				await func();
				return true;
			}, memberName, rethrowException, displayAlert);

			return succeeded;
		}

		public Task<(bool Succeeded, TReturn? ReturnValue)> TryRequest<TReturn>(Func<Task<TReturn>> func, bool rethrowException = false, bool displayAlert = true, [CallerMemberName] string memberName = "")
		{
			return this.PerformRequestInner(async () => await func(), memberName, rethrowException, displayAlert);
		}

		private async Task<(bool Succeeded, TReturn? ReturnValue)> PerformRequestInner<TReturn>(Func<Task<TReturn>> func, string memberName, bool rethrowException = false, bool displayAlert = true)
		{
			Exception ThrownException;
			try
			{
				if (!this.IsOnline)
				{
					ThrownException = new MissingNetworkException(ServiceRef.Localizer[nameof(AppResources.ThereIsNoNetwork)]);
					ServiceRef.LogService.LogException(ThrownException, GetParameter(memberName));

					if (displayAlert)
					{
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertNoConnectionTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertNetworkOfflineBody)]);
					}
				}
				else
				{
					TReturn t = await func().TimeoutAfter(Constants.Timeouts.GenericRequest);
					return (true, t);
				}
			}
			catch (AggregateException ae)
			{
				ThrownException = ae;

				if (ae.InnerException is TimeoutException te)
				{
					ServiceRef.LogService.LogException(te, GetParameter(memberName));

					if (displayAlert)
					{
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertNetworkTimedOutTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertNetworkMayHaveGoneThroughBody)]);
					}
				}
				else if (ae.InnerException is TaskCanceledException tce)
				{
					ServiceRef.LogService.LogException(tce, GetParameter(memberName));

					if (displayAlert)
					{
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertNetworkStoppedTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertNetworkMayHaveGoneThroughBody)]);
					}
				}
				else if (ae.InnerException is not null)
				{
					ServiceRef.LogService.LogException(ae.InnerException, GetParameter(memberName));

					if (displayAlert)
					{
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertNetworkRequestFailedTitle)],
							MessageFor(ae.InnerException, ae.InnerException.Message),
							SupportDetails: AlertRules.SupportText(ae.InnerException));
					}
				}
				else
				{
					ServiceRef.LogService.LogException(ae, GetParameter(memberName));

					if (displayAlert)
					{
						await ServiceRef.AlertService.ShowExceptionAsync(ae,
							ServiceRef.Localizer[nameof(AppResources.AlertNetworkRequestFailedTitle)]);
					}
				}
			}
			catch (TimeoutException te)
			{
				ThrownException = te;
				ServiceRef.LogService.LogException(te, GetParameter(memberName));

				if (displayAlert)
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertNetworkTimedOutTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertNetworkMayHaveGoneThroughBody)]);
				}
			}
			catch (TaskCanceledException tce)
			{
				ThrownException = tce;
				ServiceRef.LogService.LogException(tce, GetParameter(memberName));

				if (displayAlert)
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertNetworkStoppedTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertNetworkMayHaveGoneThroughBody)]);
				}
			}
			catch (Exception ex)
			{
				string message;

				ThrownException = ex;

				if (ex is XmppException xe && xe.Stanza is not null)
					message = xe.Stanza.InnerText;
				else
					message = ex.Message;

				message = MessageFor(ex, message);

				ServiceRef.LogService.LogException(ex, GetParameter(memberName));

				if (displayAlert)
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertNetworkRequestFailedTitle)],
						message,
						SupportDetails: AlertRules.SupportText(ex));
				}
			}

			if (rethrowException)
				ExceptionDispatchInfo.Capture(ThrownException).Throw();

			return (false, default);
		}

		/// <summary>
		/// Gets what the user is told about a failed request. When the server turned the account off while the session
		/// stayed open, the app says so in its own words, and shows the account as turned off everywhere.
		/// </summary>
		/// <param name="Error">The failure.</param>
		/// <param name="Message">The message the failure carries.</param>
		/// <returns>The message to show.</returns>
		private static string MessageFor(Exception Error, string Message)
		{
			if (!ServerRefusalText.IsAccountDisabled(Message) && !ServerRefusalText.IsAccountDisabled(Error.Message))
				return Message;

			_ = ServiceRef.XmppService.NoteAccountTurnedOffAsync(Error.Message);
			return ServiceRef.Localizer[nameof(AppResources.ServerTurnedOffBar)];
		}

		private static KeyValuePair<string, object?>[] GetParameter(string MemberName)
		{
			if (!string.IsNullOrWhiteSpace(MemberName))
			{
				return
				[
					new KeyValuePair<string, object?>("Caller", MemberName)
				];
			}

			return [];
		}

		private sealed class NeuronHttpProxyScope : IDisposable
		{
			private readonly bool previousEnforceHttps;
			private readonly string? proxyUriPrefix;
			private readonly string? token;
			private bool isDisposed;
			private bool isRegistered;

			public NeuronHttpProxyScope(string? Domain, string? Token)
			{
				this.previousEnforceHttps = WebGetter.EnforceHttps;
				WebGetter.EnforceHttps = true;

				if (string.IsNullOrWhiteSpace(Domain) || string.IsNullOrWhiteSpace(Token))
					return;

				this.proxyUriPrefix = "https://" + Domain.Trim().TrimEnd('/') + "/HttpProxy/";
				this.token = Token;
				WebGetter.HttpUriEventHandler += this.ViaProxy;
				this.isRegistered = true;
			}

			public void Dispose()
			{
				if (this.isDisposed)
					return;

				if (this.isRegistered)
				{
					WebGetter.HttpUriEventHandler -= this.ViaProxy;
					this.isRegistered = false;
				}

				WebGetter.EnforceHttps = this.previousEnforceHttps;
				this.isDisposed = true;
			}

			private void ViaProxy(object? Sender, HttpUriEventArgs e)
			{
				ArgumentNullException.ThrowIfNull(e);

				if (this.proxyUriPrefix is null || string.IsNullOrEmpty(this.token))
					return;

				if (!string.Equals(e.Uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
					return;

				e.Uri = new Uri(this.proxyUriPrefix + WebUtility.UrlEncode(e.Uri.ToString()));

				if (e.Request.Headers.Contains("Authorization"))
					e.Request.Headers.Remove("Authorization");

				e.Request.Headers.Add("Authorization", "Bearer " + this.token);
			}
		}
	}
}
