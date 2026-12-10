using System;
using System.Collections.Generic;
using NeuroAccessMaui.Services.Notification;

namespace NeuroAccessMaui.Services.Push
{
	/// <summary>
	/// Turns the key/value data of a push message into a <see cref="NotificationIntent"/>, the same way on Android and iOS,
	/// for a push that arrives while the app runs and for a tap on a notification the phone showed itself.
	/// </summary>
	/// <remarks>
	/// The broker sends the rule's action as <c>actionType</c>, <c>entityId</c> and <c>correlationId</c>, the channel as
	/// <c>channelId</c>, and every entry of the rule's <c>context</c> and <c>data</c> as a key of its own. The rules put the
	/// title and body in <c>title</c> and <c>body</c> too, because a tap on a notification the phone showed does not carry
	/// the notification's own text. <c>myTitle</c> and <c>myBody</c> are read last, for older rules.
	/// </remarks>
	public static class PushNotificationParser
	{
		/// <summary>
		/// The keys that only a push from the broker carries.
		/// </summary>
		private static readonly string[] pushKeys = ["actionType", "action", "channelId", "entityId", "correlationId"];

		/// <summary>
		/// Checks if a set of key/value data comes from a push of the broker.
		/// </summary>
		/// <param name="Data">The data, such as the extras of the intent a tap opens.</param>
		/// <returns>If the data names an action, a channel, an entity or a correlation ID.</returns>
		public static bool HasPushData(IReadOnlyDictionary<string, string> Data)
		{
			foreach (string Key in pushKeys)
			{
				if (!string.IsNullOrEmpty(ValueOf(Data, Key)))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Checks if a key is one that Firebase, Android or iOS add to a push, rather than one of the rule's.
		/// </summary>
		/// <remarks>
		/// On Android the intent a tap opens carries <c>from</c> (the Firebase sender), <c>collapse_key</c> and keys starting
		/// with <c>google.</c> or <c>gcm.</c>. On iOS the push carries <c>aps</c> and keys starting with <c>google.</c> or
		/// <c>gcm.</c>. <c>notificationIntent</c> is the app's own serialized intent. None of them are routing data.
		/// </remarks>
		/// <param name="Key">The key.</param>
		/// <returns>If the key is left out of the intent's extras.</returns>
		public static bool IsPlatformKey(string Key)
		{
			return Key.StartsWith("google.", StringComparison.Ordinal) ||
				Key.StartsWith("gcm.", StringComparison.Ordinal) ||
				Key is "from" or "collapse_key" or "aps" or "notificationIntent";
		}

		/// <summary>
		/// Builds the notification a push describes.
		/// </summary>
		/// <param name="Data">The push's key/value data.</param>
		/// <param name="Title">The title of the notification part of the push, if the platform gives it.</param>
		/// <param name="Body">The body of the notification part of the push, if the platform gives it.</param>
		/// <param name="Presentation">How the notification is presented, unless the push is marked silent, which only stores
		/// it.</param>
		/// <returns>The notification. Its channel is null when the push names none.</returns>
		public static NotificationIntent Parse(IReadOnlyDictionary<string, string> Data, string? Title, string? Body,
			NotificationPresentation Presentation)
		{
			NotificationAction Action = ParseAction(FirstText(ValueOf(Data, "actionType"), ValueOf(Data, "action")));
			string? EntityId = FirstText(ValueOf(Data, "entityId"));
			string? CorrelationId = FirstText(ValueOf(Data, "correlationId"));

			if (Action == NotificationAction.OpenChat)
			{
				EntityId = BareAddressOf(EntityId);
				CorrelationId = BareAddressOf(CorrelationId);
			}

			NotificationIntent Intent = new()
			{
				Title = FirstText(Title, ValueOf(Data, "title"), ValueOf(Data, "myTitle")) ?? string.Empty,
				Body = FirstText(Body, ValueOf(Data, "body"), ValueOf(Data, "myBody")),
				Channel = FirstText(ValueOf(Data, "channelId")),
				Action = Action,
				EntityId = EntityId,
				CorrelationId = CorrelationId,
				Presentation = IsSilent(Data) ? NotificationPresentation.StoreOnly : Presentation
			};

			foreach (KeyValuePair<string, string> Item in Data)
			{
				if (!IsPlatformKey(Item.Key) && Item.Value is not null)
					Intent.Extras[Item.Key] = Item.Value;
			}

			return Intent;
		}

		/// <summary>
		/// Checks if a push is marked silent, with <c>silent</c> or <c>delivery.silent</c> set to <c>1</c>, <c>true</c> or
		/// <c>yes</c>.
		/// </summary>
		/// <param name="Data">The push's key/value data.</param>
		/// <returns>If the push is only stored.</returns>
		public static bool IsSilent(IReadOnlyDictionary<string, string> Data)
		{
			return IsTrue(ValueOf(Data, "silent")) || IsTrue(ValueOf(Data, "delivery.silent"));
		}

		/// <summary>
		/// Reads an action by its name, without regard to case.
		/// </summary>
		/// <param name="Value">The name, if any.</param>
		/// <returns>The action, or <see cref="NotificationAction.Unknown"/> when there is none or it is not known.</returns>
		private static NotificationAction ParseAction(string? Value)
		{
			if (Value is not null &&
				Enum.TryParse(Value, true, out NotificationAction Action) &&
				Enum.IsDefined(Action))
			{
				return Action;
			}

			return NotificationAction.Unknown;
		}

		/// <summary>
		/// Gets an address without its resource, the part after the first /.
		/// </summary>
		/// <remarks>
		/// The broker's chat rule names the sender by the full address of the connection that sent the message. That
		/// connection is usually gone when the push is tapped, and the app keeps each conversation under the bare address, so
		/// a chat push is routed and merged by the bare address.
		/// </remarks>
		/// <param name="Address">The address, if any.</param>
		/// <returns>The address without its resource, or null when there is none.</returns>
		public static string? BareAddressOf(string? Address)
		{
			if (Address is null)
				return null;

			string Result = Address.Trim();
			int Slash = Result.IndexOf('/');

			return Slash >= 0 ? Result[..Slash] : Result;
		}

		/// <summary>
		/// Gets the first value that has text.
		/// </summary>
		/// <param name="Values">The values, in order of preference.</param>
		/// <returns>The first value that is neither null, empty nor white space, or null when there is none.</returns>
		private static string? FirstText(params string?[] Values)
		{
			foreach (string? Value in Values)
			{
				if (!string.IsNullOrWhiteSpace(Value))
					return Value;
			}

			return null;
		}

		/// <summary>
		/// Gets the value of a key.
		/// </summary>
		/// <param name="Data">The data.</param>
		/// <param name="Key">The key.</param>
		/// <returns>The value, or null when the key is missing.</returns>
		private static string? ValueOf(IReadOnlyDictionary<string, string> Data, string Key)
		{
			return Data.TryGetValue(Key, out string? Value) ? Value : null;
		}

		/// <summary>
		/// Checks if a value says yes.
		/// </summary>
		/// <param name="Value">The value, if any.</param>
		/// <returns>If the value is <c>1</c>, <c>true</c> or <c>yes</c>, without regard to case.</returns>
		private static bool IsTrue(string? Value)
		{
			return Value is not null &&
				(Value.Equals("1", StringComparison.OrdinalIgnoreCase) ||
				Value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
				Value.Equals("yes", StringComparison.OrdinalIgnoreCase));
		}
	}
}
