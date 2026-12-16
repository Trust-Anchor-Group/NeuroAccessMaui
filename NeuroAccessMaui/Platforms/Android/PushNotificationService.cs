using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AndroidX.Core.App;
using Firebase.Messaging;
using global::Android.App;
using global::Android.Content;
using global::Android.Gms.Extensions;
using global::Android.Graphics;
using Microsoft.Extensions.DependencyInjection;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Push;
using NeuroAccessMaui.Services.Xmpp;
using Waher.Events;
using Waher.Networking.XMPP.Push;
using Waher.Runtime.Inventory;
using Waher.Security;
using Application = Android.App.Application;

namespace NeuroAccessMaui.Platforms.Android
{


	/// <summary>
	/// Receives the pushes Firebase hands to the app, and new push tokens.
	/// </summary>
	/// <remarks>
	/// Firebase hands a push to the app only while the app is in the foreground, or when the push has no notification part.
	/// Otherwise Android shows the notification itself, and a tap on it opens <see cref="MainActivity"/> with the push's
	/// data. This service is listed before the one of Plugin.Firebase, so that one gets neither pushes nor new tokens.
	/// </remarks>
	[Service(Exported = false)]
	[IntentFilter(["com.google.firebase.MESSAGING_EVENT", "com.google.firebase.INSTANCE_ID_EVENT"])]
	public class MessagingService : FirebaseMessagingService
	{
		/// <summary>
		/// Stores a push, and shows it unless it is silent.
		/// </summary>
		/// <param name="Message">The push.</param>
		public override void OnMessageReceived(RemoteMessage Message)
		{
			_ = this.HandleMessageAsync(Message);
		}

		/// <summary>
		/// Passes a new push token on to the push service, which reports it to the broker.
		/// </summary>
		/// <param name="Token">The new token.</param>
		public override void OnNewToken(string Token)
		{
			base.OnNewToken(Token);
			_ = ReportNewTokenAsync(Token);
		}

