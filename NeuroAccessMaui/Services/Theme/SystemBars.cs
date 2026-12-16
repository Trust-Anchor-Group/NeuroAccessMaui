namespace NeuroAccessMaui.Services.Theme
{
	/// <summary>
	/// Sets the phone's status bar and navigation bar to suit the colours the app shows behind them.
	/// </summary>
	/// <remarks>
	/// The app draws edge to edge: the bars stay transparent, and the page's own background, <see cref="BackgroundKey"/>,
	/// shows through them. What changes with the theme is the colour of the icons in the bars, and on Android the window
	/// colour that shows while the page is laid out again. Each platform does its part in a file under <c>Platforms</c>.
	/// </remarks>
	public static partial class SystemBars
	{
		/// <summary>
		/// The resource key of the colour the app shows behind the system bars.
		/// </summary>
		public const string BackgroundKey = "SurfaceBackgroundWL";

		/// <summary>
		/// Checks whether the system bars need dark icons for the colours the app shows now.
		/// </summary>
		/// <returns><c>true</c> for dark icons, <c>false</c> for light ones.</returns>
		public static bool UsesDarkIcons()
		{
			Color? Background = GetBackground();
			if (Background is not null)
				return ThemeRules.UsesDarkIcons(Background.Red, Background.Green, Background.Blue);

			return Application.Current?.RequestedTheme != AppTheme.Dark;
		}

		/// <summary>
		/// Sets the icon colour of the system bars, and the window colour behind them, from the colours applied now.
		/// </summary>
		/// <remarks>
		/// Must run on the main thread. Does nothing on platforms without system bars to set.
		/// </remarks>
		public static void Apply()
		{
			try
			{
				ApplyPlatform(UsesDarkIcons(), GetBackground());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(new Exception("Setting the system bars failed.", Ex));
			}
		}

		/// <summary>
		/// Gets the colour the app shows behind the system bars.
		/// </summary>
		/// <returns>The colour, or <c>null</c> if the app has no resources yet.</returns>
		private static Color? GetBackground()
		{
			if (Application.Current?.Resources.TryGetValue(BackgroundKey, out object? Value) == true && Value is Color Background)
				return Background;

			return null;
		}

		/// <summary>
		/// Sets the system bars on the platform.
		/// </summary>
		/// <param name="DarkIcons">If the bars show dark icons, for a light background.</param>
		/// <param name="Background">The colour behind the bars, or <c>null</c> if it is not known.</param>
		static partial void ApplyPlatform(bool DarkIcons, Color? Background);
	}
}
