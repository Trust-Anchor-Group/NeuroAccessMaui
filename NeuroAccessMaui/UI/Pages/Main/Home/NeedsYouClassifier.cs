using System.Text.Json;
using NeuroAccessMaui.Services.Notification;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// Decides if a stored notification asks the user to answer something, and what, so Home can list it under Needs you.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. It reads the action, channel and extras that the app's services
	/// put on each notification. Only requests count: contract invitations, petitions to see a contract, to sign or to see
	/// the ID, contact requests and access requests for things. Everything else only informs, and stays in Notifications.
	/// </remarks>
	public static class NeedsYouClassifier
	{
		/// <summary>
		/// The channel of the access requests for things. It equals <c>Constants.PushChannels.Provisioning</c>.
		/// </summary>
		public const string ThingsChannel = "Provisioning";

		private const string kindKey = "kind";
		private const string invitationKind = "invitation";
		private const string contractIdKey = "contractId";
		private const string signatoryIdKey = "signatoryId";

		/// <summary>
		/// Decides what a notification asks the user to answer.
		/// </summary>
		/// <param name="Action">The notification's action, as stored: a name from <see cref="NotificationAction"/>.</param>
		/// <param name="Channel">The notification's channel.</param>
		/// <param name="ExtrasJson">The notification's extras, as a JSON object of strings.</param>
		/// <returns>What the notification asks, or <see cref="NeedsYouKind.None"/> if it only informs.</returns>
		public static NeedsYouKind Classify(string? Action, string? Channel, string? ExtrasJson)
		{
			if (string.IsNullOrWhiteSpace(Action) || !Enum.TryParse(Action.Trim(), true, out NotificationAction Parsed))
				return NeedsYouKind.None;

			switch (Parsed)
			{
				case NotificationAction.OpenContract:
					// Other contract notifications tell that a contract was signed, changed or removed.
					return string.Equals(ValueOf(ParseExtras(ExtrasJson), kindKey), invitationKind, StringComparison.OrdinalIgnoreCase)
						? NeedsYouKind.Contract
						: NeedsYouKind.None;

				case NotificationAction.OpenPetition:
					IReadOnlyDictionary<string, string> Extras = ParseExtras(ExtrasJson);

					if (!string.IsNullOrWhiteSpace(ValueOf(Extras, contractIdKey)))
						return NeedsYouKind.ContractAccess;

					if (!string.IsNullOrWhiteSpace(ValueOf(Extras, signatoryIdKey)))
						return NeedsYouKind.Signature;

					return NeedsYouKind.IdRequest;

				case NotificationAction.OpenPresenceRequest:
					return string.Equals(Channel?.Trim(), ThingsChannel, StringComparison.OrdinalIgnoreCase)
						? NeedsYouKind.ThingAccess
						: NeedsYouKind.ContactRequest;

				default:
					return NeedsYouKind.None;
			}
		}

		/// <summary>
		/// Reads a notification's extras.
		/// </summary>
		/// <param name="ExtrasJson">The extras, as a JSON object of strings.</param>
		/// <returns>The extras, or none if the text is empty or not such an object.</returns>
		private static IReadOnlyDictionary<string, string> ParseExtras(string? ExtrasJson)
		{
			if (string.IsNullOrWhiteSpace(ExtrasJson))
				return new Dictionary<string, string>(StringComparer.Ordinal);

			try
			{
				Dictionary<string, string>? Parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(ExtrasJson);
				return Parsed ?? new Dictionary<string, string>(StringComparer.Ordinal);
			}
			catch (JsonException)
			{
				return new Dictionary<string, string>(StringComparer.Ordinal);
			}
		}

		/// <summary>
		/// Gets a value from the extras.
		/// </summary>
		/// <param name="Extras">The extras.</param>
		/// <param name="Key">The value's key.</param>
		/// <returns>The value, or null if it is missing.</returns>
		private static string? ValueOf(IReadOnlyDictionary<string, string> Extras, string Key)
		{
			return Extras.TryGetValue(Key, out string? Value) ? Value : null;
		}
	}
}