		/// <summary>
		/// Passes a new push token on to the push service, once local storage is ready.
		/// </summary>
		/// <param name="Token">The new token.</param>
		private static async Task ReportNewTokenAsync(string Token)
		{
			try
			{
				// The push service is loaded with local storage, which may still be starting.
				await App.WaitForCoreAsync(CancellationToken.None);

				TokenInformation TokenInformation = new()
				{
					Token = Token,
					Service = PushMessagingService.Firebase,
					ClientType = ClientType.Android
				};

				await ServiceRef.PushNotificationService.CheckPushNotificationToken(TokenInformation, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				if (!App.IsLifecycleException(Ex))
					ServiceRef.LogService.LogException(Ex);
			}
		}

		private async Task HandleMessageAsync(RemoteMessage Message)
		{
			try
			{
				Dictionary<string, string> Data = new Dictionary<string, string>(Message.Data);
				RemoteMessage.Notification? Notification = Message.GetNotification();

				// The text is in the notification part of the push, and in its data for a push without one.
				NotificationIntent Intent = PushNotificationParser.Parse(Data, Notification?.Title, Notification?.Body,
					NotificationPresentation.RenderAndStore);
				Intent.Channel ??= Constants.PushChannels.Messages;

				string Raw = JsonSerializer.Serialize(Data);

				IServiceProvider? Provider = ServiceRef.Provider;
				if (Provider is null)
				{
					return;
				}

				if (!await PrepareIdentityPushAsync(Intent, Data))
					return;

				INotificationServiceV2 NotificationService = Provider.GetRequiredService<INotificationServiceV2>();
				await NotificationService.AddAsync(Intent, NotificationSource.Push, Raw, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Says what a push means when the server obsoletes an identity. For a preview, which the server obsoletes just before
		/// it removes it, that is never news about the user's identity: the application ran out of time, and the push says so,
		/// or the application goes on or had ended already, and nothing is shown. An identity the phone keeps no application
		/// for is news only when it is the ID the user has.
		/// </summary>
		/// <param name="Intent">The notification. It is changed to say that the application ran out of time, when it did.</param>
		/// <param name="Data">The push's data.</param>
		/// <returns>If the push is shown.</returns>
		internal static async Task<bool> PrepareIdentityPushAsync(NotificationIntent Intent, IReadOnlyDictionary<string, string> Data)
		{
			if (!string.Equals(Intent.Channel, Constants.PushChannels.Identities, StringComparison.OrdinalIgnoreCase) ||
				!Data.TryGetValue("state", out string? State) ||
				!string.Equals(State, nameof(IdentityState.Obsoleted), StringComparison.OrdinalIgnoreCase) ||
				string.IsNullOrWhiteSpace(Intent.EntityId))
			{
				return true;
			}

			try
			{
				// The applications are stored on the phone, which may still be starting.
				await App.WaitForCoreAsync(CancellationToken.None);

				string IdentityId = Intent.EntityId;
				KycReference? Reference = await ServiceRef.KycService.FindReferenceByIdentityIdAsync(IdentityId);
				if (Reference is null)
					return SameIdentity(ServiceRef.TagProfile.LegalIdentity?.Id, IdentityId);

				if (!Reference.IsPreviewIdentity(IdentityId))
					return true;

				// The phone learns that a preview was turned down only once it connects, so an earlier push that said so counts.
				if (!KycPreviewEndRules.RanOutOfTime(!string.IsNullOrWhiteSpace(Reference.FinalIdentityId),
					KycServerStates.OfApplication(Reference.PreviewIdentityState)) ||
					await WasTurnedDownAsync(IdentityId))
				{
					return false;
				}

				Intent.Title = ServiceRef.Localizer[nameof(AppResources.NotificationApplicationRanOutOfTimeTitle)];
				Intent.Body = ServiceRef.Localizer[nameof(AppResources.NotificationApplicationRanOutOfTimeBody)];
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return true;
			}
		}

		/// <summary>
		/// Checks if a notification is stored that an identity was turned down or reported as misused.
		/// </summary>
		/// <param name="IdentityId">The identity's identifier.</param>
		/// <returns>If such a notification is stored.</returns>
		private static async Task<bool> WasTurnedDownAsync(string IdentityId)
		{
			INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			IReadOnlyList<NotificationRecord> Records = await NotificationService.GetAsync(new NotificationQuery()
			{
				Channels = [Constants.PushChannels.Identities]
			}, CancellationToken.None);

			foreach (NotificationRecord Record in Records)
			{
				if (!SameIdentity(Record.CorrelationId, IdentityId) && !SameIdentity(Record.EntityId, IdentityId))
					continue;

				string? RecordState = StateOf(Record.ExtrasJson);
				if (string.Equals(RecordState, nameof(IdentityState.Rejected), StringComparison.OrdinalIgnoreCase) ||
					string.Equals(RecordState, nameof(IdentityState.Compromised), StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>
		/// Reads the identity state a stored notification names in its extras.
		/// </summary>
		/// <param name="ExtrasJson">The notification's extras, as a JSON object of strings.</param>
		/// <returns>The state, or null when there is none.</returns>
		private static string? StateOf(string? ExtrasJson)
		{
			if (string.IsNullOrWhiteSpace(ExtrasJson))
				return null;

			try
			{
				Dictionary<string, string>? Extras = JsonSerializer.Deserialize<Dictionary<string, string>>(ExtrasJson);
				return Extras is not null && Extras.TryGetValue("state", out string? Value) ? Value : null;
			}
			catch (JsonException)
			{
				return null;
			}
		}

		/// <summary>
		/// Checks if two identity identifiers name the same identity, without regard to case.
		/// </summary>
		/// <param name="Left">One identifier, if any.</param>
		/// <param name="Right">The other identifier, if any.</param>
		/// <returns>If both are given and the same.</returns>
		private static bool SameIdentity(string? Left, string? Right)
		{
			return !string.IsNullOrWhiteSpace(Left) && !string.IsNullOrWhiteSpace(Right) &&
				string.Equals(Left.Trim(), Right.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}
}
