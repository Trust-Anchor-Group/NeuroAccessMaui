using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Firebase.CloudMessaging;
using Foundation;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Push;
using UserNotifications;

namespace NeuroAccessMaui
{
	/// <summary>
	/// Handles the notifications iOS hands to the app: pushes and local notifications that come while the app is in the
	/// foreground, and taps on notifications.
	/// </summary>
	public class NotificationDelegate : UNUserNotificationCenterDelegate
	{
		private static (string RequestId, double DeliveredAt, string ActionId)? lastHandledResponse;

		/// <summary>
		/// Stores a notification that comes while the app is in the foreground, without showing a banner.
		/// </summary>
		/// <remarks>
		/// The notification is only stored. Storing it with its own presentation would schedule a local notification, which
		/// comes back here.
		/// </remarks>
		/// <param name="Center">The notification center.</param>
		/// <param name="Notification">The notification.</param>
		/// <param name="CompletionHandler">Tells iOS how to present the notification.</param>
		[Export("userNotificationCenter:willPresentNotification:withCompletionHandler:")]
		public override void WillPresentNotification(UNUserNotificationCenter Center, UNNotification Notification,
			Action<UNNotificationPresentationOptions> CompletionHandler)
		{
			NSDictionary UserInfo = Notification.Request.Content.UserInfo;

			try
			{
				Messaging.SharedInstance.AppDidReceiveMessage(UserInfo);

				NotificationIntent? Intent = ParseIntent(UserInfo, out string RawPayload);
				if (Intent is not null)
				{
					Intent.Presentation = NotificationPresentation.StoreOnly;
					_ = AddAsync(Intent, RawPayload);
				}
			}
			catch (Exception Ex)
			{
				LogException(Ex);
			}

			CompletionHandler(UNNotificationPresentationOptions.None);
		}

		/// <summary>
		/// Stores a tapped notification and opens it.
		/// </summary>
		/// <param name="Center">The notification center.</param>
		/// <param name="Response">The user's response to the notification.</param>
		/// <param name="CompletionHandler">Tells iOS the response is handled.</param>
		[Export("userNotificationCenter:didReceiveNotificationResponse:withCompletionHandler:")]
		public override void DidReceiveNotificationResponse(UNUserNotificationCenter Center, UNNotificationResponse Response,
			Action CompletionHandler)
		{
			try
			{
				HandleNotificationResponse(Response);
			}
			finally
			{
				CompletionHandler();
			}
		}

