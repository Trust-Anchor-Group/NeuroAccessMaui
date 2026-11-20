namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// A tag the thing says about itself, such as its maker or serial number, as a row of the details card. Tapping it opens
	/// a link, or copies the value.
	/// </summary>
	/// <param name="Tag">The tag.</param>
	/// <param name="ShowsDivider">If a line is drawn above the row.</param>
	public sealed class ThingDetailItem(HumanReadableTag Tag, bool ShowsDivider)
	{
		/// <summary>
		/// The tag.
		/// </summary>
		public HumanReadableTag Tag { get; } = Tag;

		/// <summary>
		/// The tag's name, in words.
		/// </summary>
		public string Title => this.Tag.LocalizedName;

		/// <summary>
		/// The tag's value, with its unit.
		/// </summary>
		public string Value => this.Tag.LocalizedValue;

		/// <summary>
		/// The tag's name, as the thing names it, which keys the row's automation id.
		/// </summary>
		public string Key => this.Tag.Name;

		/// <summary>
		/// If a line is drawn above the row.
		/// </summary>
		public bool ShowsDivider { get; } = ShowsDivider;
	}
}
