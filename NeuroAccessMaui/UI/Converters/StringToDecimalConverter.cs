using System;
using System.Globalization;
using Microsoft.Maui.Controls;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UI.Converters
{
	/// <summary>
	/// Converts decimal editor values while distinguishing clearing from incomplete numeric input.
	/// </summary>
	/// <remarks>
	/// Numbers are written and read in the app's culture, <see cref="LocalizationManager.CurrentCulture"/>, as amounts in the
	/// wallet are, rather than the culture the binding passes, so the field and the wallet always agree. Text is read
	/// strictly, see <see cref="StrictNumber"/>: "1,25" with a point as decimal separator is refused, not read as 125.
	/// </remarks>
	public class StringToDecimalConverter : IValueConverter
	{
		/// <summary>
		/// Formats a decimal value for display in the editor.
		/// </summary>
		/// <param name="Value">The decimal value.</param>
		/// <param name="TargetType">The binding target type.</param>
		/// <param name="Parameter">The optional converter parameter.</param>
		/// <param name="Culture">The culture the binding passes. The app's culture is used instead.</param>
		/// <returns>The formatted number, or an empty string for an unset value.</returns>
		public object? Convert(object? Value, Type TargetType, object? Parameter, CultureInfo Culture)
		{
			if (Value is decimal DecimalValue)
				return DecimalValue.ToString(LocalizationManager.Current.CurrentCulture);

			return string.Empty;
		}

		/// <summary>
		/// Parses editor text, clearing empty input and refusing text that isn't a number written as the app's culture
		/// writes numbers.
		/// </summary>
		/// <param name="Value">The editor text.</param>
		/// <param name="TargetType">The binding source type.</param>
		/// <param name="Parameter">The optional converter parameter.</param>
		/// <param name="Culture">The culture the binding passes. The app's culture is used instead.</param>
		/// <returns>A decimal, null for cleared input, or Binding.DoNothing for invalid or incomplete input.</returns>
		public object? ConvertBack(object? Value, Type TargetType, object? Parameter, CultureInfo Culture)
		{
			if (Value is null)
				return null;

			if (Value is string Str)
			{
				NumberReading Reading = StrictNumber.Read(Str, LocalizationManager.Current.CurrentCulture, true);

				if (Reading.Status == NumberReadingStatus.Empty)
					return null;

				if (Reading.IsNumber)
					return Reading.Value;
			}

			return Binding.DoNothing;
		}
	}
}
