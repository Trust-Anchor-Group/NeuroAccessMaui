using System.Globalization;
using Waher.Events;

namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// Reads the phone's region, for writing numbers, from the platform.
	/// </summary>
	/// <remarks>
	/// <para>Android: the default locale for formatting, <c>java.util.Locale.getDefault(Locale.Category.FORMAT)</c>, with the
	/// separators of <c>java.text.DecimalFormatSymbols</c> for it. MAUI's number keyboard reads the same locale, so the app
	/// reads amounts with the separator the keyboard types. Android updates the locale when the user changes the phone's
	/// region.</para>
	/// <para>iOS: <c>NSLocale.AutoUpdatingCurrentLocale</c>, which follows a change of region while the app runs, with its
	/// own decimal and grouping separators, so a number format the user picked in the settings is kept. The decimal keypad
	/// follows the same locale.</para>
	/// <para>Elsewhere: the culture the process started with, before the app set its own.</para>
	/// </remarks>
	internal static class PhoneRegion
	{
#if !ANDROID && !IOS && !MACCATALYST
		/// <summary>
		/// The culture the process started with, read before the app sets its own.
		/// </summary>
		private static readonly CultureInfo startupCulture = CultureInfo.CurrentCulture;
#endif

		/// <summary>
		/// Reads the phone's region.
		/// </summary>
		/// <returns>The region, or null when it can't be read.</returns>
		public static RegionFormat? Read()
		{
			try
			{
#if ANDROID
				Java.Util.Locale Locale = Java.Util.Locale.GetDefault(Java.Util.Locale.Category.Format!);
				Java.Text.DecimalFormatSymbols? Symbols = Java.Text.DecimalFormatSymbols.GetInstance(Locale);

				return new RegionFormat(Locale.ToLanguageTag(), Symbols?.DecimalSeparator.ToString(),
					Symbols?.GroupingSeparator.ToString());
#elif IOS || MACCATALYST
				// The auto-updating locale follows a change of region made while the app runs; the current one is kept
				// from when it was first read.
				Foundation.NSLocale Locale = Foundation.NSLocale.AutoUpdatingCurrentLocale;

				return new RegionFormat(Locale.LocaleIdentifier, Locale.DecimalSeparator, Locale.GroupingSeparator);
#else
				return new RegionFormat(startupCulture.Name, startupCulture.NumberFormat.NumberDecimalSeparator,
					startupCulture.NumberFormat.NumberGroupSeparator);
#endif
			}
			catch (Exception Ex)
			{
				Log.Exception(Ex);
				return null;
			}
		}
	}
}
