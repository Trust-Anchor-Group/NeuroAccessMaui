using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// Reads the form page's localized texts.
	/// </summary>
	internal static class FormTexts
	{
		/// <summary>
		/// Gets a localized text.
		/// </summary>
		/// <param name="Key">The resource key, written with nameof.</param>
		/// <returns>The text in the app's language.</returns>
		public static string Get(string Key)
		{
			return ServiceRef.Localizer[Key].Value;
		}

		/// <summary>
		/// Gets a localized text with values put into its placeholders.
		/// </summary>
		/// <param name="Key">The resource key, written with nameof.</param>
		/// <param name="Arguments">The values for the placeholders.</param>
		/// <returns>The text in the app's language.</returns>
		public static string Format(string Key, params object[] Arguments)
		{
			return ServiceRef.Localizer[Key, Arguments].Value;
		}
	}
}
