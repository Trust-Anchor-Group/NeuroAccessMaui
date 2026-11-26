using System;
using System.Text;
using _Microsoft.Android.Resource.Designer;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
//using Android.Gms.Extensions;
using Android.Graphics;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Views.InputMethods;
using AndroidX.Biometric;
using AndroidX.Core.App;
using AndroidX.Core.Graphics;
using AndroidX.Core.View;
using AndroidX.Fragment.App;
using AndroidX.Lifecycle;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Maui.Devices;

//using Firebase.Messaging;	// TODO: Firebase
using Java.Util.Concurrent;
using NeuroAccessMaui.AndroidPlatform.Security;
using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.Services.Push;
using Plugin.Firebase.CloudMessaging;
using Waher.Events;
using Waher.Networking.XMPP.Push;
using Application = Android.App.Application;
using FileProvider = AndroidX.Core.Content.FileProvider;
using Resource = Android.Resource;
using System.Globalization;

namespace NeuroAccessMaui.Services
{
	/// <summary>
	/// Android implementation of platform-specific features.
	/// </summary>
	public class PlatformSpecific : IPlatformSpecific
	{
		private bool isDisposed;
		private readonly SemaphoreSlim deviceIdSemaphore = new SemaphoreSlim(1, 1);
		private string? deviceId;

		/// <summary>
		/// Android implementation of platform-specific features.
		/// </summary>
		/// <remarks>
		/// Keyboard insets are attached by <see cref="MainActivity"/> through <see cref="AttachKeyboardInsets"/> once its
		/// window exists, so constructing this service never touches views and never polls for an Activity. That also keeps
		/// processes started only for a push message free of polling.
		/// </remarks>
		public PlatformSpecific()
		{
		}

		/// <summary>
		/// <see cref="IDisposable.Dispose"/>
		/// </summary>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// <see cref="IDisposable.Dispose"/>
		/// </summary>
		protected virtual void Dispose(bool Disposing)
		{
			if (this.isDisposed)
				return;

			if (Disposing)
			{
				this.DetachInsetsListener();
				this.rootView = null;
			}

			this.isDisposed = true;
		}

		/// <summary>
		/// The key under which the user's choice of blocking screenshots and screen recording is kept on the phone.
		/// </summary>
		private const string screenProtectionKey = "screen_protection_enabled";

		/// <summary>
		/// If screenshots and screen recording of the app are blocked. A new install starts with them blocked; after that the
		/// app starts with the user's last choice. The automation build never blocks them, since the UI tests capture its
		/// screens. The main activity applies the value to its window when it is created and each time it comes back, so it
		/// holds from the first frame.
		/// </summary>
#if UI_AUTOMATION
		private static bool screenProtected = false;
#else
		private static bool screenProtected = ReadScreenProtection();

		/// <summary>
		/// Reads the user's last choice of blocking screenshots and screen recording. Blocked when no choice is kept yet, or it
		/// can't be read.
		/// </summary>
		/// <returns>If screenshots and screen recording are blocked.</returns>
		private static bool ReadScreenProtection()
		{
			try
			{
				return Preferences.Get(screenProtectionKey, true);
			}
			catch (Exception Ex)
			{
				Log.Exception(Ex);
				return true;
			}
		}
#endif

		/// <summary>
		/// Keeps the user's choice of blocking screenshots and screen recording, so the app starts with it next time.
		/// </summary>
		/// <param name="Enabled">If screenshots and screen recording are blocked.</param>
		private static void SaveScreenProtection(bool Enabled)
		{
			try
			{
				Preferences.Set(screenProtectionKey, Enabled);
			}
			catch (Exception Ex)
			{
				Log.Exception(Ex);
			}
		}

		/// <summary>
		/// If screen capture prohibition is supported
		/// </summary>
		public bool CanProhibitScreenCapture => true;

		/// <summary>
		/// If screen capture is prohibited or not. The user's choice is kept on the phone and holds until they change it, also
		/// after the app restarts. Each change is sent as a
		/// <see cref="NeuroAccessMaui.UI.Pages.Main.Settings.ScreenProtectionChangedMessage"/>, so pages that show the setting
		/// read it again.
		/// </summary>
		public bool ProhibitScreenCapture
		{
			get => screenProtected;
			set
			{
				try
				{
					bool Changed = screenProtected != value;
					if (Changed)
					{
						this.SetScreenSecurityProtection(value);
						screenProtected = value;
						SaveScreenProtection(value);
					}

					if (Changed)
						WeakReferenceMessenger.Default.Send(new NeuroAccessMaui.UI.Pages.Main.Settings.ScreenProtectionChangedMessage(value));
				}
				catch (Exception Ex)
				{
					Log.Exception(Ex);
				}
			}
		}

		/// <summary>
		/// Applies whether screenshots and screen recording are blocked to an activity's window, and to its picture in the list
		/// of recent apps where the system allows it. The main activity calls it when it is created and each time it comes
		/// back, so the setting holds from the first frame.
		/// </summary>
		/// <param name="Activity">The activity. Call on the main thread.</param>
		public static void ApplyScreenProtection(Activity Activity)
		{
			ApplyScreenProtection(Activity, screenProtected);
		}

		/// <summary>
		/// Blocks or allows screenshots and screen recording of the current activity's window. Runs on the main thread.
		/// </summary>
		/// <param name="Enabled">If screenshots and screen recording are blocked.</param>
		private void SetScreenSecurityProtection(bool Enabled)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				Activity? Activity = Platform.CurrentActivity;