		/// <summary>
		/// Stores and routes a tap from the notification center or a newly connected scene.
		/// </summary>
		/// <param name="Response">The user's response to the notification.</param>
		internal static void HandleNotificationResponse(UNNotificationResponse Response)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				try
				{
					UNNotification Notification = Response.Notification;
					(string RequestId, double DeliveredAt, string ActionId) ResponseKey =
						(Notification.Request.Identifier, Notification.Date.SecondsSinceReferenceDate, Response.ActionIdentifier);

					// The scene and notification center can both deliver the response that opened the scene.
					if (lastHandledResponse == ResponseKey)
						return;

					NotificationIntent? Intent = ParseIntent(Notification.Request.Content.UserInfo, out string RawPayload);
					if (Intent is null)
						return;

					lastHandledResponse = ResponseKey;
					Intent.Presentation = NotificationPresentation.StoreOnly;
					_ = AddAndOpenAsync(Intent, RawPayload);
				}
				catch (Exception Ex)
				{
					LogException(Ex);
				}
			});
		}

		/// <summary>
		/// Stores a push that iOS hands to <c>application:didReceiveRemoteNotification:fetchCompletionHandler:</c>.
		/// </summary>
		/// <remarks>
		/// iOS hands every push there while the app is in the foreground, and a push without an alert also while the app is in
		/// the background. A push with an alert is stored by <see cref="WillPresentNotification"/> in the foreground, and when
		/// the user taps it otherwise, so it is left out here. A push without an alert is silent, and is only stored.
		/// </remarks>
		/// <param name="UserInfo">The push payload.</param>
		/// <returns>A task that completes when the push has been stored, or left out, or when storing it failed and was logged.</returns>
		public static async Task ProcessSilentNotificationAsync(NSDictionary UserInfo)
		{
			try
			{
				(string? AlertTitle, string? AlertBody) = ReadAlert(UserInfo);
				if (AlertTitle is not null || AlertBody is not null)
					return;

				NotificationIntent? Intent = ParseIntent(UserInfo, out string RawPayload);
				if (Intent is null)
					return;

				Intent.Presentation = NotificationPresentation.StoreOnly;
				await AddAsync(Intent, RawPayload);
			}
			catch (Exception Ex)
			{
				LogException(Ex);
			}
		}

		/// <summary>
		/// Stores a notification.
		/// </summary>
		/// <param name="Intent">The parsed notification intent.</param>
		/// <param name="RawPayload">The serialized notification payload.</param>
		/// <returns>A task that completes when the notification has been stored, or when storing it failed and was logged.</returns>
		private static async Task AddAsync(NotificationIntent Intent, string RawPayload)
		{
			try
			{
				INotificationServiceV2 Service = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				await Service.AddAsync(Intent, NotificationSource.Push, RawPayload, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				LogException(Ex);
			}
		}

		/// <summary>
		/// Stores a tapped notification and then opens it.
		/// </summary>
		/// <remarks>
		/// The record must be stored before it is opened; starting both without waiting let the opening run first, find no
		/// record and drop the tap. A notification merged into a stored one of the same event keeps the stored one's ID, so
		/// the event is opened by its channel, action and correlation ID. A notification without a correlation ID is never
		/// merged, and is opened by its own ID.
		/// </remarks>
		/// <param name="Intent">The parsed notification intent.</param>
		/// <param name="RawPayload">The serialized notification payload.</param>
		/// <returns>A task that completes when the tap has been routed, or when handling it failed and was logged.</returns>
		private static async Task AddAndOpenAsync(NotificationIntent Intent, string RawPayload)
		{
			try
			{
				INotificationServiceV2 Service = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				await Service.AddAsync(Intent, NotificationSource.Push, RawPayload, CancellationToken.None);

				if (!await Service.OpenEventAsync(Intent.Channel, Intent.Action, Intent.CorrelationId, Intent.EntityId,
					CancellationToken.None))
				{
					await Service.ConsumeAsync(Service.ComputeId(Intent, NotificationSource.Push), CancellationToken.None);
				}
			}
			catch (Exception Ex)
			{
				LogException(Ex);
			}
		}

		private static void LogException(Exception Ex)
		{
			// A failed startup has already been reported by the application lifecycle.
			if (App.IsLifecycleException(Ex))
				return;

			try
			{
				ServiceRef.LogService.LogException(Ex);
			}
			catch (Exception LoggingError)
			{
				Console.WriteLine(LoggingError);
			}
		}

		/// <summary>
		/// Builds the notification that a push, or a local notification the app scheduled, describes.
		/// </summary>
		/// <remarks>
		/// A local notification carries the whole notification in <c>notificationIntent</c>. A push carries the broker's keys,
		/// see <see cref="PushNotificationParser"/>, and its text in <c>aps.alert</c>. A push that names no channel is not
		/// one of the app's.
		/// </remarks>
		/// <param name="UserInfo">The notification's user info.</param>
		/// <param name="RawPayload">The payload to store with the notification.</param>
		/// <returns>The notification, or null when it is not one of the app's.</returns>
		private static NotificationIntent? ParseIntent(NSDictionary UserInfo, out string RawPayload)
		{
			if (UserInfo["notificationIntent"] is NSString Serialized)
			{
				RawPayload = Serialized.ToString();
				return JsonSerializer.Deserialize<NotificationIntent>(RawPayload);
			}

			Dictionary<string, string> Data = [];
			foreach (NSObject Key in UserInfo.Keys)
			{
				string Name = Key.ToString();
				if (!PushNotificationParser.IsPlatformKey(Name))
					Data[Name] = UserInfo[Key]?.ToString() ?? string.Empty;
			}

			RawPayload = JsonSerializer.Serialize(Data);

			(string? AlertTitle, string? AlertBody) = ReadAlert(UserInfo);
			NotificationIntent Intent = PushNotificationParser.Parse(Data, AlertTitle, AlertBody, NotificationPresentation.RenderAndStore);
			return Intent.Channel is null ? null : Intent;
		}

		/// <summary>
		/// Reads the text of a push's alert, from <c>aps.alert</c>.
		/// </summary>
		/// <param name="UserInfo">The push payload.</param>
		/// <returns>The alert's title and body, each null when the push has none.</returns>
		private static (string? Title, string? Body) ReadAlert(NSDictionary UserInfo)
		{
			if (UserInfo["aps"] is not NSDictionary Aps)
				return (null, null);

			NSObject? Alert = Aps["alert"];
			if (Alert is NSDictionary Fields)
				return (Fields["title"]?.ToString(), Fields["body"]?.ToString());

			if (Alert is NSString Text)
				return (null, Text.ToString());

			return (null, null);
		}
	}
}
