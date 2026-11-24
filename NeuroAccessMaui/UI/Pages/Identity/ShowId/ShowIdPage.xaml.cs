using System.ComponentModel;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Identity.ShowId
{
	/// <summary>
	/// Show my ID: the user's ID for a person in front of them, who checks it by looking, with the code of the ID to scan.
	/// While the code is shown, and the app is in the foreground, the screen stays on at full brightness, so the ID reads and
	/// the code scans well, for at most the minute the page stays open.
	/// </summary>
	/// <remarks>
	/// The brightness follows one rule, applied in one place, <see cref="UpdateBrightness"/>: full while the page is shown,
	/// the app is in the foreground and the view model keeps the screen bright (<see cref="ShowIdViewModel.KeepsScreenBright"/>:
	/// a code shows and the minute is not up), and the phone's own otherwise. It runs when the page appears, when it is left
	/// or closed, when the app goes to the background or comes back, and when the view model's rule changes, so the
	/// brightness is always given back.
	/// <para>
	/// The band of light that sweeps across the ID card follows the same moments, in <see cref="UpdateSheen"/>: it moves while
	/// the page is shown, the app is in the foreground and the page, not the code made large, shows, and stops otherwise.
	/// </para>
	/// </remarks>
	public partial class ShowIdPage
	{
#if IOS
		/// <summary>
		/// The screen's brightness before the page made it full, to give back when the page is not shown.
		/// </summary>
		private System.Runtime.InteropServices.NFloat? brightnessBefore;
#endif

		/// <summary>
		/// If the page is shown: it has appeared as the page on top, and not disappeared since.
		/// </summary>
		private bool isShown;

		/// <summary>
		/// If the app's window has gone to the background.
		/// </summary>
		private bool isInBackground;

		/// <summary>
		/// If the screen is kept on at full brightness now.
		/// </summary>
		private bool isBright;

		/// <summary>
		/// The app's window, whose going to the background and coming back the page follows while it is open.
		/// </summary>
		private Window? window;

		/// <summary>
		/// Creates the page.
		/// </summary>
		/// <param name="ViewModel">The view model bound to the page.</param>
		public ShowIdPage(ShowIdViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentPageModel = ViewModel;
			ViewModel.PropertyChanged += this.ViewModel_PropertyChanged;
		}

		/// <inheritdoc/>
		public override Task OnAppearingAsync()
		{
			// A page that was already left, or closed, while it was being opened is not on top: it neither turns the brightness
			// up nor follows the window, so nothing keeps it after it is gone.
			this.isShown = ReferenceEquals(ServiceRef.NavigationService.CurrentPage, this);

			if (this.isShown)
				this.WatchWindow();

			this.UpdateBrightness();

			return base.OnAppearingAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			this.isShown = false;
			this.UnwatchWindow();
			this.UpdateBrightness();

			await base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.isShown = false;
			this.UnwatchWindow();
			this.UpdateBrightness();

			if (this.BindingContext is ShowIdViewModel ViewModel)
				ViewModel.PropertyChanged -= this.ViewModel_PropertyChanged;

			await base.OnDisposeAsync();
		}

		private void ViewModel_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName is nameof(ShowIdViewModel.KeepsScreenBright) or nameof(ShowIdViewModel.ShowsPage))
				this.UpdateBrightness();
		}

		/// <summary>
		/// Starts following the app's window going to the background and coming back.
		/// </summary>
		private void WatchWindow()
		{
			if (this.window is not null)
				return;

			this.window = Application.Current?.Windows.FirstOrDefault();
			if (this.window is null)
				return;

			this.window.Stopped += this.Window_Stopped;
			this.window.Resumed += this.Window_Resumed;
		}

		/// <summary>
		/// Stops following the app's window.
		/// </summary>
		private void UnwatchWindow()
		{
			if (this.window is null)
				return;

			this.window.Stopped -= this.Window_Stopped;
			this.window.Resumed -= this.Window_Resumed;
			this.window = null;
			this.isInBackground = false;
		}

		private void Window_Stopped(object? Sender, EventArgs Args)
		{
			this.isInBackground = true;
			this.UpdateBrightness();
		}

		private void Window_Resumed(object? Sender, EventArgs Args)
		{
			this.isInBackground = false;
			this.UpdateBrightness();
		}

		/// <summary>
		/// Keeps the screen on at full brightness while the page is shown, the app is in the foreground and the view model keeps
		/// the screen bright, and otherwise gives the screen back its own brightness. This is the one place that changes the
		/// brightness.
		/// </summary>
		private void UpdateBrightness()
		{
			if (!MainThread.IsMainThread)
			{
				MainThread.BeginInvokeOnMainThread(this.UpdateBrightness);
				return;
			}

			bool Full = this.isShown && !this.isInBackground && this.BindingContext is ShowIdViewModel { KeepsScreenBright: true };
			if (Full != this.isBright && this.SetFullBrightness(Full))
				this.isBright = Full;

			this.UpdateSheen();
		}

		/// <summary>
		/// Moves the band of light across the ID card while the page is shown, the app is in the foreground and the page, not
		/// the code made large, shows, and stops it otherwise, so no timer runs after the page is left or closed. Only
		/// <see cref="UpdateBrightness"/> calls it, on the main thread.
		/// </summary>
		private void UpdateSheen()
		{
			this.IdCard.IsSheenRunning = this.isShown && !this.isInBackground && this.BindingContext is ShowIdViewModel { ShowsPage: true };
		}

		/// <summary>
		/// Keeps the screen on at full brightness, or gives the screen back its own brightness. Only
		/// <see cref="UpdateBrightness"/> calls it.
		/// </summary>
		/// <param name="Full">If the screen is kept on at full brightness.</param>
		/// <returns>If the change was made. A change that could not be made is tried again the next time.</returns>
		private bool SetFullBrightness(bool Full)
		{
			try
			{
				DeviceDisplay.Current.KeepScreenOn = Full;
#if ANDROID
				global::Android.Views.Window? ActivityWindow = Platform.CurrentActivity?.Window;
				if (ActivityWindow?.Attributes is global::Android.Views.WindowManagerLayoutParams Attributes)
				{
					// The app's window only: the phone's own brightness setting is not changed.
					Attributes.ScreenBrightness = Full
						? global::Android.Views.WindowManagerLayoutParams.BrightnessOverrideFull
						: global::Android.Views.WindowManagerLayoutParams.BrightnessOverrideNone;
					ActivityWindow.Attributes = Attributes;
				}
#elif IOS
				// On iOS the brightness is the phone's own, so it is noted before it is turned up, and given back.
				global::UIKit.UIScreen? Screen = Platform.GetCurrentUIViewController()?.View?.Window?.WindowScene?.Screen;
				if (Screen is null)
					return false;

				if (Full)
				{
					this.brightnessBefore ??= Screen.Brightness;
					Screen.Brightness = 1;
				}
				else if (this.brightnessBefore.HasValue)
				{
					Screen.Brightness = this.brightnessBefore.Value;
					this.brightnessBefore = null;
				}
#endif
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}
	}
}
