using System.Threading.Tasks;
using Foundation;
using Microsoft.Maui;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Intents;
using UIKit;
using UserNotifications;

namespace NeuroAccessMaui.Platforms.iOS
{
	/// <summary>
	/// Connects the app's window and handles the links and notification taps delivered to its scene.
	/// </summary>
	[Register("SceneDelegate")]
	public class SceneDelegate : MauiUISceneDelegate
	{
		/// <inheritdoc/>
		public override void WillConnect(UIScene Scene, UISceneSession Session, UISceneConnectionOptions ConnectionOptions)
		{
			// The loading page reads queued onboarding links as soon as the window is created.
			HandleUrls(ConnectionOptions.UrlContexts);
			base.WillConnect(Scene, Session, ConnectionOptions);

			if (ConnectionOptions.NotificationResponse is UNNotificationResponse Response)
				NotificationDelegate.HandleNotificationResponse(Response);
		}

		/// <inheritdoc/>
		public override bool OpenUrl(UIScene Scene, NSSet<UIOpenUrlContext> UrlContexts)
		{
			return base.OpenUrl(Scene, UrlContexts) || HandleUrls(UrlContexts);
		}

		private static bool HandleUrls(NSSet<UIOpenUrlContext>? UrlContexts)
		{
			if (UrlContexts is null)
				return false;

			bool Handled = false;
			foreach (UIOpenUrlContext Context in UrlContexts)
			{
				string? Url = Context.Url.AbsoluteString;
				if (string.IsNullOrEmpty(Url))
					continue;

				AppIntent Intent = new()
				{
					Action = Constants.IntentActions.OpenUrl,
					Data = Url
				};

				_ = App.ObserveLifecycleAsync(() =>
				{
					IIntentService IntentService = ServiceRef.IntentService;
					if (ServiceRef.NavigationService.CurrentPage is not null)
						return IntentService.ProcessIntentAsync(Intent);

					IntentService.QueueIntent(Intent);
					return Task.CompletedTask;
				});
				Handled = true;
			}
			return Handled;
		}
	}
}
