using System.Threading;
using System.Threading.Tasks;
using Waher.Networking.XMPP.Push;

namespace NeuroAccessMaui.Services.Push
{
	/// <summary>
	/// Reports push notification tokens to the broker.
	/// </summary>
	public interface IPushTokenRegistrar
	{
		/// <summary>
		/// Reports a push token to the broker, trying again a few times if it fails.
		/// </summary>
		/// <param name="TokenInformation">Token information.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>True if the token was reported.</returns>
		Task<bool> ReportTokenAsync(TokenInformation TokenInformation, CancellationToken CancellationToken);
	}
}
