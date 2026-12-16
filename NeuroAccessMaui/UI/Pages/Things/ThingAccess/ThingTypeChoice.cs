using CommunityToolkit.Mvvm.ComponentModel;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// A kind of value the user can allow or not, as a chip on the access request page. The chip is filled while it is on.
	/// </summary>
	public sealed partial class ThingTypeChoice : ObservableObject
	{
		/// <summary>
		/// Creates a choice.
		/// </summary>
		/// <param name="Type">The kind of value.</param>
		/// <param name="Text">The kind of value, in words.</param>
		public ThingTypeChoice(ThingReadingTypes Type, string Text)
		{
			this.Type = Type;
			this.Text = Text;
			this.Id = ThingAccessTexts.ReadingTypeId(Type);
		}

		/// <summary>
		/// The kind of value.
		/// </summary>
		public ThingReadingTypes Type { get; }

		/// <summary>
		/// The kind of value, in words.
		/// </summary>
		public string Text { get; }

		/// <summary>
		/// A stable key for the chip's automation id.
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// If the kind of value is allowed. Every kind asked for is on at first.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SpokenText))]
		private bool isChosen = true;

		/// <summary>
		/// What screen readers say for the chip, with whether it is on.
		/// </summary>
		public string SpokenText => this.IsChosen ? ServiceRef.Localizer[nameof(AppResources.MainTabSelected), this.Text] : this.Text;
	}
}
