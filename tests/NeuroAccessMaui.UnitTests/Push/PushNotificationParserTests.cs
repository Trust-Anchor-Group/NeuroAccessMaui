using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Push;

namespace NeuroAccessMaui.UnitTests.Push
{
	/// <summary>Checks how the data of a push becomes a notification, for a push the app gets and for a tap on one the phone showed.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class PushNotificationParserTests
	{
		/// <summary>The data the broker sends for a chat message, as a tap on the notification Android showed carries it.</summary>
		private static Dictionary<string, string> ChatPush() => new()
		{
			["actionType"] = "OpenChat",
			["entityId"] = "alice@example.org/phone",
			["correlationId"] = "alice@example.org/phone",
			["channelId"] = "Messages",
			["title"] = "Message from Alice",
			["body"] = "Tap to read it",
			["fromJid"] = "alice@example.org/phone",
			["isObject"] = "False"
		};

		/// <summary>The action, entity, correlation ID and channel come from the keys the broker adds.</summary>
		[TestMethod]
		public void Test_01_Parse_BrokerKeys_Routing()
		{
			NotificationIntent Intent = PushNotificationParser.Parse(ChatPush(), null, null, NotificationPresentation.StoreOnly);

			Assert.AreEqual(NotificationAction.OpenChat, Intent.Action);
			Assert.AreEqual("alice@example.org", Intent.EntityId);
			Assert.AreEqual("alice@example.org", Intent.CorrelationId);
			Assert.AreEqual("Messages", Intent.Channel);
			Assert.AreEqual(NotificationPresentation.StoreOnly, Intent.Presentation);
		}

		/// <summary>A chat push names the sender by the connection that sent it. The chat it opens, and the record it merges with, use the bare address, which the app keeps the conversation under.</summary>
		[TestMethod]
		public void Test_01a_Parse_OpenChat_BareAddress()
		{
			Dictionary<string, string> Data = ChatPush();
			Data["entityId"] = " bob@example.org/5f2c9a71d0e84b7c ";
			Data["correlationId"] = "bob@example.org/5f2c9a71d0e84b7c";

			NotificationIntent Intent = PushNotificationParser.Parse(Data, null, null, NotificationPresentation.StoreOnly);

			Assert.AreEqual("bob@example.org", Intent.EntityId);
			Assert.AreEqual("bob@example.org", Intent.CorrelationId);
			Assert.AreEqual("alice@example.org/phone", Intent.Extras["fromJid"], "The extras keep what the push said.");

			Data["entityId"] = "bob@example.org";
			Data["correlationId"] = "bob@example.org";
			Intent = PushNotificationParser.Parse(Data, null, null, NotificationPresentation.StoreOnly);

			Assert.AreEqual("bob@example.org", Intent.EntityId, "A bare address stays as it is.");
			Assert.AreEqual("bob@example.org", Intent.CorrelationId);
		}

		/// <summary>Only a chat push loses the resource; other actions keep their entity and correlation ID as sent.</summary>
		[TestMethod]
		public void Test_01b_Parse_OtherActions_KeepAddress()
		{
			Dictionary<string, string> Data = new()
			{
				["actionType"] = "OpenPresenceRequest",
				["entityId"] = "bob@example.org/5f2c9a71d0e84b7c",
				["correlationId"] = "bob@example.org/5f2c9a71d0e84b7c",
				["channelId"] = "Contacts"
			};

			NotificationIntent Intent = PushNotificationParser.Parse(Data, null, null, NotificationPresentation.StoreOnly);

			Assert.AreEqual("bob@example.org/5f2c9a71d0e84b7c", Intent.EntityId);
			Assert.AreEqual("bob@example.org/5f2c9a71d0e84b7c", Intent.CorrelationId);
		}

		/// <summary>The bare address is the part before the first slash, trimmed; null stays null.</summary>
		[TestMethod]
		public void Test_01c_BareAddressOf()
		{
			Assert.AreEqual("bob@example.org", PushNotificationParser.BareAddressOf("bob@example.org/res/with/slashes"));
			Assert.AreEqual("bob@example.org", PushNotificationParser.BareAddressOf(" bob@example.org "));
			Assert.AreEqual("room@muc.example.org", PushNotificationParser.BareAddressOf("room@muc.example.org/Nick"));
			Assert.IsNull(PushNotificationParser.BareAddressOf(null));
		}

		/// <summary>The text of the notification part wins; without it, the data's title and body are used, then the old keys.</summary>
		[TestMethod]
		public void Test_02_Parse_Text_NotificationThenDataThenOldKeys()
		{
			NotificationIntent FromNotification = PushNotificationParser.Parse(ChatPush(), "Shown title", "Shown body", NotificationPresentation.RenderAndStore);
			Assert.AreEqual("Shown title", FromNotification.Title);
			Assert.AreEqual("Shown body", FromNotification.Body);

			NotificationIntent FromData = PushNotificationParser.Parse(ChatPush(), null, " ", NotificationPresentation.RenderAndStore);
			Assert.AreEqual("Message from Alice", FromData.Title);
			Assert.AreEqual("Tap to read it", FromData.Body, "Blank text counts as none.");

			Dictionary<string, string> Old = new()
			{
				["channelId"] = "Messages",
				["myTitle"] = "Old title",
				["myBody"] = "Old body"
			};
			NotificationIntent FromOldKeys = PushNotificationParser.Parse(Old, null, null, NotificationPresentation.RenderAndStore);
			Assert.AreEqual("Old title", FromOldKeys.Title);
			Assert.AreEqual("Old body", FromOldKeys.Body);
		}

		/// <summary>Without any text the title is empty and the body null, so a notification never shows "null".</summary>
		[TestMethod]
		public void Test_03_Parse_NoText_EmptyTitleNullBody()
		{
			Dictionary<string, string> Data = new() { ["channelId"] = "Tokens" };

			NotificationIntent Intent = PushNotificationParser.Parse(Data, null, null, NotificationPresentation.RenderAndStore);

			Assert.AreEqual(string.Empty, Intent.Title);
			Assert.IsNull(Intent.Body);
			Assert.AreEqual(NotificationAction.Unknown, Intent.Action);
		}

		/// <summary>The action is read from actionType, else from action, without regard to case. An unknown one opens nothing.</summary>
		[TestMethod]
		public void Test_04_Parse_Action_ActionTypeThenAction()
		{
			Assert.AreEqual(NotificationAction.OpenIdentity,
				PushNotificationParser.Parse(new Dictionary<string, string> { ["action"] = "openidentity" }, null, null, NotificationPresentation.StoreOnly).Action);
			Assert.AreEqual(NotificationAction.OpenToken,
				PushNotificationParser.Parse(new Dictionary<string, string> { ["actionType"] = "OpenToken", ["action"] = "OpenChat" }, null, null, NotificationPresentation.StoreOnly).Action);
			Assert.AreEqual(NotificationAction.Unknown,
				PushNotificationParser.Parse(new Dictionary<string, string> { ["actionType"] = "OpenSomethingNew" }, null, null, NotificationPresentation.StoreOnly).Action);
			Assert.AreEqual(NotificationAction.Unknown,
				PushNotificationParser.Parse(new Dictionary<string, string> { ["actionType"] = "42" }, null, null, NotificationPresentation.StoreOnly).Action,
				"A number that names no action is not one.");
		}

		/// <summary>A push marked silent is only stored, whatever the caller asked for.</summary>
		[TestMethod]
		public void Test_05_Parse_Silent_StoreOnly()
		{
			foreach (string Key in new[] { "silent", "delivery.silent" })
			{
				foreach (string Value in new[] { "1", "true", "YES" })
				{
					Dictionary<string, string> Data = ChatPush();
					Data[Key] = Value;
					Assert.AreEqual(NotificationPresentation.StoreOnly,
						PushNotificationParser.Parse(Data, null, null, NotificationPresentation.RenderAndStore).Presentation, Key + "=" + Value);
				}
			}

			Dictionary<string, string> NotSilent = ChatPush();
			NotSilent["silent"] = "false";
			Assert.AreEqual(NotificationPresentation.RenderAndStore,
				PushNotificationParser.Parse(NotSilent, null, null, NotificationPresentation.RenderAndStore).Presentation);
		}

		/// <summary>The rule's keys are kept as extras; those Firebase, Android and iOS add are left out.</summary>
		[TestMethod]
		public void Test_06_Parse_Extras_LeaveOutPlatformKeys()
		{
			Dictionary<string, string> Data = ChatPush();
			Data["from"] = "123456789012";
			Data["collapse_key"] = "com.tag.NeuroAccess";
			Data["google.message_id"] = "0:1700000000";
			Data["gcm.notification.title"] = "Message from Alice";
			Data["aps"] = "{ alert = ... }";
			Data["notificationIntent"] = "{}";

			NotificationIntent Intent = PushNotificationParser.Parse(Data, null, null, NotificationPresentation.StoreOnly);

			Assert.AreEqual("alice@example.org/phone", Intent.Extras["fromJid"]);
			Assert.AreEqual("False", Intent.Extras["isObject"]);
			Assert.AreEqual("Message from Alice", Intent.Extras["title"]);
			Assert.IsFalse(Intent.Extras.ContainsKey("from"), "On a tap, from is the Firebase sender, not the one who asks.");
			Assert.IsFalse(Intent.Extras.ContainsKey("collapse_key"));
			Assert.IsFalse(Intent.Extras.ContainsKey("google.message_id"));
			Assert.IsFalse(Intent.Extras.ContainsKey("gcm.notification.title"));
			Assert.IsFalse(Intent.Extras.ContainsKey("aps"));
			Assert.IsFalse(Intent.Extras.ContainsKey("notificationIntent"));
		}

		/// <summary>A push without a channel gets none, so each platform can decide what to do with it.</summary>
		[TestMethod]
		public void Test_07_Parse_NoChannel_Null()
		{
			Dictionary<string, string> Data = ChatPush();
			Data.Remove("channelId");

			Assert.IsNull(PushNotificationParser.Parse(Data, null, null, NotificationPresentation.StoreOnly).Channel);
		}

		/// <summary>Push data is told apart from the extras of other intents, such as a launch from the app icon or a link.</summary>
		[TestMethod]
		public void Test_08_HasPushData_BrokerKeysOnly()
		{
			Assert.IsTrue(PushNotificationParser.HasPushData(ChatPush()));
			Assert.IsTrue(PushNotificationParser.HasPushData(new Dictionary<string, string> { ["correlationId"] = "x" }));
			Assert.IsTrue(PushNotificationParser.HasPushData(new Dictionary<string, string> { ["channelId"] = "Contracts" }));
			Assert.IsFalse(PushNotificationParser.HasPushData(new Dictionary<string, string>()));
			Assert.IsFalse(PushNotificationParser.HasPushData(new Dictionary<string, string> { ["profile"] = "0", ["title"] = "Hi" }));
			Assert.IsFalse(PushNotificationParser.HasPushData(new Dictionary<string, string> { ["entityId"] = "" }), "An empty value is none.");
		}

		/// <summary>Only the keys Firebase, Android and iOS add count as theirs.</summary>
		[TestMethod]
		public void Test_09_IsPlatformKey()
		{
			foreach (string Key in new[] { "from", "collapse_key", "aps", "notificationIntent", "google.sent_time", "google.c.a.e", "gcm.message_id", "gcm.notification.body" })
				Assert.IsTrue(PushNotificationParser.IsPlatformKey(Key), Key);

			foreach (string Key in new[] { "fromJid", "title", "body", "channelId", "googleish", "gcm", "message", "sender" })
				Assert.IsFalse(PushNotificationParser.IsPlatformKey(Key), Key);
		}
	}
}
