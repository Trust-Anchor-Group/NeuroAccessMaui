using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Network;
using Waher.Networking;

namespace DevTestPlatform.Fakes
{
	/// <summary>Keeps production view models offline for the entire lifetime of a preview.</summary>
	public sealed class PreviewNetworkService : LoadableService, INetworkService
	{
		/// <inheritdoc/>
		public bool IsOnline => false;

		/// <inheritdoc/>
		public event EventHandler<ConnectivityChangedEventArgs>? ConnectivityChanged
		{
			add { }
			remove { }
		}

		/// <inheritdoc/>
		public Task<(string HostName, int Port, bool IsIpAddress)> LookupXmppHostnameAndPort(string DomainName)
			=> throw new NotSupportedException();

		/// <inheritdoc/>
		public Task<IDisposable> EnableNeuronHttpProxyAsync(int TokenSeconds, ICommunicationLayer? CommunicationLayer, CancellationToken CancellationToken)
			=> throw new NotSupportedException();

		/// <inheritdoc/>
		public Task<bool> TryRequest(Func<Task> Request, bool RethrowException = false, bool DisplayAlert = true, string MemberName = "")
			=> Task.FromResult(false);

		/// <inheritdoc/>
		public Task<(bool Succeeded, TReturn? ReturnValue)> TryRequest<TReturn>(Func<Task<TReturn>> Request, bool RethrowException = false, bool DisplayAlert = true, string MemberName = "")
			=> Task.FromResult<(bool, TReturn?)>((false, default));
	}
}
