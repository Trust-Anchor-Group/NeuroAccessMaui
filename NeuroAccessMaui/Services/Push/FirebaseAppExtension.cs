

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.LifecycleEvents;
using Plugin.Firebase.CloudMessaging;
#if IOS
using Plugin.Firebase.Core.Platforms.iOS;
using UserNotifications;
#elif ANDROID
using Plugin.Firebase.Core.Platforms.Android;
#endif

namespace NeuroAccessMaui.Services.Push
{
	/// <summary>
	/// Provides extension methods for registering Firebase services in a MAUI application.
	/// </summary>
	public static class FirebaseAppExtension
	{
		/// <summary>
		/// Registers the Firebase services with the MAUI application's lifecycle events.
		/// </summary>
		/// <param name="Builder">The <see cref="MauiAppBuilder"/> used to configure the application.</param>
		/// <returns>The updated <see cref="MauiAppBuilder"/> with Firebase services configured.</returns>
		/// <remarks>
		/// This method conditionally configures Firebase initialization based on the target platform.
		/// For iOS, it initializes Firebase and the Firebase Cloud Messaging service when the app is about to finish launching.
		/// For Android, it initializes Firebase during the OnCreate lifecycle event.
		/// </remarks>
		public static MauiAppBuilder RegisterFirebaseServices(this MauiAppBuilder Builder)
		{
			Builder.ConfigureLifecycleEvents(events =>
			{
#if IOS
				events.AddiOS(iOS => iOS.WillFinishLaunching((_, _) =>
				{
					try
					{
						CrossFirebase.Initialize();

						// Makes Firebase tell the app about new tokens, and registers the app for remote notifications at every
						// launch, as Apple asks. iOS then gives the app delegate the APNs token, which passes it on to Firebase.
						FirebaseCloudMessagingImplementation.Initialize(false);
					}
					catch (Exception)
					{ //ignore if firebasefile does not exist
					}

					// Set after Firebase, which makes itself the delegate, so the app handles the notifications. Taps on the
					// app's own local notifications need it also when Firebase is not set up.
					UNUserNotificationCenter.Current.Delegate = new NotificationDelegate();
					return false;
				}));
#elif ANDROID
				events.AddAndroid(android => android.OnCreate((activity, _) =>
					{
						CrossFirebase.Initialize(activity, () => Platform.CurrentActivity!);
					}
					));
#endif
			});

			Builder.Services.AddSingleton(_ => CrossFirebaseCloudMessaging.Current);

			return Builder;
		}
	}
}
