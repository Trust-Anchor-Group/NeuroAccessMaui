using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Nfc;
using Android.Nfc.Tech;
using Android.OS;
using AndroidX.Core.View;
using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using NeuroAccess.Nfc;
using NeuroAccessMaui.AndroidPlatform.Nfc;
using NeuroAccessMaui.Platforms.Android;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Intents;
using NeuroAccessMaui.Services.Nfc;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Push;
using NeuroAccessMaui.Services.Theme;
using Plugin.Firebase.CloudMessaging;

namespace NeuroAccessMaui
{
#if !STORYBOOK_REFERENCE
	[Activity(Exported = true, Theme = "@style/Maui.SplashTheme", MainLauncher = true, Name = "com.tag.NeuroAccess.MainActivity",
		ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.Locale,
		ScreenOrientation = ScreenOrientation.Portrait, LaunchMode = LaunchMode.SingleTop)]
	[IntentFilter(
		[
			NfcAdapter.ActionNdefDiscovered],
			Categories = [Intent.CategoryDefault], DataMimeType = "*/*")
		]
	[IntentFilter(
		[
			Intent.ActionView
		],
		Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
		DataSchemes = ["iotid", "iotdisco", "iotsc", "tagsign", "obinfo", "edaler", "nfeat", "xmpp", "aes256", "neuroaccess"])]
	[IntentFilter(
		[
			nameof(NotificationAction.OpenChat),
			nameof(NotificationAction.OpenProfile),
			nameof(NotificationAction.OpenIdentity),
			nameof(NotificationAction.OpenPresenceRequest),
			nameof(NotificationAction.OpenSettings)
		],
		Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable])]
