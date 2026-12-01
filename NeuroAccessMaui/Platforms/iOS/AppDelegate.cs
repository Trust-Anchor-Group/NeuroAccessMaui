using Firebase.CloudMessaging;
using Foundation;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Intents;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.UI;
using Plugin.Firebase.Core.Platforms.iOS;
using UIKit;
using UserNotifications;


namespace NeuroAccessMaui
{
	[Register("AppDelegate")]
	public class AppDelegate : MauiUIApplicationDelegate
	{

		protected override MauiApp CreateMauiApp()
		{
			MauiApp app = MauiProgram.CreateMauiApp();
#warning Remove this line when the issue with the RadioButton control template is fixed in a future version of MAUI https://github.com/dotnet/maui/issues/19478

			// TODO: This is a temporary workaround to fix the issue with custom RadioButton control templates not responding to taps on IOS
			// https://github.com/dotnet/maui/issues/19478
			RadioButtonTemplateWorkaround();

			return app;
		}

		/// <summary>
		/// Stores a push that iOS hands to the app: any push while the app is in the foreground, and a push without an alert
		/// also while it is in the background.
		/// </summary>
		/// <remarks>
		/// An instance method, because iOS calls the application delegate object. <see cref="MauiUIApplicationDelegate"/>
		/// does not declare this selector, so it is exported here.
		/// </remarks>
		/// <param name="Application">The application.</param>
		/// <param name="UserInfo">The push payload.</param>
		/// <param name="CompletionHandler">Tells iOS when the push has been handled.</param>
		[Export("application:didReceiveRemoteNotification:fetchCompletionHandler:")]
		public void DidReceiveRemoteNotification(UIApplication Application, NSDictionary UserInfo, Action<UIBackgroundFetchResult> CompletionHandler)
		{
			_ = ProcessSilentNotificationAsync(UserInfo, CompletionHandler);
		}

		/// <summary>
		/// Stores a silent data notification and then reports completion to iOS.
		/// </summary>
		/// <remarks>
		/// Storing can wait for app startup when the push launched the app, so iOS is told the work is finished only after
		/// the notification has been stored. The completion handler is called exactly once, also when storing fails.
		/// </remarks>
		/// <param name="userInfo">The push payload.</param>
		/// <param name="completionHandler">The completion handler supplied by iOS.</param>
		/// <returns>A task that completes after the completion handler has been called.</returns>
		private static async Task ProcessSilentNotificationAsync(NSDictionary userInfo, Action<UIBackgroundFetchResult> completionHandler)
		{
			UIBackgroundFetchResult Result = UIBackgroundFetchResult.NewData;
			try
			{
				await NotificationDelegate.ProcessSilentNotificationAsync(userInfo);
			}
			catch (Exception Ex)
			{
				Result = UIBackgroundFetchResult.Failed;
				try
				{
					ServiceRef.LogService.LogException(Ex);
				}
				catch (Exception LoggingError)
				{
					Console.WriteLine(LoggingError);
				}
			}
			finally
			{
				completionHandler(Result);
			}
		}

		/// <summary>
		/// Passes the APNs device token on to Firebase, which needs it to give the app a push token.
		/// </summary>
		/// <remarks>
		/// Info.plist turns off Firebase's own handling of this callback (FirebaseAppDelegateProxyEnabled), so this is the only
		/// way Firebase gets the token. An instance method, because iOS calls the application delegate object.
		/// <see cref="MauiUIApplicationDelegate"/> does not declare this selector, so it is exported here.
		/// </remarks>
		/// <param name="Application">The application.</param>
		/// <param name="DeviceToken">The APNs device token.</param>
		[Export("application:didRegisterForRemoteNotificationsWithDeviceToken:")]
		public void RegisteredForRemoteNotifications(UIApplication Application, NSData DeviceToken)
		{
			try
			{
				Messaging.SharedInstance.ApnsToken = DeviceToken;
			}
			catch (Exception Ex)
			{
				LogException(Ex);
			}
		}

		/// <summary>
		/// Logs why iOS could not register the app for remote notifications, for example a missing push entitlement.
		/// </summary>
		/// <param name="Application">The application.</param>
		/// <param name="Error">The error.</param>
		[Export("application:didFailToRegisterForRemoteNotificationsWithError:")]
		public void FailedToRegisterForRemoteNotifications(UIApplication Application, NSError Error)
		{
			try
			{
				ServiceRef.LogService.LogWarning("Registration for remote notifications failed.",
					new KeyValuePair<string, object?>("error", Error.LocalizedDescription));
			}
			catch (Exception LoggingError)
			{
				Console.WriteLine(LoggingError);
			}
		}

