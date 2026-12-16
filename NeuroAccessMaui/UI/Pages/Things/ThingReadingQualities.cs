using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Things
{
	/// <summary>
	/// Decides what a reading shows about the quality of its value.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ThingReadingQualities
	{
		private const int missingFlag = 1;
		private const int automaticEstimateFlag = 4;
		private const int manualEstimateFlag = 8;
		private const int warningFlag = 128;
		private const int errorFlag = 256;

		/// <summary>
		/// Decides the quality to show from the value's quality of service flags. An error comes before a warning, a warning
		/// before a missing value, and that before an estimate.
		/// </summary>
		/// <param name="QualityOfService">The flags, as the sensor data field holds them.</param>
		/// <returns>The quality to show.</returns>
		public static ThingReadingQuality Of(int QualityOfService)
		{
			if ((QualityOfService & errorFlag) != 0)
				return ThingReadingQuality.Error;

			if ((QualityOfService & warningFlag) != 0)
				return ThingReadingQuality.Warning;

			if ((QualityOfService & missingFlag) != 0)
				return ThingReadingQuality.Missing;

			if ((QualityOfService & (automaticEstimateFlag | manualEstimateFlag)) != 0)
				return ThingReadingQuality.Estimated;

			return ThingReadingQuality.Normal;
		}

		/// <summary>
		/// Gets the name of the localized word for a quality, or null for a plain reading, which shows none.
		/// </summary>
		/// <param name="Quality">The quality.</param>
		/// <returns>The name of the text, or null.</returns>
		public static string? TextKey(ThingReadingQuality Quality)
		{
			return Quality switch
			{
				ThingReadingQuality.Estimated => nameof(AppResources.ThingReadingEstimated),
				ThingReadingQuality.Missing => nameof(AppResources.ThingReadingMissing),
				ThingReadingQuality.Warning => nameof(AppResources.ThingReadingWarning),
				ThingReadingQuality.Error => nameof(AppResources.ThingReadingError),
				_ => null
			};
		}

		/// <summary>
		/// Gets the tint of a quality's chip: red for an error, orange for a warning, grey otherwise.
		/// </summary>
		/// <param name="Quality">The quality.</param>
		/// <returns>The tint.</returns>
		public static Tint TintOf(ThingReadingQuality Quality)
		{
			return Quality switch
			{
				ThingReadingQuality.Error => Tint.Red,
				ThingReadingQuality.Warning => Tint.Orange,
				_ => Tint.Grey
			};
		}
	}
}
