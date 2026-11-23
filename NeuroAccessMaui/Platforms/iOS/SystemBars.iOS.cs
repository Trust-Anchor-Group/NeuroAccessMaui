using CommunityToolkit.Maui.Core;

namespace NeuroAccessMaui.Services.Theme
{
	/// <summary>
	/// iOS part of <see cref="SystemBars"/>: sets the colour of the status bar's text and icons.
	/// </summary>
	public static partial class SystemBars
	{
		/// <summary>
		/// Sets the status bar style. The status bar stays transparent over the page, as the shell sets it, so the
		/// background colour is not used here.
		/// </summary>
		/// <param name="DarkIcons">If the status bar shows dark text and icons, for a light background.</param>
		/// <param name="Background">The colour behind the status bar, or <c>null</c> if it is not known.</param>
		static partial void ApplyPlatform(bool DarkIcons, Color? Background)
		{
			CommunityToolkit.Maui.Core.Platform.StatusBar.SetStyle(DarkIcons ? StatusBarStyle.DarkContent : StatusBarStyle.LightContent);
		}
	}
}
