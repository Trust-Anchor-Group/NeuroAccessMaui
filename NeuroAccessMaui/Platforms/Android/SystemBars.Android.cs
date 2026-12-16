using AndroidX.Core.View;
using Microsoft.Maui.Platform;

namespace NeuroAccessMaui.Services.Theme
{
	/// <summary>
	/// Android part of <see cref="SystemBars"/>: sets the icon colour of the status and navigation bars, and the window
	/// colour behind them.
	/// </summary>
	public static partial class SystemBars
	{
		/// <summary>
		/// Sets the icons of both bars through the window's insets controller, which also works when Android draws the app
		/// edge to edge. The bars themselves stay transparent, as <c>MainActivity</c> and the shell set them.
		/// </summary>
		/// <param name="DarkIcons">If the bars show dark icons, for a light background.</param>
		/// <param name="Background">The colour behind the bars, or <c>null</c> if it is not known.</param>
		static partial void ApplyPlatform(bool DarkIcons, Color? Background)
		{
			Android.Views.Window? Window = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window;
			if (Window is null)
				return;

			WindowInsetsControllerCompat Controller = WindowCompat.GetInsetsController(Window, Window.DecorView);
			Controller.AppearanceLightStatusBars = DarkIcons;
			Controller.AppearanceLightNavigationBars = DarkIcons;

			// The window shows through while the page is laid out again, such as when the keyboard opens, so it takes the
			// page's colour instead of the colour of the phone's own theme.
			if (Background is not null)
				Window.DecorView.SetBackgroundColor(Background.ToPlatform());
		}
	}
}
