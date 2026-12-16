using NeuroAccessMaui.Services.Notification;

namespace NeuroAccessMaui.UnitTests.Notifications
{
	/// <summary>Checks compatibility with identifiers already stored by the notification service.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class NotificationIntentTests
	{
		/// <summary>OS taps must find the same record regardless of dictionary order, with the original UTF-8 text.</summary>
		[TestMethod]
		public void Test_01_ComputeId_StoredNotification_UsesOrdinalExtras()
		{
			NotificationIntent Intent = new()
			{
				Channel = "Messages",
				Action = NotificationAction.OpenChat,
				EntityId = "a@example.org",
				CorrelationId = "42",
				Title = "Hej Åsa",
				Extras = new() { ["a"] = "1", ["Z"] = "2" }
			};

			Assert.AreEqual("E43C82CD56106266997B495F51C80BF0ABB075E4EAA3DACF3B2B9722B6DEFCDA", Intent.ComputeId(NotificationSource.Push));
			Assert.AreEqual("32BF30AB8D56B276ED8067589AAE1987F8AC1587940FE5EDCDF6CB03D4CA5121", Intent.ComputeId(NotificationSource.Push, "abc"));
		}

		/// <summary>Missing optional fields still have a separator, and the transport distinguishes otherwise identical intents.</summary>
		[TestMethod]
		public void Test_02_ComputeId_EmptyIntent_KeepsFieldPositionsAndSource()
		{
			NotificationIntent Intent = new();

			Assert.AreEqual("E88344D66939439DEE5506321D8141F8801356F1C824A780EB04ADAED8B5297B", Intent.ComputeId(NotificationSource.Xmpp));
			Assert.AreNotEqual(Intent.ComputeId(NotificationSource.Xmpp), Intent.ComputeId(NotificationSource.Push));
		}
	}
}