#endif
	public class MainActivity : MauiAppCompatActivity
	{
		private static NfcAdapter? nfcAdapter = null;

		private void CreateNotificationChannelsIfNeeded()
		{
			if (Build.VERSION.SdkInt >= BuildVersionCodes.O && OperatingSystem.IsAndroidVersionAtLeast(26))
				this.CreateNotificationChannels();
		}

		[SupportedOSPlatform("android26.0")]
		private void CreateNotificationChannels()
		{
			NotificationChannel MessagesChannel = new("Messages", "Instant Messages", NotificationImportance.High)
			{
				Description = "Channel for incoming Instant Message notifications"
			};

			NotificationChannel PetitionsChannel = new("Petitions", "Petitions sent by other users", NotificationImportance.High)
			{
				Description = "Channel for incoming Contract or Identity Peititions, such as Review or Signature Requests"
			};

			NotificationChannel IdentitiesChannel = new("Identities", "Identity events", NotificationImportance.High)
			{
				Description = "Channel for events relating to the digital identity"
			};

			NotificationChannel ContractsChannel = new("Contracts", "Contract events", NotificationImportance.High)
			{
				Description = "Channel for events relating to smart contracts"
			};

			NotificationChannel EDalerChannel = new("eDaler", "eDaler events", NotificationImportance.High)
			{
				Description = "Channel for events relating to the eDaler wallet balance"
			};

			NotificationChannel TokensChannel = new("Tokens", "Token events", NotificationImportance.High)
			{
				Description = "Channel for events relating to Neuro-Feature tokens"
			};

			NotificationManager? NotificationManager = this.GetSystemService(NotificationService) as NotificationManager;
			NotificationManager?.CreateNotificationChannels(new List<NotificationChannel>()
			{
				MessagesChannel, PetitionsChannel, IdentitiesChannel, ContractsChannel, EDalerChannel, TokensChannel
			});
			FirebaseCloudMessagingImplementation.ChannelId = "Messages"; // Default channel if not specified.

		}

		protected override async void OnCreate(Bundle? savedInstanceState)
		{
			try
			{
				base.OnCreate(savedInstanceState);

				// Screenshots are blocked from the first frame when the setting says so, the picture in recent apps included.
				PlatformSpecific.ApplyScreenProtection(this);

				this.CreateNotificationChannelsIfNeeded();
				nfcAdapter = NfcAdapter.GetDefaultAdapter(this);
			}
			catch (Exception ex)
			{
				StringBuilder msg = new();

				msg.AppendLine("An error occurred in the Android MainActivity.OnCreate method.");
				msg.AppendLine("Exception message:");
				msg.Append(ex.Message);
				msg.AppendLine("\n\n");
				msg.AppendLine("```");
				msg.AppendLine(ex.StackTrace);
				msg.AppendLine("```");

				await App.SendAlertAsync(msg.ToString(), "text/plain");
			}

			this.ConfigureWindow();
			this.AttachKeyboardInsets();

			// Intent handling can wait for local storage to become ready, so it runs only after the window is configured.
			await this.HandleIntent(this.Intent);
		}

		private void ConfigureWindow()
		{
			App.Current?.On<Microsoft.Maui.Controls.PlatformConfiguration.Android>().UseWindowSoftInputModeAdjust(WindowSoftInputModeAdjust.Resize);
			if (this.Window is null)
				return;
			WindowCompat.SetDecorFitsSystemWindows(this.Window, false);
			if (OperatingSystem.IsAndroidVersionAtLeast(23) && !OperatingSystem.IsAndroidVersionAtLeast(35))
			{
				// Optionally, set transparent nav/status bars
				this.Window.SetStatusBarColor(Android.Graphics.Color.Transparent);
				this.Window.SetNavigationBarColor(Android.Graphics.Color.Transparent);
			}

			// The icons in the bars match the colours shown from the first frame. The theme service sets them again whenever
			// the theme changes and whenever the app returns to the foreground.
			SystemBars.Apply();
		}

		private void AttachKeyboardInsets()
		{
			try
			{
				if (ServiceRef.PlatformSpecific is PlatformSpecific AndroidPlatformSpecific)
					AndroidPlatformSpecific.AttachKeyboardInsets(this);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		protected override void OnResume()
		{
			base.OnResume();
			PlatformSpecific.ApplyScreenProtection(this);
			this.AttachKeyboardInsets();

			if (nfcAdapter is not null)
			{
				Intent Intent = new Intent(this, this.GetType()).AddFlags(ActivityFlags.SingleTop);

				PendingIntentFlags Flags = PendingIntentFlags.UpdateCurrent;
				if (OperatingSystem.IsAndroidVersionAtLeast(31))
				{
					Flags |= PendingIntentFlags.Mutable;
				}

				PendingIntent? PendingIntent = Android.App.PendingIntent.GetActivity(this, 0, Intent, Flags);
				nfcAdapter.EnableForegroundDispatch(this, PendingIntent, null, null);
			}

			this.RemoveAllNotifications();
		}

		protected override void OnPause()
		{
			base.OnPause();
			nfcAdapter?.DisableForegroundDispatch(this);
		}

		protected override async void OnNewIntent(Intent? Intent)
		{
			base.OnNewIntent(Intent);
			await this.HandleIntent(Intent, false);
		}

		private async Task HandleIntent(Intent? intent, bool Defer = true)
		{
			if (intent is null)
				return;
			try
			{
				AppIntent? AppIntent = null;

				// Retrieve the shared intent service.
				IIntentService IntentService = ServiceRef.Provider.GetRequiredService<IIntentService>();

				// A tap on a notification, one the app showed or one Android showed for a push.
				if (await HandleNotificationTapAsync(intent))
					return;

				// Handle deep link URL intent.
				if (intent.Action == Intent.ActionView)
				{
					string? Url = intent.Data?.ToString();
					if (!string.IsNullOrEmpty(Url))
					{
						AppIntent = new AppIntent
						{
							Action = Constants.IntentActions.OpenUrl,
							Data = Url
						};
					}
				}
				// Handle NFC intents.
				else if (intent.Action == NfcAdapter.ActionTagDiscovered ||
					intent.Action == NfcAdapter.ActionNdefDiscovered ||
					intent.Action == NfcAdapter.ActionTechDiscovered)
				{
					Tag? Tag = null;
					if (OperatingSystem.IsAndroidVersionAtLeast(33))
						Tag = intent.GetParcelableExtra(NfcAdapter.ExtraTag, Java.Lang.Class.FromType(typeof(Tag))) as Tag;
					else
						Tag = intent.GetParcelableExtra(NfcAdapter.ExtraTag) as Tag;
					if (Tag is null)
						return;

					byte[]? Id = Tag.GetId();
					if (Id is null)
						return;

					string[]? TechList = Tag.GetTechList();
					if (TechList is null)
						return;

					List<INfcInterface> Interfaces = [];

					foreach (string Tech in TechList)
					{
						switch (Tech)
						{
							case "android.nfc.tech.IsoDep":
								IsoDep? IsoDep = IsoDep.Get(Tag);
								if (IsoDep is not null)
									Interfaces.Add(new IsoDepInterface(Tag, IsoDep));
								break;

							case "android.nfc.tech.MifareClassic":
								MifareClassic? MifareClassic = MifareClassic.Get(Tag);
								if (MifareClassic is not null)
									Interfaces.Add(new MifareClassicInterface(Tag, MifareClassic));
								break;

							case "android.nfc.tech.MifareUltralight":
								MifareUltralight? MifareUltralight = MifareUltralight.Get(Tag);
								if (MifareUltralight is not null)
									Interfaces.Add(new MifareUltralightInterface(Tag, MifareUltralight));
								break;

							case "android.nfc.tech.Ndef":
								Ndef? Ndef = Ndef.Get(Tag);
								if (Ndef is not null)
									Interfaces.Add(new NdefInterface(Tag, Ndef));
								break;

							case "android.nfc.tech.NdefFormatable":
								NdefFormatable? NdefFormatable = NdefFormatable.Get(Tag);
								if (NdefFormatable is not null)
									Interfaces.Add(new NdefFormatableInterface(Tag, NdefFormatable));
								break;

							case "android.nfc.tech.NfcA":
								NfcA? NfcA = NfcA.Get(Tag);
								if (NfcA is not null)
									Interfaces.Add(new NfcAInterface(Tag, NfcA));
								break;

							case "android.nfc.tech.NfcB":
								NfcB? NfcB = NfcB.Get(Tag);
								if (NfcB is not null)
									Interfaces.Add(new NfcBInterface(Tag, NfcB));
								break;

							case "android.nfc.tech.NfcBarcode":
								NfcBarcode? NfcBarcode = NfcBarcode.Get(Tag);
								if (NfcBarcode is not null)
									Interfaces.Add(new NfcBarcodeInterface(Tag, NfcBarcode));
								break;

							case "android.nfc.tech.NfcF":
								NfcF? NfcF = NfcF.Get(Tag);
								if (NfcF is not null)
									Interfaces.Add(new NfcFInterface(Tag, NfcF));
								break;

							case "android.nfc.tech.NfcV":
								NfcV? NfcV = NfcV.Get(Tag);
								if (NfcV is not null)
									Interfaces.Add(new NfcVInterface(Tag, NfcV));
								break;
						}
					}

					// Create a shared NfcTag instance with the extracted data.
					NfcTag NfcTag = new(Id, [.. Interfaces]);
					AppIntent = new()
					{
						Action = Constants.IntentActions.NfcTagDiscovered,
						Payload = NfcTag
					};
				}

				if (AppIntent is null)
					return;

				if (Defer)
					IntentService.QueueIntent(AppIntent);
				else
					await IntentService.ProcessIntentAsync(AppIntent);

			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			return;
		}

		/// <summary>
		/// Stores and opens a tapped notification, if the intent is a tap on one.
		/// </summary>
		/// <remarks>
		/// A notification the app showed carries itself, serialized, in the <c>notificationIntent</c> extra. A notification
		/// Android showed for a push, while the app was closed or in the background, carries the push's data as extras, but not
		/// its text, which the rules therefore also put in the data. Its action is the launcher's, or the rule's navigation
		/// target, such as <see cref="NotificationAction.OpenIdentity"/>. Either is stored without being shown again. An intent
		/// Android delivers again, because the app was opened from the recent apps, is not handled again.
		/// </remarks>
		/// <param name="Intent">The intent that opened the activity.</param>
		/// <returns>If the intent was a tap on a notification.</returns>
		private static async Task<bool> HandleNotificationTapAsync(Intent Intent)
		{
			Bundle? Extras = Intent.Extras;
			if (Extras is null)
				return false;

			string? Serialized = Extras.GetString("notificationIntent");
			Dictionary<string, string> PushData = string.IsNullOrEmpty(Serialized) ? ReadPushData(Extras) : [];
			if (string.IsNullOrEmpty(Serialized) && !PushNotificationParser.HasPushData(PushData))
				return false;

			if ((Intent.Flags & ActivityFlags.LaunchedFromHistory) != 0)
				return true;

			try
			{
				NotificationIntent? Tapped;
				string Raw;

				if (!string.IsNullOrEmpty(Serialized))
				{
					Tapped = JsonSerializer.Deserialize<NotificationIntent>(Serialized);
					Raw = Serialized;
				}
				else
				{
					Tapped = PushNotificationParser.Parse(PushData, null, null, NotificationPresentation.StoreOnly);
					Tapped.Channel ??= Constants.PushChannels.Messages;
					Raw = JsonSerializer.Serialize(PushData);

					// The same rules apply as to a push that comes while the app runs.
					if (!await MessagingService.PrepareIdentityPushAsync(Tapped, PushData))
						return true;
				}

				if (Tapped is null)
					return true;

				Tapped.Presentation = NotificationPresentation.StoreOnly;
				await OpenTappedNotificationAsync(Tapped, Raw);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return true;
		}

		/// <summary>
		/// Reads the text extras of an intent, leaving out those that Firebase and Android add.
		/// </summary>
		/// <param name="Extras">The intent's extras.</param>
		/// <returns>The extras, by key.</returns>
		private static Dictionary<string, string> ReadPushData(Bundle Extras)
		{
			Dictionary<string, string> Data = [];
			ICollection<string>? Keys = Extras.KeySet();
			if (Keys is null)
				return Data;

			foreach (string Key in Keys)
			{
				if (PushNotificationParser.IsPlatformKey(Key))
					continue;

				string? Value = Extras.GetString(Key);
				if (Value is not null)
					Data[Key] = Value;
			}

			return Data;
		}

		/// <summary>
		/// Stores a tapped notification and opens it.
		/// </summary>
		/// <remarks>
		/// A notification merged into a stored one of the same event keeps the stored one's ID, so the event is opened by its
		/// channel, action and correlation ID. A notification without a correlation ID is never merged, and is opened by its
		/// own ID.
		/// </remarks>
		/// <param name="Tapped">The tapped notification.</param>
		/// <param name="Raw">The payload it came with.</param>
		private static async Task OpenTappedNotificationAsync(NotificationIntent Tapped, string Raw)
		{
			INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			await NotificationService.AddAsync(Tapped, NotificationSource.Push, Raw, CancellationToken.None);

			if (!await NotificationService.OpenEventAsync(Tapped.Channel, Tapped.Action, Tapped.CorrelationId, Tapped.EntityId,
				CancellationToken.None))
			{
				await NotificationService.OpenAsync(Tapped.ComputeId(NotificationSource.Push), CancellationToken.None);
			}
		}


		private void RemoveAllNotifications()
		{
			NotificationManager? Manager = (NotificationManager?)this.GetSystemService(NotificationService);
			Manager?.CancelAll();
		}
	}
}