		/// <summary>
		/// Logs an exception, also when logging is not ready yet.
		/// </summary>
		/// <param name="Ex">The exception.</param>
		private static void LogException(Exception Ex)
		{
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
		/// Method is called when an URL with a registered schema is being opened.
		/// </summary>
		/// <param name="app">Application</param>
		/// <param name="url">URL</param>
		/// <param name="options">Options</param>
		/// <returns>If URL is handled.</returns>
		public override bool OpenUrl(UIApplication Application, NSUrl Url, NSDictionary Options)
		{
			if (string.IsNullOrEmpty(Url.AbsoluteString))
				return false;

			try
			{
				// Create a deep link intent.
				AppIntent AppIntent = new()
				{
					Action = Constants.IntentActions.OpenUrl,
					Data = Url.AbsoluteString
				};

				// Retrieve the shared intent service and queue the intent.
				IIntentService IntentService = ServiceRef.IntentService;
				if (ServiceRef.TagProfile.Step == RegistrationStep.GetStarted)
					IntentService.ProcessIntentAsync(AppIntent).ConfigureAwait(false);
				else
					IntentService.QueueIntent(AppIntent);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
			return true;
		}


		// At the time of writing 8/4/2024
		// There is a bug with the MAUI/Mopups library that causes the app to crash because some of the apps lifecycle events are not forwarded properly
		// https://github.com/LuckyDucko/Mopups/issues/95
		// https://github.com/dotnet/maui/issues/20408
		// Might not be needed in future versions of MAUI/Mopups
		// By ensuring we have a KeyWindow when the app is activated or resigns solves this issue.
		public override void OnActivated(UIApplication application)
		{
			EnsureKeyWindow();
			base.OnActivated(application);
		}

		public override void OnResignActivation(UIApplication application)
		{
			EnsureKeyWindow();
			base.OnResignActivation(application);
		}

		private static void EnsureKeyWindow()
		{
			if (GetKeyWindow() is null)
				return;

			UIWindow? Window = null;
			if (UIDevice.CurrentDevice.CheckSystemVersion(13, 0))
			{
				Window = UIApplication.SharedApplication.ConnectedScenes
					 .OfType<UIWindowScene>()
					 .SelectMany(s => s.Windows)
					 .FirstOrDefault();
			}
			else
				Window = UIApplication.SharedApplication.Windows.FirstOrDefault();

			if (Window is null)
				return;
			if (!Window!.IsKeyWindow)
				Window!.MakeKeyWindow();

		}

		/// <summary>
		/// Gets the Key Window for the application.
		/// IOS version specific
		/// </summary>
		internal static UIWindow? GetKeyWindow()
		{
			if (UIDevice.CurrentDevice.CheckSystemVersion(15, 0))
			{
				return UIApplication.SharedApplication.ConnectedScenes
					.OfType<UIWindowScene>()
					.SelectMany(s => s.Windows)
					.FirstOrDefault(w => w.IsKeyWindow);
			}
			else if (UIDevice.CurrentDevice.CheckSystemVersion(13, 0))
				return UIApplication.SharedApplication.Windows.FirstOrDefault(w => w.IsKeyWindow);
			else
				return UIApplication.SharedApplication.KeyWindow;
		}

		private static void RadioButtonTemplateWorkaround()
		{
			Microsoft.Maui.Handlers.RadioButtonHandler.Mapper.AppendToMapping("TemplateWorkaround", (h, v) =>
			{
				if (h.PlatformView.CrossPlatformLayout is RadioButton RadioButton)
				{
					RadioButton.IsEnabled = false;
					RadioButton.ControlTemplate = RadioButton.DefaultTemplate;
					RadioButton.IsEnabled = true;
					RadioButton.ControlTemplate = AppStyles.RadioButtonTemplate;
				}
			});
		}



		/*
		Not needed anymore as we have a new way to handle keyboard events in PlatformSpecific.cs, keeping this until new implementation has been tested
				private void RegisterKeyBoardObserver()
				{
					this.onKeyboardShowObserver ??= UIKeyboard.Notifications.ObserveWillShow((object? Sender, UIKeyboardEventArgs Args) =>
					{
						NSDictionary? UserInfo = Args.Notification.UserInfo;

						if (UserInfo is null)
						{
							return;
						}

						NSValue Result = (NSValue)UserInfo.ObjectForKey(new NSString(UIKeyboard.FrameEndUserInfoKey));
						CGSize keyboardSize = Result.RectangleFValue.Size;

						WeakReferenceMessenger.Default.Send(new KeyboardSizeMessage((float)keyboardSize.Height));
					});

					this.onKeyboardHideObserver ??= UIKeyboard.Notifications.ObserveWillHide((object? Sender, UIKeyboardEventArgs Args) =>
					{
						WeakReferenceMessenger.Default.Send(new KeyboardSizeMessage(0));
					});
				}
		*/
	}
}
