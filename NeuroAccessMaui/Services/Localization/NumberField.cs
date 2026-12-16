using System.Globalization;

namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// Decides what a number field, such as a contract's number parameter, holds: the number its text reads as, or no
	/// number at all.
	/// </summary>
	/// <remarks>
	/// What the field shows, what is read and what is confirmed must always be the same. So text that doesn't read as a
	/// number in the app's culture gives no number, rather than the last number that did, and is refused with a reason;
	/// empty text gives no number and isn't refused. A number is written for the field in a way it reads back as the
	/// same number.
	/// </remarks>
	public static class NumberField
	{
		/// <summary>
		/// Reads the text of a number field. A sign is allowed.
		/// </summary>
		/// <param name="Text">The text in the field.</param>
		/// <param name="Culture">The app's culture.</param>
		/// <returns>What the text is, and the number when it is one.</returns>
		public static NumberReading Read(string? Text, CultureInfo Culture)
		{
			return StrictNumber.Read(Text, Culture, true);
		}

		/// <summary>
		/// The number a field holds after its text was read.
		/// </summary>
		/// <param name="Reading">What the text was read as.</param>
		/// <returns>The number, or null when the text is empty or isn't a number.</returns>
		public static decimal? ValueOf(NumberReading Reading)
		{
			return Reading.IsNumber ? Reading.Value : null;
		}

		/// <summary>
		/// If the text of a field is refused: it has something typed, but doesn't read as a number.
		/// </summary>
		/// <param name="Reading">What the text was read as.</param>
		/// <returns>True when the text is refused.</returns>
		public static bool IsRefused(NumberReading Reading)
		{
			return Reading.Status is not (NumberReadingStatus.Empty or NumberReadingStatus.Number);
		}

		/// <summary>
		/// Writes a number for a field, without thousands separators, so it reads back as the same number.
		/// </summary>
		/// <param name="Value">The number, or null.</param>
		/// <param name="Culture">The app's culture.</param>
		/// <returns>The text, or an empty string for no number.</returns>
		public static string Write(decimal? Value, CultureInfo Culture)
		{
			return Value.HasValue ? Value.Value.ToString(Culture) : string.Empty;
		}
	}
}
