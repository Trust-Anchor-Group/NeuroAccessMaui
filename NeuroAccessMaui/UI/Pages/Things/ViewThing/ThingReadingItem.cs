using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// A value read from a thing, as its page shows it: the name, the value, and what the thing says about the value, if
	/// anything.
	/// </summary>
	public sealed class ThingReadingItem
	{
		/// <summary>
		/// Creates a reading.
		/// </summary>
		/// <param name="Name">The value's name, as the thing names it.</param>
		/// <param name="Value">The value, with its unit.</param>
		/// <param name="QualityOfService">What the thing says about the value, as quality of service flags.</param>
		/// <param name="ShowsDivider">If a line is drawn above the reading.</param>
		public ThingReadingItem(string Name, string Value, int QualityOfService, bool ShowsDivider)
		{
			ThingReadingQuality Quality = ThingReadingQualities.Of(QualityOfService);
			string? QualityKey = ThingReadingQualities.TextKey(Quality);

			this.Name = Name;
			this.Value = Value;
			this.ShowsDivider = ShowsDivider;
			this.QualityText = QualityKey is null ? null : ServiceRef.Localizer[QualityKey].Value;
			this.QualityTint = ThingReadingQualities.TintOf(Quality);
		}

		/// <summary>
		/// The value's name, as the thing names it. It also keys the reading's automation id.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// The value, with its unit.
		/// </summary>
		public string Value { get; }

		/// <summary>
		/// If a line is drawn above the reading.
		/// </summary>
		public bool ShowsDivider { get; }

		/// <summary>
		/// What the thing says about the value, in a word, or null for a plain reading.
		/// </summary>
		public string? QualityText { get; }

		/// <summary>
		/// The colour family of the quality's chip.
		/// </summary>
		public Tint QualityTint { get; }

		/// <summary>
		/// If the reading shows a quality chip.
		/// </summary>
		public bool HasQuality => this.QualityText is not null;
	}
}
