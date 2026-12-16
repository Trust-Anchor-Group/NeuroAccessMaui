# Connecting to a Neuron

The app needs a working XMPP session for live updates. A device can have internet access while the account is still connecting. A connection can also succeed when the provider doesn't offer a particular service.

## Follow a connection

1. [NetworkService](../../NeuroAccessMaui/Services/Network/NetworkService.cs) tracks connectivity. `LookupXmppHostnameAndPort` looks up the domain's `_xmpp-client._tcp` DNS record. If it finds no usable target, it tries the domain and the default port. A literal IP address skips the lookup.
2. [XmppService](../../NeuroAccessMaui/Services/Xmpp/XmppService.cs) connects the client. `IsOnline` reflects the client's connected state. `ConnectionStateChanged` reports transitions.
3. Service discovery identifies the components available to this account. [TagProfile](../services.md#tagprofile) holds the results, including the PubSub address and push support.
4. Feature services use those components. For example, [identity applications](../kyc.md#finding-templates) load forms from the provider's PubSub service.

## Diagnose a missing update

| Observation | Check |
| --- | --- |
| The connection drops on resume | Follow [session activation](application-lifecycle.md) and `NetworkService_ConnectivityChanged`. |
| A reconnect never happens | Inspect `RetriesAutomatically` and the [server refusal tests](../../tests/NeuroAccessMaui.UnitTests/Connection). |
| Messages arrive but forms are missing | Check the account's PubSub address, permissions and [template validation](../configuration/identity-templates.md#troubleshooting). |
| Updates arrive only while connected | Check [push support and registration](../configuration/push-notifications.md). |
| Only the Home banner is missing | Check the [HTTPS descriptor](../branding.md#publish-banners) and image URLs separately. |

When reporting a problem, include the platform, connection state and time of the transition. Remove account data and private message contents from logs.

---

[All documentation](../README.md)