				if (Activity is not null)
					ApplyScreenProtection(Activity, Enabled);
			});
		}

		/// <summary>
		/// Blocks or allows screenshots and screen recording of an activity's window, and its picture in the list of recent
		/// apps from Android 13.
		/// </summary>
		/// <param name="Activity">The activity. Call on the main thread.</param>
		/// <param name="Enabled">If screenshots and screen recording are blocked.</param>
		private static void ApplyScreenProtection(Activity Activity, bool Enabled)
		{
			try
			{
				if (OperatingSystem.IsAndroidVersionAtLeast(33))
					Activity.SetRecentsScreenshotEnabled(!Enabled);

				if (Enabled)
					Activity.Window?.SetFlags(WindowManagerFlags.Secure, WindowManagerFlags.Secure);
				else
					Activity.Window?.ClearFlags(WindowManagerFlags.Secure);
			}
			catch (Exception Ex)
			{
				Log.Exception(Ex);
			}
		}

		/// <summary>
		/// Gets a value indicating whether animations are turned off in the device settings, either through
		/// "Remove animations" or by setting the animator duration scale to zero.
		/// </summary>
		public bool IsReduceMotionEnabled
		{
			get
			{
				try
				{
					ContentResolver? Resolver = Application.Context.ContentResolver;
					if (Resolver is null)
						return false;

					float AnimatorScale = global::Android.Provider.Settings.Global.GetFloat(
						Resolver,
						global::Android.Provider.Settings.Global.AnimatorDurationScale,
						1f);

					return AnimatorScale <= 0f;
				}
				catch (Exception Ex)
				{
					Log.Exception(Ex);
					return false;
				}
			}
		}

		/// <summary>
		/// Loads or persists the device identifier before cryptographic startup.
		/// </summary>
		/// <returns>A task that completes when the persisted identifier is available.</returns>
		/// <exception cref="InvalidOperationException">The identifier is missing while database files exist.</exception>
		/// <remarks>Storage and filesystem failures propagate without publishing a replacement identifier.</remarks>
		public async Task InitializeDeviceIdAsync()
		{
			await this.deviceIdSemaphore.WaitAsync().ConfigureAwait(false);
			try
			{
				if (this.deviceId is not null)
					return;

				string? DeviceId = await SecureStorage.GetAsync("DeviceIdentifier").ConfigureAwait(false);

				if (!string.IsNullOrEmpty(DeviceId))
				{
					this.deviceId = DeviceId;
					return;
				}

				if (ServiceRef.StorageService.HasExistingData())
					throw new InvalidOperationException("The device identifier is missing while local database files exist.");

				string? AndroidId = Android.Provider.Settings.Secure.GetString(
					Android.App.Application.Context.ContentResolver,
					Android.Provider.Settings.Secure.AndroidId);

				if (string.IsNullOrEmpty(AndroidId) || AndroidId == "9774d56d682e549c")
				{
					AndroidId = Guid.NewGuid().ToString();
				}
				await SecureStorage.SetAsync("DeviceIdentifier", AndroidId).ConfigureAwait(false);
				this.deviceId = AndroidId;
			}
			finally
			{
				this.deviceIdSemaphore.Release();
			}
		}

		/// <summary>
		/// Gets the persisted device identifier after initialization succeeds.
		/// </summary>
		/// <returns>The cached device identifier.</returns>
		/// <exception cref="InvalidOperationException">Initialization has not succeeded.</exception>
		public string? GetDeviceId() => this.deviceId
			?? throw new InvalidOperationException("The device identifier has not been initialized.");

		/// <summary>
		/// Closes the application
		/// </summary>
		public Task CloseApplication()
		{
			Activity? Activity = Platform.CurrentActivity;
			Activity?.FinishAffinity();

			Java.Lang.JavaSystem.Exit(0);

			return Task.CompletedTask;
		}

		/// <summary>
		/// Shares an image in PNG format.
		/// </summary>
		/// <param name="PngFile">Binary representation (PNG format) of image.</param>
		/// <param name="Message">Message to send with image.</param>
		/// <param name="Title">Title for operation.</param>
		/// <param name="FileName">Filename of image file.</param>
		public void ShareImage(byte[] PngFile, string Message, string Title, string FileName)
		{
			Context Context = Android.App.Application.Context;
			Java.IO.File? ExternalFilesDir = Context.GetExternalFilesDir("");

			if (ExternalFilesDir is null)
				return;

			if (!Directory.Exists(ExternalFilesDir.Path))
				Directory.CreateDirectory(ExternalFilesDir.Path);

			Java.IO.File FileDir = new(ExternalFilesDir.AbsolutePath + (Java.IO.File.Separator + FileName));

			File.WriteAllBytes(FileDir.Path, PngFile);

			Intent Intent = new(Intent.ActionSend);
			Intent.PutExtra(Intent.ExtraText, Message);
			Intent.SetType(Constants.MimeTypes.Png);

			Intent.AddFlags(ActivityFlags.GrantReadUriPermission);
			Intent.AddFlags(ActivityFlags.GrantWriteUriPermission);
			Intent.PutExtra(Intent.ExtraStream, FileProvider.GetUriForFile(Context, Context.PackageName + ".fileprovider", FileDir));

			Intent? MyIntent = Intent.CreateChooser(Intent, Title);

			if (MyIntent is not null)
			{
				MyIntent.AddFlags(ActivityFlags.NewTask);
				Context.StartActivity(MyIntent);
			}
		}

		/*
				/// <summary>
				/// Make a blurred screenshot
				/// TODO: Just make a screen shot. Use the portable CV library to blur it.
				/// </summary>
				public Task<byte[]> CaptureScreen(int blurRadius)
				{
					blurRadius = Math.Min(25, Math.Max(blurRadius, 0));

					Activity? Activity = Platform.CurrentActivity;
					Android.Views.View? RootView = Activity?.Window?.DecorView.RootView;

					if (RootView is null)
						return Task.FromResult<byte[]>([]);

					using Bitmap Screenshot = Bitmap.CreateBitmap(RootView.Width, RootView.Height, Bitmap.Config.Argb8888!);
					Canvas Canvas = new(Screenshot);
					RootView.Draw(Canvas);

					Bitmap? Blurred = null;

					if (Activity is not null && (int)Android.OS.Build.VERSION.SdkInt >= 17)
						Blurred = ToBlurred(Screenshot, Activity, blurRadius);
					else
						Blurred = ToLegacyBlurred(Screenshot, blurRadius);

					MemoryStream Stream = new();
					Blurred.Compress(Bitmap.CompressFormat.Jpeg!, 80, Stream);
					Stream.Seek(0, SeekOrigin.Begin);

					return Task.FromResult(Stream.ToArray());
				}

				private static Bitmap ToBlurred(Bitmap originalBitmap, Activity? Activity, int radius)
				{
					// Create another bitmap that will hold the results of the filter.
					Bitmap BlurredBitmap = Bitmap.CreateBitmap(originalBitmap);
					RenderScript? RenderScript = RenderScript.Create(Activity);

					// Load up an instance of the specific script that we want to use.
					// An Element is similar to a C type. The second parameter, Element.U8_4,
					// tells the Allocation is made up of 4 fields of 8 unsigned bits.
					ScriptIntrinsicBlur? Script = ScriptIntrinsicBlur.Create(RenderScript, Android.Renderscripts.Element.U8_4(RenderScript));

					// Create an Allocation for the kernel inputs.
					Allocation? Input = Allocation.CreateFromBitmap(RenderScript, originalBitmap, Allocation.MipmapControl.MipmapFull,
						AllocationUsage.Script);

					// Assign the input Allocation to the script.
					Script?.SetInput(Input);

					// Set the blur radius
					Script?.SetRadius(radius);

					// Finally we need to create an output allocation to hold the output of the Renderscript.
					Allocation? Output = Allocation.CreateTyped(RenderScript, Input?.Type);

					// Next, run the script. This will run the script over each Element in the Allocation, and copy it's
					// output to the allocation we just created for this purpose.
					Script?.ForEach(Output);

					// Copy the output to the blurred bitmap
					Output?.CopyTo(BlurredBitmap);

					// Cleanup.
					Output?.Destroy();
					Input?.Destroy();
					Script?.Destroy();
					RenderScript?.Destroy();

					return BlurredBitmap;
				}

				// Source: http://incubator.quasimondo.com/processing/superfast_blur.php
				public static Bitmap ToLegacyBlurred(Bitmap source, int radius)
				{
					Bitmap.Config? Config = source.GetConfig();
					Config ??= Bitmap.Config.Argb8888;    // This will support transparency

					Bitmap? Img = source.Copy(Config!, true);

					int w = Img!.Width;
					int h = Img.Height;
					int wm = w - 1;
					int Hm = h - 1;
					int wh = w * h;
					int Div = radius + radius + 1;
					int[] r = new int[wh];
					int[] g = new int[wh];
					int[] b = new int[wh];
					int Rsum, Gsum, Bsum, x, y, i, P, P1, P2, yp, yi, yw;
					int[] Vmin = new int[Math.Max(w, h)];
					int[] Vmax = new int[Math.Max(w, h)];
					int[] Pix = new int[w * h];

					Img.GetPixels(Pix, 0, w, 0, 0, w, h);

					int[] Dv = new int[256 * Div];
					for (i = 0; i < 256 * Div; i++)
						Dv[i] = (i / Div);

					yw = yi = 0;

					for (y = 0; y < h; y++)
					{
						Rsum = Gsum = Bsum = 0;
						for (i = -radius; i <= radius; i++)
						{
							P = Pix[yi + Math.Min(wm, Math.Max(i, 0))];
							Rsum += (P & 0xff0000) >> 16;
							Gsum += (P & 0x00ff00) >> 8;
							Bsum += P & 0x0000ff;
						}
						for (x = 0; x < w; x++)
						{

							r[yi] = Dv[Rsum];
							g[yi] = Dv[Gsum];
							b[yi] = Dv[Bsum];

							if (y == 0)
							{
								Vmin[x] = Math.Min(x + radius + 1, wm);
								Vmax[x] = Math.Max(x - radius, 0);
							}

							P1 = Pix[yw + Vmin[x]];
							P2 = Pix[yw + Vmax[x]];

							Rsum += ((P1 & 0xff0000) - (P2 & 0xff0000)) >> 16;
							Gsum += ((P1 & 0x00ff00) - (P2 & 0x00ff00)) >> 8;
							Bsum += (P1 & 0x0000ff) - (P2 & 0x0000ff);
							yi++;
						}
						yw += w;
					}

					for (x = 0; x < w; x++)
					{
						Rsum = Gsum = Bsum = 0;
						yp = -radius * w;
						for (i = -radius; i <= radius; i++)
						{
							yi = Math.Max(0, yp) + x;
							Rsum += r[yi];
							Gsum += g[yi];
							Bsum += b[yi];
							yp += w;
						}
						yi = x;
						for (y = 0; y < h; y++)
						{
							// Preserve alpha channel: ( 0xff000000 & pix[yi] )
							int rgb = (Dv[Rsum] << 16) | (Dv[Gsum] << 8) | Dv[Bsum];
							Pix[yi] = ((int)(0xff000000 & Pix[yi]) | rgb);
							if (x == 0)
							{
								Vmin[y] = Math.Min(y + radius + 1, Hm) * w;
								Vmax[y] = Math.Max(y - radius, 0) * w;
							}
							P1 = x + Vmin[y];
							P2 = x + Vmax[y];

							Rsum += r[P1] - r[P2];
							Gsum += g[P1] - g[P2];
							Bsum += b[P1] - b[P2];

							yi += w;
						}
					}

					Img.SetPixels(Pix, 0, w, 0, 0, w, h);
					return Img;
				}
		*/

		/// <summary>
		/// If the device supports authenticating the user using fingerprints.
		/// </summary>
		public bool SupportsFingerprintAuthentication => CanAuthenticate(BiometricManager.Authenticators.BiometricWeak);

		/// <summary>
		/// If the device can authenticate the user with a strong (class 3) biometric that is set up now. The device PIN, pattern
		/// or password does not count.
		/// </summary>
		public bool SupportsStrongBiometricAuthentication => CanAuthenticate(BiometricManager.Authenticators.BiometricStrong);

		/// <inheritdoc/>
		public bool HasStrongBiometricHardware
		{
			get
			{
				try
				{
					if (!OperatingSystem.IsAndroidVersionAtLeast(23))
						return false;

					int Result = BiometricManager.From(Android.App.Application.Context).CanAuthenticate(BiometricManager.Authenticators.BiometricStrong);

					return Result == BiometricManager.BiometricSuccess || Result == BiometricManager.BiometricErrorNoneEnrolled;
				}
				catch (Exception)
				{
					return false;
				}
			}
		}

		/// <summary>
		/// If the app may use biometrics, and the device has biometrics of a class set up now.
		/// </summary>
		/// <param name="Authenticators">The class, such as <see cref="BiometricManager.Authenticators.BiometricStrong"/>.</param>
		/// <returns>If the user can be authenticated with that class.</returns>
		private static bool CanAuthenticate(int Authenticators)
		{
			try
			{
				if (!OperatingSystem.IsAndroidVersionAtLeast(23))
					return false;

				Context Context = Android.App.Application.Context;

				// For Android 28 and later, check for UseBiometric; for earlier versions, check for UseFingerprint.
				if (OperatingSystem.IsAndroidVersionAtLeast(28)) // API 28+
				{
					if (Context.CheckCallingOrSelfPermission(Manifest.Permission.UseBiometric) != Permission.Granted)
						return false;
				}
				else
				{
					if (Context.CheckCallingOrSelfPermission(Manifest.Permission.UseFingerprint) != Permission.Granted)
						return false;
				}

				BiometricManager Manager = BiometricManager.From(Context);
				return Manager.CanAuthenticate(Authenticators) == BiometricManager.BiometricSuccess;
			}
			catch (Exception)
			{
				return false;
			}
		}

		/// <summary>
		/// Gets the biometric method supported by the device.
		/// Currently on android, you cannot determine if the device will use fingerprint or face recognition.
		/// Unknown is returned if the device supports biometric authentication, but the method is unknown.
		/// </summary>
		/// <returns>The BiometricMethod which is preferred/supported on this device. Never throws: an error gives
		/// <see cref="BiometricMethod.None"/>.</returns>
		public BiometricMethod GetBiometricMethod()
		{
			try
			{
				// Biometric authentication requires at least API level 23.
				if (!OperatingSystem.IsAndroidVersionAtLeast(23))
					return BiometricMethod.None;

				Context Context = Android.App.Application.Context;

				if (OperatingSystem.IsAndroidVersionAtLeast(28)) // API 28+
				{
					// Check for the UseBiometric permission (only available on API 28+)
					if (Context.CheckCallingOrSelfPermission(Manifest.Permission.UseBiometric) != Permission.Granted)
					{
						return BiometricMethod.None;
					}
				}
				else // For API levels 23 through 27
				{
					// Check for the UseFingerprint permission, which is available on earlier versions.
					if (Context.CheckCallingOrSelfPermission(Manifest.Permission.UseFingerprint) != Permission.Granted)
					{
						return BiometricMethod.None;
					}
				}

				BiometricManager Manager = BiometricManager.From(Context);
				const int Level = BiometricManager.Authenticators.BiometricWeak;
				return Manager.CanAuthenticate(Level) == BiometricManager.BiometricSuccess
						 ? BiometricMethod.Unknown
						 : BiometricMethod.None;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return BiometricMethod.None;
			}
		}

		/// <summary>
		/// Authenticates the user using the fingerprint sensor.
		/// </summary>
		/// <param name="Title">Title of authentication dialog.</param>
		/// <param name="Subtitle">Optional Subtitle.</param>
		/// <param name="Description">Description texst to display to user in authentication dialog.</param>
		/// <param name="Cancel">Label for Cancel button.</param>
		/// <param name="CancellationToken">Optional cancellation token, to cancel process.</param>
		/// <returns>If the user has been successfully authenticated.</returns>
		public Task<bool> AuthenticateUserFingerprint(string Title, string? Subtitle, string Description, string Cancel,
			CancellationToken? CancellationToken)
		{
			return AuthenticateUserBiometricAsync(BiometricManager.Authenticators.BiometricWeak, Title, Subtitle, Description, Cancel,
				CancellationToken);
		}

		/// <summary>
		/// Authenticates the user with a strong biometric only, with no fallback to a weaker biometric or to the device PIN,
		/// pattern or password.
		/// </summary>
		/// <param name="Title">Title of authentication dialog.</param>
		/// <param name="Subtitle">Optional Subtitle.</param>
		/// <param name="Description">Description text to display to user in authentication dialog.</param>
		/// <param name="Cancel">Label for Cancel button.</param>
		/// <param name="CancellationToken">Optional cancellation token, to cancel process.</param>
		/// <returns>If the user was authenticated with a strong biometric.</returns>
		public Task<bool> AuthenticateUserStrongBiometricAsync(string Title, string? Subtitle, string Description, string Cancel,
			CancellationToken? CancellationToken)
		{
			return AuthenticateUserBiometricAsync(BiometricManager.Authenticators.BiometricStrong, Title, Subtitle, Description, Cancel,
				CancellationToken);
		}

		/// <inheritdoc/>
		/// <remarks>
		/// The binding is a Keystore key, see <see cref="BiometricKeyBinding"/>. It needs a strong (class 3) fingerprint or face
		/// set up on the phone; a phone with only a weaker face check cannot bind.
		/// </remarks>
		public async Task<string?> CreateBiometricBindingAsync()
		{
			if (!this.SupportsStrongBiometricAuthentication)
				return null;

			// Making a key in the phone's secure hardware can take a moment, so it is not done on the main thread.
			await Task.Run(() => BiometricKeyBinding.Create());

			return BiometricKeyBinding.Binding;
		}

		/// <inheritdoc/>
		/// <remarks>
		/// The Keystore key is the binding, so a key that is there and usable never depends on the secure storage. A missing key
		/// counts as never bound only when <paramref name="Binding"/> is null too. When the app noted a binding for this profile,
		/// a missing key means the phone removed it, as recent Android does with keys that need the user when the screen lock is
		/// turned off, so it counts as changed. The Keystore work runs off the main thread.
		/// </remarks>
		public async Task<BiometricBindingCheck> CheckBiometricBindingAsync(string? Binding)
		{
			try
			{
				BiometricBindingCheck Check = await Task.Run(() => BiometricKeyBinding.Check());

				if (Check == BiometricBindingCheck.NotBound && Binding is not null)
					return BiometricBindingCheck.Changed;

				// The key can be valid while no strong fingerprint or face can be checked, for example while the sensor is off.
				if (Check == BiometricBindingCheck.Valid && !this.SupportsStrongBiometricAuthentication)
					return BiometricBindingCheck.Unavailable;

				return Check;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return BiometricBindingCheck.Unavailable;
			}
		}

		/// <inheritdoc/>
		/// <remarks>
		/// The prompt unlocks the binding's Keystore key through <see cref="BiometricPrompt.CryptoObject"/>, which only a strong
		/// (class 3) fingerprint or face of the bound set can do, and the unlocked cipher must then encrypt a small value. A key
		/// the phone has made unusable for good, that is gone, or that refuses a check that succeeded, means the fingerprints or
		/// faces have changed. The Keystore key is the binding, so <paramref name="Binding"/> is not used.
		/// </remarks>
		public async Task<BoundBiometricResult> AuthenticateUserBoundBiometricAsync(string? Binding, string Title, string? Subtitle,
			string Description, string Cancel, CancellationToken? CancellationToken)
		{
			try
			{
				Javax.Crypto.Cipher? Encryptor;

				try
				{
					Encryptor = await Task.Run(() => BiometricKeyBinding.CreateCipher());
				}
				catch (Android.Security.Keystore.KeyPermanentlyInvalidatedException)
				{
					return BoundBiometricResult.EnrolmentChanged;
				}

				if (Encryptor is null)
					return BoundBiometricResult.EnrolmentChanged;

				BiometricPrompt.AuthenticationResult? Result = await ShowBiometricPromptAsync(BiometricManager.Authenticators.BiometricStrong,
					new BiometricPrompt.CryptoObject(Encryptor), Title, Subtitle, Description, Cancel, CancellationToken);

				// The check failed or was cancelled.
				if (Result is null)
					return BoundBiometricResult.Failed;

				// The check succeeded, but without the key's cipher: it does not prove the bound fingerprints and faces.
				Javax.Crypto.Cipher? Unlocked = Result.CryptoObject?.Cipher;
				if (Unlocked is null)
					return BoundBiometricResult.EnrolmentChanged;

				return BiometricKeyBinding.Prove(Unlocked);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return BoundBiometricResult.Failed;
			}
		}

		/// <summary>
		/// Shows the system biometric prompt, allowing only biometrics of one class. The device PIN, pattern or password is never
		/// offered.
		/// </summary>
		/// <param name="Authenticators">The class, such as <see cref="BiometricManager.Authenticators.BiometricStrong"/>.</param>
		/// <param name="Title">Title of authentication dialog.</param>
		/// <param name="Subtitle">Optional Subtitle.</param>
		/// <param name="Description">Description text to display to user in authentication dialog.</param>
		/// <param name="Cancel">Label for Cancel button.</param>
		/// <param name="CancellationToken">Optional cancellation token, to cancel process.</param>
		/// <returns>If the user has been successfully authenticated.</returns>
		private static async Task<bool> AuthenticateUserBiometricAsync(int Authenticators, string Title, string? Subtitle, string Description,
			string Cancel, CancellationToken? CancellationToken)
		{
			return await ShowBiometricPromptAsync(Authenticators, null, Title, Subtitle, Description, Cancel, CancellationToken) is not null;
		}

		/// <summary>
		/// Shows the system biometric prompt, allowing only biometrics of one class, and optionally unlocking a Keystore key's
		/// cipher. The device PIN, pattern or password is never offered.
		/// </summary>
		/// <param name="Authenticators">The class, such as <see cref="BiometricManager.Authenticators.BiometricStrong"/>. A
		/// cipher can only be unlocked by the strong class.</param>
		/// <param name="Crypto">The cipher for the prompt to unlock, or null.</param>
		/// <param name="Title">Title of authentication dialog.</param>
		/// <param name="Subtitle">Optional line that says what the user confirms. It is shown first in the description, which
		/// wraps, not as the prompt's one-line subtitle.</param>
		/// <param name="Description">Description text to display to user in authentication dialog.</param>
		/// <param name="Cancel">Label for Cancel button.</param>
		/// <param name="CancellationToken">Optional cancellation token, to cancel process.</param>
		/// <returns>The result of a check that succeeded, or null if it failed, was cancelled or could not be shown.</returns>
		private static async Task<BiometricPrompt.AuthenticationResult?> ShowBiometricPromptAsync(int Authenticators,
			BiometricPrompt.CryptoObject? Crypto, string Title, string? Subtitle, string Description, string Cancel,
			CancellationToken? CancellationToken)
		{
			if (!CanAuthenticate(Authenticators))
				return null;

			if (string.IsNullOrWhiteSpace(Title))
				throw new ArgumentException("Title cannot be empty.", nameof(Title));

			if (Platform.CurrentActivity is not FragmentActivity Activity)
				return null;

			try
			{
				BiometricPrompt.PromptInfo.Builder Builder = new();

				Builder.SetAllowedAuthenticators(Authenticators);

				Builder.SetConfirmationRequired(false);
				Builder.SetTitle(Title);
				Builder.SetNegativeButtonText(Cancel);

				// The subtitle is one line, cut off when it is longer, while the description wraps. The subtitle says what the user
				// confirms, such as an amount and a recipient, so it goes first in the description, where it can be read in full.
				Builder.SetDescription(string.IsNullOrEmpty(Subtitle) ? Description : Subtitle + "\n" + Description);

				BiometricPrompt.PromptInfo Prompt = Builder.Build();
				IExecutorService? Executor = Executors.NewSingleThreadExecutor();
				CallbackHandler Handler = new();
				CancellationTokenRegistration? Registration = null;

				BiometricPrompt Dialog = new(Activity, Executor, Handler);
				try
				{
					// The token can be cancelled on a timer thread, and the prompt must be closed on the main thread.
					Registration = CancellationToken?.Register(() => MainThread.BeginInvokeOnMainThread(() => CancelBiometricPrompt(Dialog)));

					if (Crypto is null)
						Dialog.Authenticate(Prompt);
					else
						Dialog.Authenticate(Prompt, Crypto);

					return await Handler.Result;
				}
				finally
				{
					if (Registration.HasValue)
						Registration.Value.Dispose();

					// Remove the lifecycle observer that is set by the BiometricPrompt.
					// Reference: https://stackoverflow.com/a/59637670/1489968
					// Review after referenced nugets (or Maui) has been updated.

					Java.Lang.Class Class = Java.Lang.Class.FromType(Dialog.GetType());
					Java.Lang.Reflect.Field[] Fields = Class.GetDeclaredFields();
					Java.Lang.Reflect.Field? LifecycleObserver = Fields?.FirstOrDefault(f => f.Name == "mLifecycleObserver");

					if (LifecycleObserver is not null)
					{
						LifecycleObserver.Accessible = true;
						ILifecycleObserver? LastLifecycleObserver = LifecycleObserver.Get(Dialog).JavaCast<ILifecycleObserver>();
						Lifecycle? Lifecycle = Activity.Lifecycle;

						if (LastLifecycleObserver is not null && Lifecycle is not null)
							Lifecycle.RemoveObserver(LastLifecycleObserver);
					}

					Dialog?.Dispose();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Closes a biometric prompt that is still open. Runs on the main thread.
		/// </summary>
		/// <param name="Dialog">The prompt. Nothing is done once it has been disposed.</param>
		private static void CancelBiometricPrompt(BiometricPrompt Dialog)
		{
			try
			{
				if (Dialog.Handle != IntPtr.Zero)
					Dialog.CancelAuthentication();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Receives the biometric prompt's result.
		/// </summary>
		private class CallbackHandler : BiometricPrompt.AuthenticationCallback, IDialogInterfaceOnClickListener
		{
			private readonly TaskCompletionSource<BiometricPrompt.AuthenticationResult?> result = new();

			/// <summary>
			/// The result of a check that succeeded, or null when it failed or was cancelled.
			/// </summary>
			public Task<BiometricPrompt.AuthenticationResult?> Result => this.result.Task;

			/// <summary>
			/// Called when the check succeeded. Gives its result, which holds the unlocked cipher when the prompt had one.
			/// </summary>
			/// <param name="Result">The result.</param>
			public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult Result)
			{
				base.OnAuthenticationSucceeded(Result);
				this.result.TrySetResult(Result);
			}

			/// <summary>
			/// Called when the prompt ended without success, for example cancelled, timed out or locked out after too many tries.
			/// Gives no result.
			/// </summary>
			/// <param name="ErrorCode">The reason, as a BiometricPrompt error code.</param>
			/// <param name="ErrorString">The reason, in words.</param>
			public override void OnAuthenticationError(int ErrorCode, Java.Lang.ICharSequence ErrorString)
			{
				base.OnAuthenticationError(ErrorCode, ErrorString);
				this.result.TrySetResult(null);
			}

			/// <summary>
			/// Called when a finger or face was not recognized. The prompt stays open for another try, and ends with success or with
			/// an error, such as cancel or lockout, so no result is set here.
			/// </summary>
			public override void OnAuthenticationFailed()
			{
				base.OnAuthenticationFailed();
			}

			/// <summary>
			/// Called when the prompt's cancel button is tapped. Gives no result.
			/// </summary>
			/// <param name="Dialog">The prompt.</param>
			/// <param name="Which">The button.</param>
			public void OnClick(IDialogInterface? Dialog, int Which)
			{
				this.result.TrySetResult(null);
			}
		}

		/// <summary>
		/// Gets a Push Notification token for the device.
		/// </summary>
		/// <returns>Token, Service used, and type of client.</returns>
		public async Task<TokenInformation> GetPushNotificationToken()
		{
			string Token = string.Empty;

			try
			{
				await CrossFirebaseCloudMessaging.Current.CheckIfValidAsync();
				Token = await CrossFirebaseCloudMessaging.Current.GetTokenAsync();
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}

			TokenInformation TokenInformation = new()
			{
				Token = Token,
				ClientType = ClientType.Android,
				Service = PushMessagingService.Firebase
			};

			return TokenInformation;
		}

		#region Keyboard

		/// <inheritdoc />
		public event EventHandler<KeyboardSizeMessage>? KeyboardShown;
		/// <inheritdoc />
		public event EventHandler<KeyboardSizeMessage>? KeyboardHidden;
		/// <summary>
		///	Fired when the keyboard size changes.
		/// </summary>>
		/// <remarks>
		///	On Android, the keyboard size is not constantly updated, but only when the keyboard is shown or hidden.
		/// </remarks>
		public event EventHandler<KeyboardSizeMessage>? KeyboardSizeChanged;

		private Activity? activity;
		private Android.Views.View? rootView;
		private double lastKeyboardHeight = 0;
		private KeyboardInsetsListener? windowInsetsListener;

		/// <inheritdoc/>
		/// <inheritdoc/>
		public void SetScreenRotation(bool CanRotate)
		{
			if (Platform.CurrentActivity is Activity Activity)
				Activity.RequestedOrientation = CanRotate ? ScreenOrientation.FullSensor : ScreenOrientation.Portrait;
		}

		public void HideKeyboard()
		{
			if (this.activity is null || this.rootView is null)
				return;
			InputMethodManager? InputMethodManager = this.activity.GetSystemService(Context.InputMethodService) as InputMethodManager;
			InputMethodManager?.HideSoftInputFromWindow(this.rootView.WindowToken, HideSoftInputFlags.None);
			this.activity.Window?.DecorView.ClearFocus();
		}

		/// <summary>
		/// Attaches the keyboard insets listener to the window of the given activity.
		/// </summary>
		/// <remarks>
		/// Must be called on the main thread after the activity's content view exists. Calling it again for the same window
		/// only requests fresh insets; calling it for a recreated activity moves the listener to the new window.
		/// </remarks>
		/// <param name="Activity">The activity whose window should report keyboard insets.</param>
		internal void AttachKeyboardInsets(Activity Activity)
		{
			try
			{
				Android.Views.View? CurrentRoot = Activity.Window?.DecorView?.RootView;
				if (CurrentRoot is null)
					return;

				this.activity = Activity;

				if (ReferenceEquals(this.rootView, CurrentRoot) && this.windowInsetsListener is not null)
				{
					ViewCompat.RequestApplyInsets(this.rootView);
					return;
				}

				this.DetachInsetsListener();

				this.rootView = CurrentRoot;
				this.windowInsetsListener = new KeyboardInsetsListener(this);
				ViewCompat.SetOnApplyWindowInsetsListener(this.rootView, this.windowInsetsListener);
				ViewCompat.RequestApplyInsets(this.rootView);
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		private void DetachInsetsListener()
		{
			if (this.rootView is not null)
			{
				ViewCompat.SetOnApplyWindowInsetsListener(this.rootView, null);
			}

			this.windowInsetsListener?.Dispose();
			this.windowInsetsListener = null;
		}

		internal void ProcessWindowInsets(WindowInsetsCompat insets)
		{
			try
			{
				bool isImeVisible = insets.IsVisible(WindowInsetsCompat.Type.Ime());
				AndroidX.Core.Graphics.Insets imeInsets = insets.GetInsets(WindowInsetsCompat.Type.Ime());
				AndroidX.Core.Graphics.Insets systemInsets = insets.GetInsets(WindowInsetsCompat.Type.SystemBars());
				int keyboardHeightPixels = isImeVisible ? Math.Max(0, imeInsets.Bottom - systemInsets.Bottom) : 0;
				float keyboardHeightDip = ConvertToDip(keyboardHeightPixels);

				if (isImeVisible && keyboardHeightDip > 0.5)
				{
					if (Math.Abs(this.lastKeyboardHeight - keyboardHeightDip) < 0.5)
						return;

					this.lastKeyboardHeight = keyboardHeightDip;
					this.KeyboardSizeChanged.Raise(this, new KeyboardSizeMessage(keyboardHeightDip));
					WeakReferenceMessenger.Default.Send(new KeyboardSizeMessage(keyboardHeightDip));
					this.KeyboardShown.Raise(this, new KeyboardSizeMessage(keyboardHeightDip));
				}
				else
				{
					if (Math.Abs(this.lastKeyboardHeight) < 0.5)
						return;

					this.lastKeyboardHeight = 0;
					this.KeyboardSizeChanged.Raise(this, new KeyboardSizeMessage(0));
					WeakReferenceMessenger.Default.Send(new KeyboardSizeMessage(0));
					this.KeyboardHidden.Raise(this, new KeyboardSizeMessage(0));
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		private static float ConvertToDip(int pixelValue)
		{
			double density = DeviceDisplay.MainDisplayInfo.Density;
			if (density <= 0)
				density = 1;
			return (float)(pixelValue / density);
		}

		private sealed class KeyboardInsetsListener : Java.Lang.Object, IOnApplyWindowInsetsListener
		{
			private readonly WeakReference<PlatformSpecific> ownerReference;

			public KeyboardInsetsListener(PlatformSpecific owner)
			{
				this.ownerReference = new WeakReference<PlatformSpecific>(owner);
			}

			/// <summary>
			/// Applies window insets reported by the system and forwards them to the owning <see cref="PlatformSpecific"/> instance.
			/// </summary>
			/// <param name="View">The view receiving the insets, or <c>null</c>.</param>
			/// <param name="Insets">The window insets information, or <c>null</c>.</param>
			/// <returns>The provided <paramref name="Insets"/> instance.</returns>
			public WindowInsetsCompat? OnApplyWindowInsets(Android.Views.View? View, WindowInsetsCompat? Insets)
			{
				if (Insets is not null && this.ownerReference.TryGetTarget(out PlatformSpecific? Owner))
					Owner.ProcessWindowInsets(Insets);
				return Insets;
			}
		}
		#endregion

		#region Notifications
		public void ShowMessageNotification(string Title, string MessageBody, IDictionary<string, string> Data)
		{
			Context Context = Application.Context;
			Intent Intent = new Intent(Context, typeof(MainActivity));
			Intent.AddFlags(ActivityFlags.ClearTop);
			foreach (string Key in Data.Keys)
			{
				Intent.PutExtra(Key, Data[Key]);
			}
			PendingIntent? PendingIntent = Android.App.PendingIntent.GetActivity(Context, 100, Intent, PendingIntentFlags.OneShot | PendingIntentFlags.Immutable);
			int ResIdentifier = Context.Resources?.GetIdentifier("ic_stat_appiconfg", "drawable", Context.PackageName) ?? 0;
			if (ResIdentifier == 0)
			{
				ServiceRef.LogService.LogWarning("App icon not found. Aborting local notification");
				return;
			}

			if (Data.TryGetValue("fromJid", out string? FromJid) && !string.IsNullOrEmpty(FromJid))
			{
				Intent.SetData(Android.Net.Uri.Parse(Constants.UriSchemes.Xmpp + ":" + FromJid));
				Intent.SetAction(Intent.ActionView);
			}

			NotificationCompat.Builder Builder = new NotificationCompat.Builder(Context, Constants.PushChannels.Messages)
				 .SetSmallIcon(ResIdentifier)
				 .SetContentTitle(Title)
				 .SetContentText(MessageBody)
				 .SetAutoCancel(true)
				 .SetContentIntent(PendingIntent);

			NotificationManagerCompat NotificationManager = NotificationManagerCompat.From(Context);
			NotificationManager.Notify(100, Builder.Build());
		}

		public void ShowIdentitiesNotification(string Title, string MessageBody, IDictionary<string, string> Data)
		{
			Context Context = Application.Context;
			Intent Intent = new Intent(Context, typeof(MainActivity));

			Intent.AddFlags(ActivityFlags.ClearTop);
			foreach (string Key in Data.Keys)
			{
				Intent.PutExtra(Key, Data[Key]);
			}

			// Optionally add additional details (for example, appending a legal id)
			string ContentText = MessageBody;
			if (Data.TryGetValue("legalId", out string? LegalId) && !string.IsNullOrEmpty(LegalId))
			{
				Intent.SetData(Android.Net.Uri.Parse(Constants.UriSchemes.IotId + ":" + LegalId));
				Intent.SetAction(Intent.ActionView);
				ContentText += System.Environment.NewLine + $"({LegalId})";
			}

			PendingIntent? PendingIntent = Android.App.PendingIntent.GetActivity(Context, 101, Intent, PendingIntentFlags.OneShot | PendingIntentFlags.Immutable);

			int ResIdentifier = Context.Resources?.GetIdentifier("ic_stat_appiconfg", "drawable", Context.PackageName) ?? 0;
			if (ResIdentifier == 0)
			{
				ServiceRef.LogService.LogWarning("App icon not found. Aborting local notification");
				return;
			}


			NotificationCompat.Builder Builder = new NotificationCompat.Builder(Context, Constants.PushChannels.Identities)
				 .SetSmallIcon(ResIdentifier)
				 .SetContentTitle(Title)
				 .SetContentText(ContentText)
				 .SetAutoCancel(true)
				 .SetContentIntent(PendingIntent);

			NotificationManagerCompat NotificationManager = NotificationManagerCompat.From(Context);
			NotificationManager.Notify(101, Builder.Build());
		}

		public void ShowPetitionNotification(string Title, string MessageBody, IDictionary<string, string> Data)
		{
			Context Context = Application.Context;
			Intent Intent = new Intent(Context, typeof(MainActivity));
			Intent.AddFlags(ActivityFlags.ClearTop);
			foreach (string Key in Data.Keys)
			{
				Intent.PutExtra(Key, Data[Key]);
			}

			// Use fromJid and rosterName to compose the notification body
			string FromJid = Data.TryGetValue("fromJid", out string? Value) ? Value : string.Empty;
			string RosterName = Data.TryGetValue("rosterName", out string? Value1) ? Value1 : string.Empty;
			string ContentText = $"{(string.IsNullOrEmpty(RosterName) ? FromJid : RosterName)}: {MessageBody}";

			PendingIntent? PendingIntent = Android.App.PendingIntent.GetActivity(Context, 102, Intent, PendingIntentFlags.OneShot | PendingIntentFlags.Immutable);
			int ResIdentifier = Context.Resources?.GetIdentifier("ic_stat_appiconfg", "drawable", Context.PackageName) ?? 0;
			if (ResIdentifier == 0)
			{
				ServiceRef.LogService.LogWarning("App icon not found. Aborting local notification");
				return;
			}
			NotificationCompat.Builder Builder = new NotificationCompat.Builder(Context, Constants.PushChannels.Petitions)
				 .SetSmallIcon(ResIdentifier)
				 .SetContentTitle(Title)
				 .SetContentText(ContentText)
				 .SetAutoCancel(true)
				 .SetContentIntent(PendingIntent);

			NotificationManagerCompat NotificationManager = NotificationManagerCompat.From(Context);
			NotificationManager.Notify(102, Builder.Build());
		}

		public void ShowContractsNotification(string Title, string MessageBody, IDictionary<string, string> Data)
		{
			Context Context = Application.Context;
			Intent Intent = new Intent(Context, typeof(MainActivity));
			Intent.AddFlags(ActivityFlags.ClearTop);

			foreach (string Key in Data.Keys)
			{
				Intent.PutExtra(Key, Data[Key]);
			}

			StringBuilder ContentBuilder = new StringBuilder();
			ContentBuilder.Append(MessageBody);
			if (Data.TryGetValue("role", out string? Role) && !string.IsNullOrEmpty(Role))
			{
				ContentBuilder.AppendLine().Append(Role);
			}
			if (Data.TryGetValue("contractId", out string? ContractId) && !string.IsNullOrEmpty(ContractId))
			{
				ContentBuilder.AppendLine().Append(CultureInfo.InvariantCulture, $"({ContractId})");
			}
			if (Data.TryGetValue("legalId", out string? LegalId) && !string.IsNullOrEmpty(LegalId))
			{
				ContentBuilder.AppendLine().Append(CultureInfo.InvariantCulture, $"({LegalId})");
			}

			PendingIntent? PendingIntent = Android.App.PendingIntent.GetActivity(Context, 103, Intent, PendingIntentFlags.OneShot | PendingIntentFlags.Immutable);
			int ResIdentifier = Context.Resources?.GetIdentifier("ic_stat_appiconfg", "drawable", Context.PackageName) ?? 0;
			if (ResIdentifier == 0)
			{
				ServiceRef.LogService.LogWarning("App icon not found. Aborting local notification");
				return;
			}
			NotificationCompat.Builder Builder = new NotificationCompat.Builder(Context, Constants.PushChannels.Contracts)
				 .SetSmallIcon(ResIdentifier)
				 .SetContentTitle(Title)
				 .SetContentText(ContentBuilder.ToString())
				 .SetAutoCancel(true)
				 .SetContentIntent(PendingIntent);

			NotificationManagerCompat NotificationManager = NotificationManagerCompat.From(Context);
			NotificationManager.Notify(103, Builder.Build());
		}

		public void ShowEDalerNotification(string Title, string MessageBody, IDictionary<string, string> Data)
		{
			Context Context = Application.Context;
			Intent Intent = new Intent(Context, typeof(MainActivity));
			Intent.AddFlags(ActivityFlags.ClearTop);
			foreach (string Key in Data.Keys)
			{
				Intent.PutExtra(Key, Data[Key]);
			}

			StringBuilder ContentBuilder = new StringBuilder();
			ContentBuilder.Append(MessageBody);
			if (Data.TryGetValue("amount", out string? Amount) && !string.IsNullOrEmpty(Amount))
			{
				ContentBuilder.AppendLine().Append(Amount);
				if (Data.TryGetValue("currency", out string? Currency) && !string.IsNullOrEmpty(Currency))
					ContentBuilder.Append(" " + Currency);
				if (Data.TryGetValue("timestamp", out string? Timestamp) && !string.IsNullOrEmpty(Timestamp))
               ContentBuilder.Append(string.Format(CultureInfo.InvariantCulture, " ({0})", Timestamp));
			}

			PendingIntent? PendingIntent = Android.App.PendingIntent.GetActivity(Context, 104, Intent, PendingIntentFlags.OneShot | PendingIntentFlags.Immutable);
			int ResIdentifier = Context.Resources?.GetIdentifier("ic_stat_appiconfg", "drawable", Context.PackageName) ?? 0;
			if (ResIdentifier == 0)
			{
				ServiceRef.LogService.LogWarning("App icon not found. Aborting local notification");
				return;
			}
			NotificationCompat.Builder Builder = new NotificationCompat.Builder(Context, Constants.PushChannels.EDaler)
				 .SetSmallIcon(ResIdentifier)
				 .SetContentTitle(Title)
				 .SetContentText(ContentBuilder.ToString())
				 .SetAutoCancel(true)
				 .SetContentIntent(PendingIntent);

			NotificationManagerCompat NotificationManager = NotificationManagerCompat.From(Context);
			NotificationManager.Notify(104, Builder.Build());
		}

		public void ShowTokenNotification(string Title, string MessageBody, IDictionary<string, string> Data)
		{
			Context Context = Application.Context;
			Intent Intent = new Intent(Context, typeof(MainActivity));
			Intent.AddFlags(ActivityFlags.ClearTop);
			foreach (string Key in Data.Keys)
			{
				Intent.PutExtra(Key, Data[Key]);
			}

			StringBuilder ContentBuilder = new StringBuilder();
			ContentBuilder.Append(MessageBody);
			if (Data.TryGetValue("value", out string? Value) && !string.IsNullOrEmpty(Value))
			{
				ContentBuilder.AppendLine().Append(Value);
				if (Data.TryGetValue("currency", out string? Currency) && !string.IsNullOrEmpty(Currency))
					ContentBuilder.Append(" " + Currency);
			}

			PendingIntent? PendingIntent = Android.App.PendingIntent.GetActivity(Context, 105, Intent, PendingIntentFlags.OneShot | PendingIntentFlags.Immutable);
			int ResIdentifier = Context.Resources?.GetIdentifier("ic_stat_appiconfg", "drawable", Context.PackageName) ?? 0;
			if (ResIdentifier == 0)
			{
				ServiceRef.LogService.LogWarning("App icon not found. Aborting local notification");
				return;
			}
			NotificationCompat.Builder Builder = new NotificationCompat.Builder(Context, Constants.PushChannels.Tokens)
				 .SetSmallIcon(ResIdentifier)
				 .SetContentTitle(Title)
				 .SetContentText(ContentBuilder.ToString())
				 .SetAutoCancel(true)
				 .SetContentIntent(PendingIntent);

			NotificationManagerCompat NotificationManager = NotificationManagerCompat.From(Context);
			NotificationManager.Notify(105, Builder.Build());
		}

		public void ShowProvisioningNotification(string Title, string MessageBody, IDictionary<string, string> Data)
		{
			Context Context = Application.Context;
			Intent Intent = new Intent(Context, typeof(MainActivity));
			Intent.AddFlags(ActivityFlags.ClearTop);
			foreach (string Key in Data.Keys)
			{
				Intent.PutExtra(Key, Data[Key]);
			}
			PendingIntent? PendingIntent = Android.App.PendingIntent.GetActivity(Context, 106, Intent, PendingIntentFlags.OneShot | PendingIntentFlags.Immutable);
			int ResIdentifier = Context.Resources?.GetIdentifier("ic_stat_appiconfg", "drawable", Context.PackageName) ?? 0;
			if (ResIdentifier == 0)
			{
				ServiceRef.LogService.LogWarning("App icon not found. Aborting local notification");
				return;
			}
			NotificationCompat.Builder Builder = new NotificationCompat.Builder(Context, Constants.PushChannels.Provisioning)
				 .SetSmallIcon(ResIdentifier)
				 .SetContentTitle(Title)
				 .SetContentText(MessageBody)
				 .SetAutoCancel(true)
				 .SetContentIntent(PendingIntent);

			NotificationManagerCompat NotificationManager = NotificationManagerCompat.From(Context);
			NotificationManager.Notify(106, Builder.Build());
		}

		public Thickness GetInsets()
		{
			Activity? Activity = Platform.CurrentActivity;
			if (Activity?.Window?.DecorView is not Android.Views.View DecorView)
				return new Thickness(0);

			float Density = Activity.Resources?.DisplayMetrics?.Density ?? 1f;


			if (OperatingSystem.IsAndroidVersionAtLeast(30)) // API 30+
			{
				WindowInsets? WindowInsets = DecorView.RootWindowInsets;
				if (WindowInsets is not null)
				{
					Android.Graphics.Insets Insets = WindowInsets.GetInsets(Android.Views.WindowInsets.Type.SystemBars());
					return new Thickness(
						Insets.Left / Density,
						Insets.Top / Density,
						Insets.Right / Density,
						Insets.Bottom / Density
					);
				}
			}
			else if (OperatingSystem.IsAndroidVersionAtLeast(23)) // API 23-29
			{
				WindowInsets? WindowInsets = DecorView.RootWindowInsets;
				if (WindowInsets is not null)
				{
					return new Thickness(
						WindowInsets.SystemWindowInsetLeft / Density,
						WindowInsets.SystemWindowInsetTop / Density,
						WindowInsets.SystemWindowInsetRight / Density,
						WindowInsets.SystemWindowInsetBottom / Density
					);
				}
			}

			return new Thickness(0);
		}

		#endregion
	}
}
